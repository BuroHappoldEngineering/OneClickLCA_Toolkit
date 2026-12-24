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

namespace BH.oM.Adapters.OneClickLCA
{
    [Description("The carbon results of one scope, in total and split in different ways.")]
    public class LCAScopeResult : BHoMObject
    {
        /***************************************************/
        /**** Properties                                ****/
        /***************************************************/

        [Description("The part of the life cycle, and the scenario, that the results cover.")]
        public virtual LCAScope Scope { get; set; } = LCAScope.Upfront;

        [Description("The total carbon of the scope, without operational carbon (B6-B7).")]
        public virtual CarbonResult Total { get; set; } = new CarbonResult();

        [Description("Operational carbon (B6-B7), which is kept separate from the total. 0 for upfront carbon.")]
        public virtual CarbonResult Operational { get; set; } = new CarbonResult();

        [Description("The total split by basic RICS element.")]
        public virtual List<CarbonResult> BasicElements { get; set; } = new List<CarbonResult>();

        [Description("The total split by detailed RICS element.")]
        public virtual List<CarbonResult> DetailedElements { get; set; } = new List<CarbonResult>();

        [Description("The total split by building performance category.")]
        public virtual List<CarbonResult> BuildingPerformance { get; set; } = new List<CarbonResult>();

        [Description("The carbon of each life cycle module, including the operational modules (B6-B7) that the total leaves out.")]
        public virtual List<CarbonResult> Modules { get; set; } = new List<CarbonResult>();

        [Description("Line items missing from the results, by building element or life cycle section. The splits leave out building elements without a group. The total also leaves out unknown sections. Empty if everything is counted.")]
        public virtual List<CarbonResult> NotCounted { get; set; } = new List<CarbonResult>();

        /***************************************************/
    }
}
