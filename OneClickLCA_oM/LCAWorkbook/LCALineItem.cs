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
    [Description("The carbon of one resource, for one building element and one life cycle section, as exported from One Click LCA.")]
    public class LCALineItem : BHoMObject
    {
        /***************************************************/
        /**** Properties                                ****/
        /***************************************************/

        [Description("Life cycle section as written by One Click LCA, for example A4, A5-3 or C3-balancing.")]
        public virtual string Section { get; set; } = "";

        [Description("Name of the resource, usually the name of its environmental product declaration.")]
        public virtual string Resource { get; set; } = "";

        [Description("Type of the resource, for example Aluminium.")]
        public virtual string ResourceType { get; set; } = "";

        [Description("RICS building element that the resource belongs to. Empty if not classified.")]
        public virtual string BuildingElement { get; set; } = "";

        [Description("Quantity of the resource, in the unit given by QuantityUnit.")]
        public virtual double Quantity { get; set; } = 0;

        [Description("Unit of the quantity, for example m3 or kg.")]
        public virtual string QuantityUnit { get; set; } = "";

        [Description("Global warming potential in the decarbonised scenario, in kg CO2e.")]
        public virtual double DecarbonisedCarbon { get; set; } = 0;

        [Description("Global warming potential in the non-decarbonised scenario, in kg CO2e.")]
        public virtual double NonDecarbonisedCarbon { get; set; } = 0;

        /***************************************************/
    }
}
