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

using BH.Engine.Adapters.OneClickLCA;
using BH.oM.Adapters.OneClickLCA;

namespace BH.Tests.Adapters.OneClickLCA
{
    [System.ComponentModel.Description("Tests calculating the carbon results from the data of an LCA results workbook.")]
    public class LCAResults_Tests
    {
        /***************************************************/
        /**** Tests                                     ****/
        /***************************************************/

        [SetUp]
        public void SetUp()
        {
            BH.Engine.Base.Compute.ClearCurrentEvents();
        }

        /***************************************************/

        [Test]
        public void LCAResults_Totals_CoverTheRightModules()
        {
            LCAResults results = Workbook().LCAResults();

            Assert.Multiple(() =>
            {
                Assert.That(results.Upfront.Total.Carbon, Is.EqualTo(1100 + 50), "A1-A5 without sequestered carbon");
                Assert.That(results.WholeLife.Total.Carbon, Is.EqualTo(1100 - 200 + 50 + 300 + 40), "A-C without B6-B7 and D");
                Assert.That(results.WholeLifeDecarbonised.Total.Carbon, Is.EqualTo(1100 - 200 + 50 + 150 + 20));
                Assert.That(results.Upfront.Operational.Carbon, Is.EqualTo(0));
                Assert.That(results.WholeLife.Operational.Carbon, Is.EqualTo(5000));
                Assert.That(results.WholeLifeDecarbonised.Operational.Carbon, Is.EqualTo(1000));
                Assert.That(results.WholeLife.Total.CarbonPerArea, Is.EqualTo(12.9).Within(1e-9));
            });
            Assert.That(Warnings(), Is.Empty);
        }

        /***************************************************/

        [Test]
        public void LCAResults_Splits_AddUpToTheTotal()
        {
            LCAResults results = Workbook().LCAResults();

            Assert.Multiple(() =>
            {
                foreach (LCAScopeResult scope in new[] { results.Upfront, results.WholeLife, results.WholeLifeDecarbonised })
                {
                    Assert.That(scope.BasicElements.Sum(x => x.Carbon), Is.EqualTo(scope.Total.Carbon));
                    Assert.That(scope.DetailedElements.Sum(x => x.Carbon), Is.EqualTo(scope.Total.Carbon));
                    Assert.That(scope.BuildingPerformance.Sum(x => x.Carbon), Is.EqualTo(scope.Total.Carbon));
                    Assert.That(scope.Modules.Sum(x => x.Carbon), Is.EqualTo(scope.Total.Carbon + scope.Operational.Carbon));
                    Assert.That(scope.NotCounted, Is.Empty);
                }

                Assert.That(results.WholeLife.BasicElements.Select(x => (x.Name, x.Carbon)), Is.EqualTo(new[] { ("Not classified", 50.0), ("Superstructure", 1240.0) }));
                Assert.That(results.WholeLife.DetailedElements.Select(x => (x.Name, x.Carbon)), Is.EqualTo(new[] { ("Not classified", 50.0), ("2.1 Frame", 940.0), ("2.2 Floors", 300.0) }));
                Assert.That(results.Upfront.Modules.Select(x => x.Name), Is.EqualTo(new[] { "A1-A3 Product stage (excl. sequestered carbon)", "A5-2" }));
            });
        }

        /***************************************************/

        [Test]
        public void LCAResults_ChangedData_ChangesTheResults()
        {
            LCAWorkbook workbook = Workbook();
            double before = workbook.LCAResults().Upfront.Total.CarbonPerArea;

            workbook.GrossInternalArea = 50;
            Assert.That(workbook.LCAResults().Upfront.Total.CarbonPerArea, Is.EqualTo(2 * before));

            workbook.LineItems[0].NonDecarbonisedCarbon += 100;
            Assert.That(workbook.LCAResults().Upfront.Total.Carbon, Is.EqualTo(1250));
        }

        /***************************************************/

        [Test]
        public void LCAResults_UnknownElementOrSection_IsListedAsNotCounted()
        {
            LCAWorkbook workbook = Workbook();
            workbook.LineItems.Add(Item("A4", "9.Unknown", 7, 7));
            workbook.LineItems.Add(Item("default", "2.1.1 Columns", 8, 8));

            LCAScopeResult upfront = workbook.LCAResults().Upfront;

            Assert.That(upfront.NotCounted.Select(x => (x.Name, x.Carbon)), Is.EqualTo(new[] { ("9.Unknown", 7.0), ("section default", 8.0) }));
            Assert.That(upfront.Total.Carbon, Is.EqualTo(1157), "The unknown element is in the total, the unknown section is not");
            Assert.That(upfront.BasicElements.Sum(x => x.Carbon), Is.EqualTo(1150));
            Assert.That(Warnings().Single(), Does.Contain("9.Unknown; section default"));
        }

        /***************************************************/

        [TestCase(0)]
        [TestCase(double.NaN)]
        public void LCAResults_MissingArea_GivesAWarning(double area)
        {
            LCAWorkbook workbook = Workbook();
            workbook.GrossInternalArea = area;

            CarbonResult total = workbook.LCAResults().Upfront.Total;

            Assert.That(total.Carbon, Is.EqualTo(1150));
            Assert.That(total.CarbonPerArea, Is.NaN);
            Assert.That(Warnings().Single(), Does.Contain("GIA"));
        }

        /***************************************************/

        [TestCase("A0", "A0")]
        [TestCase("A1-A3 Sequestered Carbon", "A1")]
        [TestCase("A5-3", "A5")]
        [TestCase("B6-fuel/heating", "B6")]
        [TestCase("C3-balancing", "C3")]
        [TestCase("D", "D")]
        [TestCase("default", "")]
        [TestCase("", "")]
        public void LifeCycleStage_Section_GivesTheStage(string section, string stage)
        {
            Assert.That(new LCALineItem { Section = section }.LifeCycleStage(), Is.EqualTo(stage));
        }

        /***************************************************/
        /**** Helpers                                   ****/
        /***************************************************/

        private static List<string> Warnings()
        {
            return BH.Engine.Base.Query.CurrentEvents().Where(x => x.Type == BH.oM.Base.Debugging.EventType.Warning).Select(x => x.Message).ToList();
        }

        /***************************************************/

        private static LCALineItem Item(string section, string element, double decarbonised, double nonDecarbonised)
        {
            return new LCALineItem { Section = section, BuildingElement = element, DecarbonisedCarbon = decarbonised, NonDecarbonisedCarbon = nonDecarbonised };
        }

        /***************************************************/

        private static LCAWorkbook Workbook()
        {
            return new LCAWorkbook
            {
                GrossInternalArea = 100,
                RIBAStage = 2,
                Contingencies = new Dictionary<int, double> { { 2, 0.15 } },
                ElementMappings = new List<BuildingElementMapping>
                {
                    new BuildingElementMapping { BuildingElement = "0", DetailedElement = "Not classified", BasicElement = "Not classified", BuildingPerformanceCategory = "Not included" },
                    new BuildingElementMapping { BuildingElement = "2.1.1 Columns", DetailedElement = "2.1 Frame", BasicElement = "Superstructure", BuildingPerformanceCategory = "Structure" },
                    new BuildingElementMapping { BuildingElement = "2.2.1 Slabs", DetailedElement = "2.2 Floors", BasicElement = "Superstructure", BuildingPerformanceCategory = "Structure" }
                },
                LineItems = new List<LCALineItem>
                {
                    Item("A1-A3 Product stage (excl. sequestered carbon)", "2.1.1 Columns", 1100, 1100),
                    Item("A1-A3 Sequestered Carbon", "2.1.1 Columns", -200, -200),
                    Item("A5-2", "", 50, 50),
                    Item("B4", "2.2.1 Slabs", 150, 300),
                    Item("B6-electricity", "", 1000, 5000),
                    Item("C3-balancing", "2.1.1 Columns", 20, 40),
                    Item("D", "2.1.1 Columns", -30, -60)
                }
            };
        }

        /***************************************************/
    }
}
