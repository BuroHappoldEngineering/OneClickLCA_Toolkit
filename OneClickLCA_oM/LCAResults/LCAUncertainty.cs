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
    [Description("The uncertainty factor of the carbon results, and the parts that it is made of. A factor of 0.1 is 10%.")]
    public class LCAUncertainty : BHoMObject
    {
        /***************************************************/
        /**** Properties                                ****/
        /***************************************************/

        [Description("The uncertainty factor: the sum of the contingency, the carbon data factor and the quantities factor. NaN if there is no contingency for the RIBA stage.")]
        public virtual double Factor { get; set; } = double.NaN;

        [Description("The contingency for the RIBA stage of the project.")]
        public virtual double Contingency { get; set; } = double.NaN;

        [Description("The part that comes from the quality of the carbon data. 0 at RIBA stage 2.")]
        public virtual double CarbonDataFactor { get; set; } = 0;

        [Description("The part that comes from the quality of the quantities. 0 at RIBA stage 2.")]
        public virtual double QuantitiesFactor { get; set; } = 0;

        [Description("The 10 resources with the most whole life carbon, which the scores are based on.")]
        public virtual List<ResourceUncertainty> Resources { get; set; } = new List<ResourceUncertainty>();

        /***************************************************/
    }
}
