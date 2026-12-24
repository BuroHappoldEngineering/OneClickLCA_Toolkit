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
using System.ComponentModel;
using BH.oM.Base;
using BH.oM.Quantities.Attributes;

namespace BH.oM.Adapters.OneClickLCA
{
    [Description("The data read from an LCA results workbook: the project information, the One Click LCA line items, the groups of the building elements and the uncertainty scores.")]
    public class LCAWorkbook : BHoMObject
    {
        /***************************************************/
        /**** Properties                                ****/
        /***************************************************/

        [Description("Name of the project.")]
        public virtual string ProjectName { get; set; } = "";

        [Description("Gross internal area (GIA) of the building, used to calculate the results per square metre.")]
        [Area]
        public virtual double GrossInternalArea { get; set; } = 0;

        [Description("RIBA stage of the project, used to find the contingency.")]
        public virtual int RIBAStage { get; set; } = 0;

        [Description("Building typology of the UK Net Zero Carbon Buildings Standard (NZCBS). Empty if not set in the workbook.")]
        public virtual string Typology { get; set; } = "";

        [Description("Year of construction. 0 if not set in the workbook.")]
        public virtual int ConstructionYear { get; set; } = 0;

        [Description("The One Click LCA line items. The subtotal rows of the One Click LCA export are not included.")]
        public virtual List<LCALineItem> LineItems { get; set; } = new List<LCALineItem>();

        [Description("The groups that each building element belongs to.")]
        public virtual List<BuildingElementMapping> ElementMappings { get; set; } = new List<BuildingElementMapping>();

        [Description("The data quality labels given to the resources with the most carbon.")]
        public virtual List<ResourceScore> ResourceScores { get; set; } = new List<ResourceScore>();

        [Description("The points for each carbon data quality label.")]
        public virtual List<CarbonDataScore> CarbonDataScores { get; set; } = new List<CarbonDataScore>();

        [Description("The points for each quantities label.")]
        public virtual Dictionary<string, double> QuantityScores { get; set; } = new Dictionary<string, double>();

        [Description("The uncertainty factor for each range of the total carbon data score.")]
        public virtual List<UncertaintyBand> CarbonDataBands { get; set; } = new List<UncertaintyBand>();

        [Description("The uncertainty factor for each range of the total quantities score.")]
        public virtual List<UncertaintyBand> QuantityBands { get; set; } = new List<UncertaintyBand>();

        [Description("The contingency for each RIBA stage, where 0.1 is 10%.")]
        public virtual Dictionary<int, double> Contingencies { get; set; } = new Dictionary<int, double>();

        /***************************************************/
    }
}
