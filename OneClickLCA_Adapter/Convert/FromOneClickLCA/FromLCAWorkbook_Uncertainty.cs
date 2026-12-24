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

using System.Collections.Generic;
using System.Linq;
using BH.oM.Adapters.OneClickLCA;

namespace BH.Adapter.OneClickLCA
{
    public static partial class Convert
    {
        /***************************************************/
        /**** Private Methods - Uncertainty             ****/
        /***************************************************/

        private static void ReadUncertaintyTables(LCAWorkbook workbook, List<object[]> rows, List<string> problems)
        {
            Table scores = FindTable(rows, m_ListsSheet, problems, m_CriteriaColumns);
            if (scores != null)
            {
                int label = scores.Columns["Geography"] - 1;
                workbook.CarbonDataScores = rows
                    .Skip(scores.HeaderRow + 1)
                    .TakeWhile(x => Text(Cell(x, label)) != "")
                    .Select(x => new CarbonDataScore
                    {
                        Label = Text(Cell(x, label)),
                        Geography = Number(scores.Cell(x, "Geography")) ?? 0,
                        Technology = Number(scores.Cell(x, "Technology")) ?? 0,
                        ProductSpecificity = Number(scores.Cell(x, "Product specificity")) ?? 0,
                        ReferenceYear = Number(scores.Cell(x, m_YearColumn)) ?? 0,
                        Granularity = Number(scores.Cell(x, "Granularity")) ?? 0,
                        Verification = Number(scores.Cell(x, "Verification")) ?? 0
                    })
                    .ToList();
            }

            Table quantities = FindTable(rows, m_ListsSheet, problems, "QUL score");
            if (quantities != null)
            {
                int column = quantities.Columns["QUL score"];
                foreach (object[] row in rows.Skip(quantities.HeaderRow + 1).TakeWhile(x => Text(Cell(x, column - 1)) != "" && Number(Cell(x, column)) != null))
                    workbook.QuantityScores[Text(Cell(row, column - 1))] = Number(Cell(row, column)).Value;
            }

            workbook.CarbonDataBands = ReadBands(rows, "Carbon data uncertainty factors", problems);
            workbook.QuantityBands = ReadBands(rows, "Quantities uncertainty factors", problems);

            Table contingencies = FindTable(rows, m_ListsSheet, problems, "RIBA Stage", "Contingency factor");
            if (contingencies != null)
            {
                foreach (object[] row in rows.Skip(contingencies.HeaderRow + 1))
                {
                    double? stage = Number(contingencies.Cell(row, "RIBA Stage"));
                    if (stage != null)
                        workbook.Contingencies[(int)stage.Value] = Number(contingencies.Cell(row, "Contingency factor")) ?? 0;
                }
            }
        }

        /***************************************************/

        private static List<UncertaintyBand> ReadBands(List<object[]> rows, string title, List<string> problems)
        {
            // The columns below the title are the lowest score, the highest score and the factor
            Table table = FindTable(rows, m_ListsSheet, problems, title);
            if (table == null)
                return new List<UncertaintyBand>();

            int column = table.Columns[title];
            return rows
                .Skip(table.HeaderRow + 1)
                .TakeWhile(x => Number(Cell(x, column)) != null)
                .Select(x => new UncertaintyBand
                {
                    MinimumScore = Number(Cell(x, column)).Value,
                    Factor = Number(Cell(x, column + 2)) ?? 0
                })
                .ToList();
        }

        /***************************************************/

        private static void ReadResourceScores(LCAWorkbook workbook, List<object[]> rows, List<string> problems)
        {
            Table carbonData = FindTable(rows, m_UncertaintySheet, problems, new[] { "EPD", "Ranking" }.Concat(m_CriteriaColumns).ToArray());
            Table quantities = FindTable(rows, m_UncertaintySheet, problems, "EPD", "Ranking", "Scoring");
            if (carbonData == null || quantities == null)
                return;

            IEnumerable<object[]> Ranked(Table table) => rows
                .Skip(table.HeaderRow + 1)
                .TakeWhile(x => Number(table.Cell(x, "Ranking")) != null)
                .Where(x => Text(table.Cell(x, "EPD")) != "");

            workbook.ResourceScores = Ranked(carbonData)
                .Select(x => new ResourceScore
                {
                    Resource = Text(carbonData.Cell(x, "EPD")),
                    Geography = Text(carbonData.Cell(x, "Geography")),
                    Technology = Text(carbonData.Cell(x, "Technology")),
                    ProductSpecificity = Text(carbonData.Cell(x, "Product specificity")),
                    ReferenceYear = Text(carbonData.Cell(x, m_YearColumn)),
                    Granularity = Text(carbonData.Cell(x, "Granularity")),
                    Verification = Text(carbonData.Cell(x, "Verification"))
                })
                .ToList();

            foreach (object[] row in Ranked(quantities))
            {
                string resource = Text(quantities.Cell(row, "EPD"));
                ResourceScore score = workbook.ResourceScores.FirstOrDefault(x => x.Resource == resource);
                if (score == null)
                {
                    score = new ResourceScore { Resource = resource };
                    workbook.ResourceScores.Add(score);
                }
                score.Quantities = Text(quantities.Cell(row, "Scoring"));
            }
        }

        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private const string m_UncertaintySheet = "Input | Uncertainty factor";
        private const string m_YearColumn = "EPD: year of data collection/ Generic data: reference year";
        private static readonly string[] m_CriteriaColumns = { "Geography", "Technology", "Product specificity", m_YearColumn, "Granularity", "Verification" };

        /***************************************************/
    }
}
