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

using System.Globalization;
using System.IO.Compression;
using System.Security;
using BH.Adapter.OneClickLCA;
using BH.oM.Adapters.OneClickLCA;
using BH.oM.Base.Debugging;

namespace BH.Tests.Adapters.OneClickLCA
{
    [System.ComponentModel.Description("Tests reading an LCA results workbook. The workbook is made up here, so no project data is needed.")]
    public class LCAWorkbook_Tests
    {
        private const string InfoSheet = "Input | Basic Info";
        private const string LineItemSheet = "Input | OneClick Results file";
        private const string UncertaintySheet = "Input | Uncertainty factor";
        private const string YearColumn = "EPD: year of data collection/ Generic data: reference year";

        private string m_Path = "";

        /***************************************************/
        /**** Set up                                    ****/
        /***************************************************/

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            // The first adapter loads the BHoM, which records events of its own
            new OneClickLCAAdapter();
        }

        [SetUp]
        public void SetUp()
        {
            m_Path = Path.Combine(Path.GetTempPath(), $"LCAWorkbook_{Guid.NewGuid()}.xlsx");
            BH.Engine.Base.Compute.ClearCurrentEvents();
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(m_Path);
        }

        /***************************************************/
        /**** Tests                                     ****/
        /***************************************************/

        [Test]
        public void Pull_ValidWorkbook_ReadsEverySheet()
        {
            Write(m_Path, Sheets());
            LCAWorkbook workbook = Pull(m_Path)!;

            Assert.That(workbook, Is.Not.Null);
            Assert.That(Events(), Is.Empty);
            Assert.Multiple(() =>
            {
                Assert.That(workbook.ProjectName, Is.EqualTo("Test building"));
                Assert.That(workbook.GrossInternalArea, Is.EqualTo(1000));
                Assert.That(workbook.RIBAStage, Is.EqualTo(3));
                Assert.That(workbook.Typology, Is.EqualTo("New - Retail"));
                Assert.That(workbook.ConstructionYear, Is.EqualTo(2028));

                LCALineItem item = workbook.LineItems[1];
                Assert.That(item.Section, Is.EqualTo("A4"));
                Assert.That(item.Resource, Is.EqualTo("Concrete X"));
                Assert.That(item.ResourceType, Is.EqualTo("Concrete"));
                Assert.That(item.BuildingElement, Is.EqualTo("1.Substructure"));
                Assert.That(item.Quantity, Is.EqualTo(5.5));
                Assert.That(item.QuantityUnit, Is.EqualTo("m3"));
                Assert.That(item.DecarbonisedCarbon, Is.EqualTo(20));
                Assert.That(item.NonDecarbonisedCarbon, Is.EqualTo(30));

                BuildingElementMapping mapping = workbook.ElementMappings.Single(x => x.BuildingElement == "1.Substructure");
                Assert.That(mapping.DetailedElement, Is.EqualTo("1.Substructure"));
                Assert.That(mapping.BasicElement, Is.EqualTo("Substructure"));
                Assert.That(mapping.BuildingPerformanceCategory, Is.EqualTo("Structure"));
                Assert.That(workbook.ElementMappings, Has.Count.EqualTo(3), "Grand Total is not a building element");

                Assert.That(workbook.CarbonDataScores.Select(x => x.Label), Is.EqualTo(new[] { "Good", "Poor" }));
                Assert.That(workbook.CarbonDataScores[0].ReferenceYear, Is.EqualTo(6));
                Assert.That(workbook.CarbonDataScores[0].Verification, Is.EqualTo(4));
                Assert.That(workbook.QuantityScores, Is.EqualTo(new Dictionary<string, double> { { "Very good", 0 }, { "Good", 1 } }));
                Assert.That(workbook.QuantityBands.Select(x => x.Factor), Is.EqualTo(new[] { 0, 0.01 }));
                Assert.That(workbook.CarbonDataBands.Select(x => x.MinimumScore), Is.EqualTo(new[] { 0.0, 10 }));
                Assert.That(workbook.Contingencies, Is.EqualTo(new Dictionary<int, double> { { 2, 0.15 }, { 3, 0.06 } }));

                ResourceScore score = workbook.ResourceScores.Single();
                Assert.That(score.Resource, Is.EqualTo("Concrete X"));
                Assert.That(score.Geography, Is.EqualTo("Good"), "The label is read, not the points further right");
                Assert.That(score.Verification, Is.EqualTo("Poor"));
                Assert.That(score.Quantities, Is.EqualTo("Very good"));
            });
        }

        /***************************************************/

        [Test]
        public void Convert_SubtotalRows_AreNotLineItems()
        {
            LCAWorkbook workbook = Read(Sheets())!;

            Assert.That(workbook.LineItems, Has.Count.EqualTo(2));
            Assert.That(workbook.LineItems.Sum(x => x.NonDecarbonisedCarbon), Is.EqualTo(230));
        }

        /***************************************************/

        [TestCase(InfoSheet)]
        [TestCase(LineItemSheet)]
        [TestCase("Lists")]
        [TestCase(UncertaintySheet)]
        public void Convert_MissingSheet_NamesTheSheet(string sheet)
        {
            Dictionary<string, List<object?[]>> sheets = Sheets();
            sheets.Remove(sheet);

            Assert.That(Read(sheets), Is.Null);
            Assert.That(Events(EventType.Error).Single(), Does.Contain($"sheet '{sheet}' is missing"));
        }

        /***************************************************/

        [TestCase(InfoSheet, "GIA")]
        [TestCase(LineItemSheet, "Building element")]
        [TestCase("Lists", "BPD")]
        [TestCase("Lists", "QUL score")]
        [TestCase(UncertaintySheet, "Scoring")]
        public void Convert_MissingColumn_NamesTheColumn(string sheet, string column)
        {
            Dictionary<string, List<object?[]>> sheets = Sheets();
            foreach (object?[] row in sheets[sheet])
            {
                int index = Array.IndexOf(row, column);
                if (index >= 0)
                    row[index] = "Something else";
            }

            Assert.That(Read(sheets), Is.Null);
            Assert.That(Events(EventType.Error).Single(), Does.Contain($"'{column}' is missing from sheet '{sheet}'"));
        }

        /***************************************************/

        [Test]
        public void Convert_UnknownBuildingElement_IsReportedAndKept()
        {
            Dictionary<string, List<object?[]>> sheets = Sheets();
            sheets[LineItemSheet][2][6] = "9.Unknown";

            LCAWorkbook workbook = Read(sheets)!;

            Assert.That(workbook.LineItems, Has.Count.EqualTo(2));
            Assert.That(Events(EventType.Warning).Single(), Does.Contain("9.Unknown"));
        }

        /***************************************************/

        [Test]
        public void Convert_MissingArea_GivesAWarning()
        {
            Dictionary<string, List<object?[]>> sheets = Sheets();
            sheets[InfoSheet][1][1] = null;

            Assert.That(Read(sheets), Is.Not.Null);
            Assert.That(Events(EventType.Warning).Single(), Does.Contain("GIA"));
        }

        /***************************************************/

        [Test]
        public void Convert_CarbonThatIsNotANumber_GivesAWarning()
        {
            Dictionary<string, List<object?[]>> sheets = Sheets();
            sheets[LineItemSheet][1][5] = "n/a";

            Assert.That(Read(sheets)!.LineItems[0].NonDecarbonisedCarbon, Is.EqualTo(0));
            Assert.That(Events(EventType.Warning).Single(), Does.Contain("1 quantity or carbon values"));
        }

        /***************************************************/

        [Test]
        public void Convert_NoLineItems_GivesAnError()
        {
            Dictionary<string, List<object?[]>> sheets = Sheets();
            sheets[LineItemSheet].RemoveRange(1, 3);

            Assert.That(Read(sheets), Is.Null);
            Assert.That(Events(EventType.Error).Single(), Does.Contain("no line items"));
        }

        /***************************************************/

        [Test]
        public void Pull_WorkbookOpenForEditing_IsReadAndNotChanged()
        {
            Write(m_Path, Sheets());
            byte[] before = File.ReadAllBytes(m_Path);

            // Excel keeps the file open for writing and lets others read it
            using (new FileStream(m_Path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
                Assert.That(Pull(m_Path), Is.Not.Null);

            Assert.That(File.ReadAllBytes(m_Path), Is.EqualTo(before));
        }

        /***************************************************/

        [Test]
        public void Pull_FileThatCannotBeRead_GivesAnError()
        {
            Assert.That(Pull(m_Path), Is.Null, "The file does not exist");
            Assert.That(Events(EventType.Error).Single(), Does.Contain("not found"));

            BH.Engine.Base.Compute.ClearCurrentEvents();
            File.WriteAllText(m_Path, "This is not a workbook");
            Assert.That(Pull(m_Path), Is.Null, "The file is not a workbook");
            Assert.That(Events(EventType.Error).Single(), Does.Contain("Failed to read"));
        }

        /***************************************************/
        /**** Helpers                                   ****/
        /***************************************************/

        private static LCAWorkbook? Read(Dictionary<string, List<object?[]>> sheets)
        {
            return sheets.FromLCAWorkbook();
        }

        /***************************************************/

        private static LCAWorkbook? Pull(string path)
        {
            return new OneClickLCAAdapter().Pull(new LCAWorkbookRequest { FilePath = path }).OfType<LCAWorkbook>().SingleOrDefault();
        }

        /***************************************************/

        private static List<string> Events(EventType? type = null)
        {
            return BH.Engine.Base.Query.CurrentEvents().Where(x => type == null || x.Type == type).Select(x => x.Message).ToList();
        }

        /***************************************************/

        private static Dictionary<string, List<object?[]>> Sheets()
        {
            return new Dictionary<string, List<object?[]>>
            {
                [InfoSheet] = new List<object?[]>
                {
                    new object?[] { "Project name", "Test building" },
                    new object?[] { "GIA", 1000, "m2" },
                    new object?[] { "RIBA Stage", 3 },
                    new object?[] { "UK NZCBS Typology", "New - Retail" },
                    new object?[] { "Construction year", "2028" }
                },
                [LineItemSheet] = new List<object?[]>
                {
                    new object?[] { "Section", "Resource", "User input", "Unit", "Global warming potential - Decarbonised scenario kg CO\u2082e", "Global warming potential - Non-Decarbonised scenario kg CO\u2082e", "Building element", "Resource type" },
                    new object?[] { "A1-A3 Product stage (excl. sequestered carbon)", "Concrete X", 5.5, "m3", 100, 200, "1.Substructure", "Concrete" },
                    new object?[] { "A4", "Concrete X", 5.5, "m3", 20, 30, "1.Substructure", "Concrete" },
                    new object?[] { "A4", null, null, null, 120, 230, "1.Substructure", null }
                },
                [UncertaintySheet] = new List<object?[]>
                {
                    new object?[] { "EPD", "Ranking", "Geography", "Technology", "Product specificity", YearColumn, "Granularity", "Verification", "Geography" },
                    new object?[] { "Concrete X", 1, "Good", "Good", "Poor", "Good", "Good", "Poor", 7 },
                    new object?[] { null },
                    new object?[] { "EPD", "Ranking", "Scoring" },
                    new object?[] { "Concrete X", 1, "Very good" }
                },
                ["Another sheet"] = new List<object?[]> { new object?[] { "Not needed" } },
                ["Lists"] = new List<object?[]>
                {
                    new object?[] { null, null, null, null, null, "Geography", "Technology", "Product specificity", YearColumn, "Granularity", "Verification", "RIBA Stage", "Contingency factor" },
                    new object?[] { "RICSv2", "Detailed", "Basic", "BPD", "Good", 7, 4, 5, 6, 4, 4 },
                    new object?[] { 0, "Not classified", "Not classified", "Not included", "Poor", 2, 1, 2, 2, 2, 0, 2, 0.15 },
                    new object?[] { "1.Substructure", "1.Substructure", "Substructure", "Structure", null, null, null, null, null, null, null, 3, 0.06 },
                    new object?[] { "Not classified", "Not classified", "Not classified", "Not included", null, "QUL score" },
                    new object?[] { "Grand Total", "Grand Total", "Grand Total", "Grand Total", "Very good", 0 },
                    new object?[] { null, null, null, null, "Good", 1 },
                    new object?[] { null, null, null, null, "Quantities uncertainty factors" },
                    new object?[] { null, null, null, null, 0, 0.5, 0 },
                    new object?[] { null, null, null, null, 0.5, 1, 0.01 },
                    new object?[] { null, null, null, null, "Carbon data uncertainty factors" },
                    new object?[] { null, null, null, null, 0, 10, 0.07 },
                    new object?[] { null, null, null, null, 10, 15, 0.06 }
                }
            };
        }

        /***************************************************/

        private static void Write(string path, Dictionary<string, List<object?[]>> sheets)
        {
            const string main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            const string relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
            const string packages = "http://schemas.openxmlformats.org/package/2006";

            using ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Create);
            void Add(string name, string content)
            {
                using StreamWriter writer = new StreamWriter(zip.CreateEntry(name).Open());
                writer.Write(content);
            }

            string Cell(object? value) => value switch
            {
                null => "<c/>",
                string text => $"<c t=\"inlineStr\"><is><t>{SecurityElement.Escape(text)}</t></is></c>",
                _ => $"<c><v>{System.Convert.ToString(value, CultureInfo.InvariantCulture)}</v></c>"
            };

            List<string> names = sheets.Keys.ToList();
            Add("[Content_Types].xml", $"<Types xmlns=\"{packages}/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/></Types>");
            Add("_rels/.rels", $"<Relationships xmlns=\"{packages}/relationships\"><Relationship Id=\"rId1\" Type=\"{relationships}/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            Add("xl/workbook.xml", $"<workbook xmlns=\"{main}\" xmlns:r=\"{relationships}\"><sheets>{string.Concat(names.Select((x, i) => $"<sheet name=\"{x}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>"))}</sheets></workbook>");
            Add("xl/_rels/workbook.xml.rels", $"<Relationships xmlns=\"{packages}/relationships\">{string.Concat(names.Select((x, i) => $"<Relationship Id=\"rId{i + 1}\" Type=\"{relationships}/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>"))}</Relationships>");
            for (int i = 0; i < names.Count; i++)
                Add($"xl/worksheets/sheet{i + 1}.xml", $"<worksheet xmlns=\"{main}\"><sheetData>{string.Concat(sheets[names[i]].Select(row => $"<row>{string.Concat(row.Select(Cell))}</row>"))}</sheetData></worksheet>");
        }

        /***************************************************/
    }
}
