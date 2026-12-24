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
    [Description("The carbon of one part of the results, such as a building element or a life cycle module. The name says which part.")]
    public class CarbonResult : BHoMObject
    {
        /***************************************************/
        /**** Properties                                ****/
        /***************************************************/

        [Description("Global warming potential, in kg CO2e.")]
        public virtual double Carbon { get; set; } = 0;

        [Description("Global warming potential per square metre of gross internal area, in kg CO2e/m2. NaN if the area is not known.")]
        public virtual double CarbonPerArea { get; set; } = double.NaN;

        [Description("Global warming potential with contingency, in kg CO2e. NaN if there is no uncertainty factor.")]
        public virtual double CarbonWithContingency { get; set; } = double.NaN;

        [Description("Global warming potential with contingency per square metre of gross internal area, in kg CO2e/m2. NaN if the area or the uncertainty factor is not known.")]
        public virtual double CarbonWithContingencyPerArea { get; set; } = double.NaN;

        /***************************************************/
    }
}
