/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2027, the respective contributors. All rights reserved.
 *
 * Each contributor holds copyright over their respective contributions.
 * The project versioning (Git) records all such contribution source information.
 *                                           
 *                                                                              
 * The BHoM is free software: you can redistribute it and/or modify         
 * it under the terms of the GNU Lesser General Public License as published by  
 * the Free Software Foundation, either version 3.0 of the License, or          
 * (at your option) any later version.                                          
 *                                                                              
 * The BHoM is distributed in the hope that it will be useful,              
 * but WITHOUT ANY WARRANTY; without even the implied warranty of               
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the                 
 * GNU Lesser General Public License for more details.                          
 *                                                                            
 * You should have received a copy of the GNU Lesser General Public License     
 * along with this code. If not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.      
 */

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using BH.oM.Adapters.OneClickLCA;
using BH.oM.Base.Attributes;

namespace BH.Adapter.OneClickLCA
{
    public static partial class Convert
    {
        /***************************************************/
        /**** Public Fields                             ****/
        /***************************************************/

        public static readonly IReadOnlyList<string> LCAWorkbookSheets = new List<string>
        {
            m_InfoSheet, m_LineItemSheet, m_ListsSheet, m_UncertaintySheet
        };

        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Converts the sheets of an LCA results workbook. Everything missing from the workbook is recorded in one error.")]
        [Input("sheets", "The rows of each sheet, by sheet name.")]
        [Output("workbook", "The data of the workbook, or null if a sheet, a column or the line items are missing.")]
        public static LCAWorkbook FromLCAWorkbook(this Dictionary<string, List<object[]>> sheets)
        {
            if (sheets == null)
                return null;

            List<string> problems = LCAWorkbookSheets
                .Where(x => !sheets.ContainsKey(x))
                .Select(x => $"sheet '{x}' is missing")
                .ToList();

            List<object[]> Rows(string sheet) => sheets.ContainsKey(sheet) ? sheets[sheet] : null;

            LCAWorkbook workbook = new LCAWorkbook();
            ReadProjectInfo(workbook, Rows(m_InfoSheet), problems);
            ReadLineItems(workbook, Rows(m_LineItemSheet), problems);
            ReadElementMappings(workbook, Rows(m_ListsSheet), problems);
            ReadUncertaintyTables(workbook, Rows(m_ListsSheet), problems);
            ReadResourceScores(workbook, Rows(m_UncertaintySheet), problems);

            if (problems.Count == 0 && workbook.LineItems.Count == 0)
                problems.Add($"sheet '{m_LineItemSheet}' has no line items");

            if (problems.Count > 0)
            {
                BH.Engine.Base.Compute.RecordError($"The workbook does not have the structure of an LCA results workbook: {string.Join("; ", problems)}.");
                return null;
            }

            CheckContent(workbook);
            return workbook;
        }

        /***************************************************/
        /**** Private Methods - Sheets                  ****/
        /***************************************************/

        private static void ReadProjectInfo(LCAWorkbook workbook, List<object[]> rows, List<string> problems)
        {
            object Value(string label)
            {
                Table table = FindTable(rows, m_InfoSheet, problems, label);
                return table == null ? null : Cell(rows[table.HeaderRow], table.Columns[label] + 1);
            }

            workbook.ProjectName = Text(Value("Project name"));
            workbook.Name = workbook.ProjectName;
            workbook.GrossInternalArea = Number(Value("GIA")) ?? 0;
            workbook.RIBAStage = (int)(Number(Value("RIBA Stage")) ?? 0);
            workbook.Typology = Text(Value("UK NZCBS Typology"));
            workbook.ConstructionYear = (int)(Number(Value("Construction year")) ?? 0);
        }

        /***************************************************/

        private static void ReadLineItems(LCAWorkbook workbook, List<object[]> rows, List<string> problems)
        {
            const string decarbonised = "Global warming potential - Decarbonised scenario kg CO2e";
            const string nonDecarbonised = "Global warming potential - Non-Decarbonised scenario kg CO2e";

            Table table = FindTable(rows, m_LineItemSheet, problems, "Section", "Resource", "User input", "Unit", decarbonised, nonDecarbonised, "Building element", "Resource type");
            if (table == null)
                return;

            int invalid = 0;
            double Value(object[] row, string column)
            {
                object cell = table.Cell(row, column);
                double? number = Number(cell);
                if (number == null && Text(cell) != "")
                    invalid++;
                return number ?? 0;
            }

            foreach (object[] row in rows.Skip(table.HeaderRow + 1))
            {
                // Rows without a resource are the subtotals of the export
                string resource = Text(table.Cell(row, "Resource"));
                if (resource == "")
                    continue;

                workbook.LineItems.Add(new LCALineItem
                {
                    Section = Text(table.Cell(row, "Section")),
                    Resource = resource,
                    ResourceType = Text(table.Cell(row, "Resource type")),
                    BuildingElement = Text(table.Cell(row, "Building element")),
                    Quantity = Value(row, "User input"),
                    QuantityUnit = Text(table.Cell(row, "Unit")),
                    DecarbonisedCarbon = Value(row, decarbonised),
                    NonDecarbonisedCarbon = Value(row, nonDecarbonised)
                });
            }

            if (invalid > 0)
                BH.Engine.Base.Compute.RecordWarning($"{invalid} quantity or carbon values in sheet '{m_LineItemSheet}' are not numbers. They are read as 0.");
        }

        /***************************************************/

        private static void ReadElementMappings(LCAWorkbook workbook, List<object[]> rows, List<string> problems)
        {
            Table mapping = FindTable(rows, m_ListsSheet, problems, "RICSv2", "Detailed", "Basic", "BPD");
            if (mapping == null)
                return;

            workbook.ElementMappings = rows
                .Skip(mapping.HeaderRow + 1)
                .Select(x => new BuildingElementMapping
                {
                    BuildingElement = Text(mapping.Cell(x, "RICSv2")),
                    DetailedElement = Text(mapping.Cell(x, "Detailed")),
                    BasicElement = Text(mapping.Cell(x, "Basic")),
                    BuildingPerformanceCategory = Text(mapping.Cell(x, "BPD"))
                })
                .Where(x => x.BuildingElement != "" && x.BuildingElement != "Grand Total")
                .ToList();
        }

        /***************************************************/

        private static void CheckContent(LCAWorkbook workbook)
        {
            if (workbook.GrossInternalArea <= 0)
                BH.Engine.Base.Compute.RecordWarning("The GIA is missing or zero in the workbook, so results per square metre cannot be calculated.");

            // The workbook uses 0 for line items without a building element
            HashSet<string> known = new HashSet<string>(workbook.ElementMappings.Select(x => x.BuildingElement), StringComparer.OrdinalIgnoreCase);
            List<string> unknown = workbook.LineItems
                .Select(x => x.BuildingElement == "" ? "0" : x.BuildingElement)
                .Distinct()
                .Where(x => !known.Contains(x))
                .Select(x => x == "0" ? "(no building element)" : x)
                .ToList();

            if (unknown.Count > 0)
                BH.Engine.Base.Compute.RecordWarning($"These building elements are in the line items but not in sheet '{m_ListsSheet}': {string.Join("; ", unknown)}.");
        }

        /***************************************************/
        /**** Private Methods - Cells                   ****/
        /***************************************************/

        private static Table FindTable(List<object[]> rows, string sheet, List<string> problems, params string[] headers)
        {
            // A missing sheet is already reported
            if (rows == null)
                return null;

            // Use the row with the most matching headers, so that a missing column can be named
            Table best = new Table();
            for (int i = 0; i < rows.Count && best.Columns.Count < headers.Length; i++)
            {
                Dictionary<string, int> columns = new Dictionary<string, int>();
                for (int j = 0; j < rows[i].Length; j++)
                {
                    string text = Text(rows[i][j]);
                    string header = text == "" ? null : headers.FirstOrDefault(x => string.Equals(x, text, StringComparison.OrdinalIgnoreCase));
                    if (header != null && !columns.ContainsKey(header))
                        columns[header] = j;
                }

                if (columns.Count > best.Columns.Count)
                    best = new Table { HeaderRow = i, Columns = columns };
            }

            List<string> missing = headers.Where(x => !best.Columns.ContainsKey(x)).ToList();
            problems.AddRange(missing.Select(x => $"'{x}' is missing from sheet '{sheet}'"));
            return missing.Count == 0 ? best : null;
        }

        /***************************************************/

        private static object Cell(object[] row, int column)
        {
            return column >= 0 && column < row.Length ? row[column] : null;
        }

        /***************************************************/

        private static string Text(object cell)
        {
            string text = System.Convert.ToString(cell, CultureInfo.InvariantCulture) ?? "";
            return Regex.Replace(text, @"\s+", " ").Trim().Replace('\u2082', '2'); // Read the subscript in CO2 as a normal 2
        }

        /***************************************************/

        private static double? Number(object cell)
        {
            if (cell is double number)
                return number;

            return double.TryParse(Text(cell), NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ? parsed : (double?)null;
        }

        /***************************************************/
        /**** Private Classes                           ****/
        /***************************************************/

        private class Table
        {
            public int HeaderRow { get; set; } = -1;

            public Dictionary<string, int> Columns { get; set; } = new Dictionary<string, int>();

            public object Cell(object[] row, string column)
            {
                return Convert.Cell(row, Columns[column]);
            }
        }

        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private const string m_InfoSheet = "Input | Basic Info";
        private const string m_LineItemSheet = "Input | OneClick Results file";
        private const string m_ListsSheet = "Lists";

        /***************************************************/
    }
}
