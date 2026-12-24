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
using System.Text.RegularExpressions;
using BH.oM.Adapters.OneClickLCA;
using BH.oM.Base.Attributes;

namespace BH.Engine.Adapters.OneClickLCA
{
    public static partial class Query
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Checks if a line item is part of a scope. Operational carbon is part of the whole life scopes, sequestered carbon is not part of upfront carbon, and module D is not part of any scope.")]
        [Input("lineItem", "The line item to check.")]
        [Input("scope", "The scope to check the line item against.")]
        [Output("isInScope", "True if the line item is part of the scope.")]
        public static bool IsInScope(this LCALineItem lineItem, LCAScope scope)
        {
            string stage = lineItem.LifeCycleStage();
            if (stage == "" || stage == "D")
                return false;

            if (scope != LCAScope.Upfront)
                return true;

            // Sequestered carbon has its own section, and the product stage section also names it: A1-A3 Product stage (excl. sequestered carbon)
            bool isSequestered = Regex.IsMatch(lineItem.Section, @"^\S+ sequestered", RegexOptions.IgnoreCase);
            return stage.StartsWith("A") && stage != "A0" && !isSequestered;
        }

        /***************************************************/
    }
}
