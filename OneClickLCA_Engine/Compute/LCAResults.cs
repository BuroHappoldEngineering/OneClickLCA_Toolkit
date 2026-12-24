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
using System.Linq;
using BH.oM.Adapters.OneClickLCA;
using BH.oM.Base.Attributes;

namespace BH.Engine.Adapters.OneClickLCA
{
    public static partial class Compute
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Calculates the carbon results of a building from its One Click LCA line items, for upfront carbon and for whole life carbon with and without decarbonisation. \n" +
            "The results are given without and with contingency. Anything that cannot be counted is listed in the results and in a warning.")]
        [Input("workbook", "The data of the LCA results workbook. It can be changed after it is read, to see the effect on the results.")]
        [Output("results", "The carbon results, in kg CO2e and in kg CO2e per square metre.")]
        public static LCAResults LCAResults(this LCAWorkbook workbook)
        {
            if (workbook == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot calculate the results because there is no workbook data.");
                return null;
            }

            if (!(workbook.GrossInternalArea > 0))
                BH.Engine.Base.Compute.RecordWarning("The GIA is missing or zero, so the results per square metre are not calculated.");

            // The first mapping of an element is used, as in the workbook
            Dictionary<string, BuildingElementMapping> mappings = workbook.ElementMappings
                .GroupBy(x => x.BuildingElement, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);

            LCAUncertainty uncertainty = workbook.LCAUncertainty();
            LCAResults results = new LCAResults
            {
                Name = workbook.ProjectName,
                Upfront = ScopeResult(workbook, mappings, uncertainty.Factor, LCAScope.Upfront),
                WholeLife = ScopeResult(workbook, mappings, uncertainty.Factor, LCAScope.WholeLife),
                WholeLifeDecarbonised = ScopeResult(workbook, mappings, uncertainty.Factor, LCAScope.WholeLifeDecarbonised),
                Uncertainty = uncertainty
            };

            List<string> notCounted = results.Upfront.NotCounted
                .Concat(results.WholeLife.NotCounted)
                .Select(x => x.Name)
                .Distinct()
                .ToList();

            if (notCounted.Count > 0)
                BH.Engine.Base.Compute.RecordWarning($"Some line items are not fully counted in the results: {string.Join("; ", notCounted)}.");

            return results;
        }

        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static LCAScopeResult ScopeResult(LCAWorkbook workbook, Dictionary<string, BuildingElementMapping> mappings, double uncertainty, LCAScope scope)
        {
            double Carbon(LCALineItem item)
            {
                return scope == LCAScope.WholeLifeDecarbonised ? item.DecarbonisedCarbon : item.NonDecarbonisedCarbon;
            }

            CarbonResult Result(string name, IEnumerable<LCALineItem> items)
            {
                double carbon = items.Sum(Carbon);
                double withContingency = items.Sum(x => x.HasContingency() ? Carbon(x) * (1 + uncertainty) : Carbon(x));
                return new CarbonResult
                {
                    Name = name,
                    Carbon = carbon,
                    CarbonPerArea = workbook.GrossInternalArea > 0 ? carbon / workbook.GrossInternalArea : double.NaN,
                    CarbonWithContingency = withContingency,
                    CarbonWithContingencyPerArea = workbook.GrossInternalArea > 0 ? withContingency / workbook.GrossInternalArea : double.NaN
                };
            }

            // The workbook uses 0 for line items without a building element
            BuildingElementMapping Mapping(LCALineItem item)
            {
                mappings.TryGetValue(string.IsNullOrWhiteSpace(item.BuildingElement) ? "0" : item.BuildingElement, out BuildingElementMapping mapping);
                return mapping;
            }

            List<LCALineItem> inScope = workbook.LineItems.Where(x => x.IsInScope(scope)).ToList();
            List<LCALineItem> embodied = inScope.Where(x => !x.IsOperational()).ToList();
            List<IGrouping<BuildingElementMapping, LCALineItem>> elements = embodied.GroupBy(Mapping).Where(x => x.Key != null).ToList();

            // The groups are in the order of the mappings, so that they do not depend on the order of the line items
            List<CarbonResult> Split(Func<BuildingElementMapping, string> group)
            {
                List<string> order = workbook.ElementMappings.Select(group).Distinct().ToList();
                return elements
                    .GroupBy(x => group(x.Key))
                    .OrderBy(x => order.IndexOf(x.Key))
                    .Select(x => Result(x.Key, x.SelectMany(y => y)))
                    .ToList();
            }

            IEnumerable<CarbonResult> unknownElements = embodied
                .Where(x => Mapping(x) == null)
                .GroupBy(x => string.IsNullOrWhiteSpace(x.BuildingElement) ? "(no building element)" : x.BuildingElement)
                .Select(x => Result(x.Key, x));

            IEnumerable<CarbonResult> unknownSections = workbook.LineItems
                .Where(x => x.LifeCycleStage() == "")
                .GroupBy(x => string.IsNullOrWhiteSpace(x.Section) ? "(no section)" : $"section {x.Section}")
                .Select(x => Result(x.Key, x));

            return new LCAScopeResult
            {
                Scope = scope,
                Total = Result("Total", embodied),
                Operational = Result("Operational", inScope.Where(x => x.IsOperational())),
                BasicElements = Split(x => x.BasicElement),
                DetailedElements = Split(x => x.DetailedElement),
                BuildingPerformance = Split(x => x.BuildingPerformanceCategory),
                Modules = inScope.GroupBy(x => x.Section).OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => Result(x.Key, x)).ToList(),
                NotCounted = unknownElements.Concat(unknownSections).ToList()
            };
        }

        /***************************************************/
    }
}
