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
    [System.ComponentModel.Description("Tests calculating the uncertainty factor and the results with contingency.")]
    public class LCAUncertainty_Tests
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
        public void LCAUncertainty_ScoredResources_GiveTheThreeParts()
        {
            LCAUncertainty uncertainty = Workbook().LCAUncertainty();

            Assert.Multiple(() =>
            {
                Assert.That(uncertainty.Resources.Select(x => (x.Name, x.Share)), Is.EqualTo(new[] { ("Steel", 0.75), ("Carpet", 0.25) }));
                Assert.That(uncertainty.Resources.Select(x => x.CarbonDataScore), Is.EqualTo(new[] { 30.0, 6 }));
                Assert.That(uncertainty.Contingency, Is.EqualTo(0.06));
                Assert.That(uncertainty.CarbonDataFactor, Is.EqualTo(0.04), "The score is 24");
                Assert.That(uncertainty.QuantitiesFactor, Is.EqualTo(0.02), "The score is 1.25");
                Assert.That(uncertainty.Factor, Is.EqualTo(0.12).Within(1e-9));
                Assert.That(Warnings(), Is.Empty);
            });
        }

        /***************************************************/

        [Test]
        public void LCAResults_Contingency_LeavesOutSiteActivitiesAndOperational()
        {
            LCAResults results = Workbook().LCAResults();

            Assert.Multiple(() =>
            {
                Assert.That(results.Upfront.Total.CarbonWithContingency, Is.EqualTo(600 * 1.12 + 100).Within(1e-9));
                Assert.That(results.Upfront.Total.CarbonWithContingencyPerArea, Is.EqualTo(7.72).Within(1e-9));
                Assert.That(results.WholeLife.Operational.CarbonWithContingency, Is.EqualTo(900));
                Assert.That(results.WholeLife.BasicElements.Sum(x => x.CarbonWithContingency), Is.EqualTo(results.WholeLife.Total.CarbonWithContingency).Within(1e-9));
            });
        }

        /***************************************************/

        [Test]
        public void LCAUncertainty_Stage2_UsesOnlyTheContingency()
        {
            LCAWorkbook workbook = Workbook();
            workbook.RIBAStage = 2;
            workbook.ResourceScores.Clear();

            Assert.That(workbook.LCAUncertainty().Factor, Is.EqualTo(0.15));
            Assert.That(Warnings(), Is.Empty);
        }

        /***************************************************/

        [Test]
        public void LCAUncertainty_ChangedScore_ChangesTheFactor()
        {
            LCAWorkbook workbook = Workbook();
            workbook.ResourceScores[0].Quantities = "Sufficient";

            Assert.That(workbook.LCAUncertainty().QuantitiesFactor, Is.EqualTo(0.04), "The score is 5");
        }

        /***************************************************/

        [Test]
        public void LCAUncertainty_MissingScores_UsesTheWorstAndNamesTheResource()
        {
            LCAWorkbook workbook = Workbook();
            workbook.ResourceScores.RemoveAt(0);

            LCAUncertainty uncertainty = workbook.LCAUncertainty();

            Assert.That(uncertainty.Resources[0].CarbonDataScore, Is.EqualTo(0));
            Assert.That(uncertainty.Resources[0].QuantitiesScore, Is.EqualTo(5));
            Assert.That(Warnings().Single(), Does.Contain("Steel").And.Not.Contain("Carpet"));
        }

        /***************************************************/

        [Test]
        public void LCAResults_StageWithoutContingency_GivesAWarning()
        {
            LCAWorkbook workbook = Workbook();
            workbook.RIBAStage = 1;

            CarbonResult total = workbook.LCAResults().Upfront.Total;

            Assert.That(total.Carbon, Is.EqualTo(700));
            Assert.That(total.CarbonWithContingency, Is.NaN);
            Assert.That(Warnings().Single(), Does.Contain("RIBA stage 1"));
        }

        /***************************************************/

        [Test]
        public void LCAUncertainty_ManyResources_ScoresOnlyTheTopTen()
        {
            LCAWorkbook workbook = Workbook();
            workbook.LineItems.AddRange(Enumerable.Range(1, 12).Select(x => Item("A4", $"Resource {x}", x)));

            LCAUncertainty uncertainty = workbook.LCAUncertainty();

            Assert.That(uncertainty.Resources, Has.Count.EqualTo(10));
            Assert.That(uncertainty.Resources.Last().Name, Is.EqualTo("Resource 5"));
            Assert.That(uncertainty.Resources.Sum(x => x.Share), Is.EqualTo(1).Within(1e-9));
        }

        /***************************************************/
        /**** Helpers                                   ****/
        /***************************************************/

        private static List<string> Warnings()
        {
            return BH.Engine.Base.Query.CurrentEvents().Where(x => x.Type == BH.oM.Base.Debugging.EventType.Warning).Select(x => x.Message).ToList();
        }

        /***************************************************/

        private static LCALineItem Item(string section, string resource, double carbon)
        {
            return new LCALineItem { Section = section, Resource = resource, BuildingElement = "1.Substructure", NonDecarbonisedCarbon = carbon, DecarbonisedCarbon = carbon };
        }

        /***************************************************/

        private static ResourceScore Score(string resource, string carbonData, string quantities)
        {
            return new ResourceScore
            {
                Resource = resource,
                Geography = carbonData,
                Technology = carbonData,
                ProductSpecificity = carbonData,
                ReferenceYear = carbonData,
                Granularity = carbonData,
                Verification = carbonData,
                Quantities = quantities
            };
        }

        /***************************************************/

        private static LCAWorkbook Workbook()
        {
            return new LCAWorkbook
            {
                GrossInternalArea = 100,
                RIBAStage = 3,
                ElementMappings = new List<BuildingElementMapping> { new BuildingElementMapping { BuildingElement = "1.Substructure", DetailedElement = "1.Substructure", BasicElement = "Substructure", BuildingPerformanceCategory = "Structure" } },
                LineItems = new List<LCALineItem>
                {
                    Item("A1-A3 Product stage (excl. sequestered carbon)", "Steel", 500),
                    Item("A4", "Steel", 100),
                    Item("A5-2", "Steel", 100),
                    Item("C3", "Steel", 50),
                    Item("B4", "Carpet", 250),
                    Item("B6-electricity", "Electricity", 900)
                },
                ResourceScores = new List<ResourceScore> { Score("Steel", "Good", "Good"), Score("Carpet", "Poor", "Fair") },
                CarbonDataScores = new List<CarbonDataScore>
                {
                    new CarbonDataScore { Label = "Good", Geography = 5, Technology = 5, ProductSpecificity = 5, ReferenceYear = 5, Granularity = 5, Verification = 5 },
                    new CarbonDataScore { Label = "Poor", Geography = 1, Technology = 1, ProductSpecificity = 1, ReferenceYear = 1, Granularity = 1, Verification = 1 }
                },
                QuantityScores = new Dictionary<string, double> { { "Very good", 0 }, { "Good", 1 }, { "Fair", 2 }, { "Sufficient", 5 } },
                CarbonDataBands = Bands((0, 0.07), (20, 0.04), (30, 0.02)),
                QuantityBands = Bands((0, 0), (1, 0.02), (3, 0.04)),
                Contingencies = new Dictionary<int, double> { { 2, 0.15 }, { 3, 0.06 } }
            };
        }

        /***************************************************/

        private static List<UncertaintyBand> Bands(params (double Minimum, double Factor)[] bands)
        {
            return bands.Select(x => new UncertaintyBand { MinimumScore = x.Minimum, Factor = x.Factor }).ToList();
        }

        /***************************************************/
    }
}
