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
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BH.oM.Adapters.OneClickLCA;
using ExcelDataReader;

namespace BH.Adapter.OneClickLCA
{
    public partial class OneClickLCAAdapter : BHoMAdapter
    {
        /***************************************************/
        /**** Private Methods - LCA Results Workbook    ****/
        /***************************************************/

        private IEnumerable<object> Pull(LCAWorkbookRequest request)
        {
            string path = request.FilePath;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                BH.Engine.Base.Compute.RecordError($"The LCA results workbook was not found: '{path}'.");
                return new List<object>();
            }

            string extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension != ".xlsx" && extension != ".xlsm")
            {
                BH.Engine.Base.Compute.RecordError($"'{Path.GetFileName(path)}' is not an .xlsx or .xlsm workbook.");
                return new List<object>();
            }

            Dictionary<string, List<object[]>> sheets;
            try
            {
                sheets = ReadSheets(path, Convert.LCAWorkbookSheets);
            }
            catch (Exception e)
            {
                BH.Engine.Base.Compute.RecordError($"Failed to read '{Path.GetFileName(path)}'. Error: {e.Message}");
                return new List<object>();
            }

            LCAWorkbook workbook = sheets.FromLCAWorkbook();
            return workbook == null ? new List<object>() : new List<object> { workbook };
        }

        /***************************************************/

        private static Dictionary<string, List<object[]>> ReadSheets(string path, IEnumerable<string> names)
        {
            RegisterExcelEncoding();

            Dictionary<string, List<object[]>> sheets = new Dictionary<string, List<object[]>>();
            HashSet<string> missing = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);

            // The file is shared for writing, so it can be open in Excel at the same time
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (IExcelDataReader reader = ExcelReaderFactory.CreateReader(stream))
            {
                do
                {
                    string name = names.FirstOrDefault(x => string.Equals(x, reader.Name?.Trim(), StringComparison.OrdinalIgnoreCase));
                    if (name == null || !missing.Remove(name))
                        continue;

                    List<object[]> rows = new List<object[]>();
                    while (reader.Read())
                    {
                        object[] row = new object[reader.FieldCount];
                        for (int i = 0; i < row.Length; i++)
                        {
                            // Keep Excel errors such as #N/A, otherwise they look like empty cells
                            CellError? error = reader.GetCellError(i);
                            row[i] = error == null ? reader.GetValue(i) : $"#{error}";
                        }
                        rows.Add(row);
                    }
                    sheets[name] = rows;
                }
                while (missing.Count > 0 && reader.NextResult());
            }

            return sheets;
        }

        /***************************************************/

        private static void RegisterExcelEncoding()
        {
            // ExcelDataReader needs code page 1252, which .NET only offers once its provider is registered. .NET Framework always has it.
            Type type = Type.GetType("System.Text.CodePagesEncodingProvider, System.Text.Encoding.CodePages");
            EncodingProvider provider = type?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as EncodingProvider;
            if (provider != null)
                Encoding.RegisterProvider(provider);
        }

        /***************************************************/
    }
}
