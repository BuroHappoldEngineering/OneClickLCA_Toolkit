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
    [Description("The data quality labels given to a resource, such as Very good or Fair. Empty labels are not set in the workbook.")]
    public class ResourceScore : BHoMObject
    {
        /***************************************************/
        /**** Properties                                ****/
        /***************************************************/

        [Description("Name of the resource, as written in the line items.")]
        public virtual string Resource { get; set; } = "";

        [Description("Label for how well the data matches the location.")]
        public virtual string Geography { get; set; } = "";

        [Description("Label for how well the data matches the technology.")]
        public virtual string Technology { get; set; } = "";

        [Description("Label for how specific the data is to the product.")]
        public virtual string ProductSpecificity { get; set; } = "";

        [Description("Label for the age of the data.")]
        public virtual string ReferenceYear { get; set; } = "";

        [Description("Label for the level of detail of the data.")]
        public virtual string Granularity { get; set; } = "";

        [Description("Label for how the data was verified.")]
        public virtual string Verification { get; set; } = "";

        [Description("Label for how reliable the quantity is.")]
        public virtual string Quantities { get; set; } = "";

        /***************************************************/
    }
}
