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

using System.ComponentModel;
using BH.oM.Base;

namespace BH.oM.Adapters.OneClickLCA
{
    [Description("The carbon results of a building, calculated from the data of an LCA results workbook.")]
    public class LCAResults : BHoMObject
    {
        /***************************************************/
        /**** Properties                                ****/
        /***************************************************/

        [Description("Upfront carbon (A1-A5), non-decarbonised.")]
        public virtual LCAScopeResult Upfront { get; set; } = new LCAScopeResult { Scope = LCAScope.Upfront };

        [Description("Whole life carbon (A-C), non-decarbonised.")]
        public virtual LCAScopeResult WholeLife { get; set; } = new LCAScopeResult { Scope = LCAScope.WholeLife };

        [Description("Whole life carbon (A-C), decarbonised.")]
        public virtual LCAScopeResult WholeLifeDecarbonised { get; set; } = new LCAScopeResult { Scope = LCAScope.WholeLifeDecarbonised };

        [Description("The uncertainty factor used for the results with contingency.")]
        public virtual LCAUncertainty Uncertainty { get; set; } = new LCAUncertainty();

        /***************************************************/
    }
}
