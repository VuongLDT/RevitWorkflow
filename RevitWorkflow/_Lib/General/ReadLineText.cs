using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;

namespace VSolution
{
    public class ReadLineText
    {
        public string ReadLine_txt(int lineNumber, string pathRead)
        {
            StreamReader streamReader = new StreamReader(pathRead);
            string line = null;
            for (int k = 0; k <= lineNumber; k++)
            {
                line = streamReader.ReadLine();
            }
            streamReader.Close();
            return line;
        }
    }
}
