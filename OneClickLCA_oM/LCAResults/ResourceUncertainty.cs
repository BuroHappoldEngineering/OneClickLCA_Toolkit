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
    [Description("The scores of one of the resources that the uncertainty factor is based on. The name is the name of the resource.")]
    public class ResourceUncertainty : BHoMObject
    {
        /***************************************************/
        /**** Properties                                ****/
        /***************************************************/

        [Description("Whole life carbon (A-C) of the resource, non-decarbonised and without operational carbon, in kg CO2e.")]
        public virtual double Carbon { get; set; } = 0;

        [Description("Share of the resource in the carbon of all the scored resources, where 0.1 is 10%.")]
        public virtual double Share { get; set; } = 0;

        [Description("Total points for the quality of the carbon data. More points mean better data.")]
        public virtual double CarbonDataScore { get; set; } = 0;

        [Description("Points for the quality of the quantity. More points mean a less reliable quantity.")]
        public virtual double QuantitiesScore { get; set; } = 0;

        /***************************************************/
    }
}
