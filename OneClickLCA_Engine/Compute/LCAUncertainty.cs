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

        [Description("Calculates the uncertainty factor: the contingency for the RIBA stage, plus a carbon data factor and a quantities factor. \n" +
            "The last two come from the scores of the 10 resources with the most whole life carbon, weighted by their carbon, and are 0 at RIBA stage 2.")]
        [Input("workbook", "The data of the LCA results workbook. The RIBA stage and the scores can be changed after it is read, to see their effect.")]
        [Output("uncertainty", "The uncertainty factor, its three parts and the scored resources.")]
        public static LCAUncertainty LCAUncertainty(this LCAWorkbook workbook)
        {
            if (workbook == null)
            {
                BH.Engine.Base.Compute.RecordError("Cannot calculate the uncertainty factor because there is no workbook data.");
                return null;
            }

            LCAUncertainty uncertainty = new LCAUncertainty { Resources = ScoredResources(workbook) };

            if (workbook.RIBAStage != 2)
            {
                uncertainty.CarbonDataFactor = BandFactor(workbook.CarbonDataBands, uncertainty.Resources.Sum(x => x.Share * x.CarbonDataScore));
                uncertainty.QuantitiesFactor = BandFactor(workbook.QuantityBands, uncertainty.Resources.Sum(x => x.Share * x.QuantitiesScore));
            }

            if (workbook.Contingencies.TryGetValue(workbook.RIBAStage, out double contingency))
                uncertainty.Contingency = contingency;
            else
                BH.Engine.Base.Compute.RecordWarning($"There is no contingency for RIBA stage {workbook.RIBAStage}, so the results with contingency are not calculated.");

            uncertainty.Factor = uncertainty.Contingency + uncertainty.CarbonDataFactor + uncertainty.QuantitiesFactor;
            return uncertainty;
        }

        /***************************************************/
        /**** Private Methods                           ****/
        /***************************************************/

        private static List<ResourceUncertainty> ScoredResources(LCAWorkbook workbook)
        {
            List<ResourceUncertainty> resources = workbook.LineItems
                .Where(x => x.IsInScope(LCAScope.WholeLife) && !x.IsOperational())
                .GroupBy(x => x.Resource)
                .Select(x => new ResourceUncertainty { Name = x.Key, Carbon = x.Sum(y => y.NonDecarbonisedCarbon) })
                .OrderByDescending(x => x.Carbon)
                .ThenBy(x => x.Name, StringComparer.Ordinal)
                .Take(10)
                .ToList();

            double total = resources.Sum(x => x.Carbon);
            List<string> incomplete = new List<string>();
            foreach (ResourceUncertainty resource in resources)
            {
                ResourceScore score = workbook.ResourceScores.FirstOrDefault(x => x.Resource == resource.Name) ?? new ResourceScore();
                bool isComplete = true;

                double Points(string label, Func<CarbonDataScore, double> criterion)
                {
                    CarbonDataScore points = workbook.CarbonDataScores.FirstOrDefault(x => string.Equals(x.Label, label, StringComparison.OrdinalIgnoreCase));
                    isComplete &= points != null;
                    return points == null ? 0 : criterion(points);
                }

                resource.Share = total > 0 ? resource.Carbon / total : 0;
                resource.CarbonDataScore = Points(score.Geography, x => x.Geography)
                    + Points(score.Technology, x => x.Technology)
                    + Points(score.ProductSpecificity, x => x.ProductSpecificity)
                    + Points(score.ReferenceYear, x => x.ReferenceYear)
                    + Points(score.Granularity, x => x.Granularity)
                    + Points(score.Verification, x => x.Verification);

                // A missing label counts as the worst one, so that it never lowers the uncertainty
                List<double> quantities = workbook.QuantityScores
                    .Where(x => string.Equals(x.Key, score.Quantities, StringComparison.OrdinalIgnoreCase))
                    .Select(x => x.Value)
                    .ToList();
                isComplete &= quantities.Count > 0;
                resource.QuantitiesScore = (quantities.Count > 0 ? quantities : workbook.QuantityScores.Values.ToList()).DefaultIfEmpty(0).Max();

                if (!isComplete)
                    incomplete.Add(resource.Name);
            }

            if (incomplete.Count > 0 && workbook.RIBAStage != 2)
                BH.Engine.Base.Compute.RecordWarning($"These resources are in the top 10 but do not have all their scores, so the worst score is used: {string.Join("; ", incomplete)}.");

            return resources;
        }

        /***************************************************/

        private static double BandFactor(List<UncertaintyBand> bands, double score)
        {
            UncertaintyBand band = bands.OrderBy(x => x.MinimumScore).LastOrDefault(x => x.MinimumScore <= score);
            return band == null ? 0 : band.Factor;
        }

        /***************************************************/
    }
}
