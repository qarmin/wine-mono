// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace System.IO
{
    public partial class FileLoadException
    {
        internal static string FormatFileLoadExceptionMessage(string fileName, int hResult)
        {
            if (fileName == null)
                return SR.IO_FileLoad;
            string reason;
            switch ((uint)hResult)
            {
                case 0x80070002: reason = "The system cannot find the file specified."; break;
                case 0x80070003: reason = "The system cannot find the path specified."; break;
                case 0x8007000B: reason = "An attempt was made to load a program with an incorrect format."; break;
                case 0x80131047: reason = "The given assembly name or codebase was invalid. (Exception from HRESULT: 0x80131047)"; break;
                case 0x80131621: reason = "Operation is not supported. (Exception from HRESULT: 0x80131621)"; break;
                default: reason = "(Exception from HRESULT: 0x" + ((uint)hResult).ToString("X8") + ")"; break;
            }
            return "Could not load file or assembly '" + fileName + "' or one of its dependencies. " + reason;
        }
    }
}
