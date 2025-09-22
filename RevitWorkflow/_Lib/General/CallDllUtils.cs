using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using System.Reflection;
using Autodesk.Revit.UI;

namespace VSolution
{
    public class CallDllUtils
    {
        public static object CallDllMethod(string DllPath, string Namespace, string Class, string Method, object[] objOfMethod)
        {
            Assembly dll_File = Assembly.LoadFile(DllPath);
            Type dll_Class = dll_File.GetType(Namespace + "." + Class);
            MethodInfo dll_Method = dll_Class.GetMethod(Method);
            object instance_Class = Activator.CreateInstance(dll_Class);
            //objOfMethod = new object[] { inputValue1, inputValue2, ... };
            var result = dll_Method.Invoke(instance_Class, objOfMethod);
            return result;
        }
    }
}
