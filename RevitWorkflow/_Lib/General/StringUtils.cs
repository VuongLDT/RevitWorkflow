#region Namespaces

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Autodesk.Revit.DB;
using View = Autodesk.Revit.DB.View;

#endregion

namespace VSolution
{
    public static class StringUtils
    {
        /// <summary>
        /// Tách chuỗi String được ngăn cách bởi các kí tự trong Separator : new Char[] { '_', ' ' }
        /// </summary>
        public static List<string> SplitString(string strSplit, char[] Separator)
        {
            List<string> lst_Name = new List<string>();
            // Tách chuỗi String được ngăn cách bởi các kí tự trong Separator
            string[] ViewSchedule_Name = strSplit.Split(Separator, StringSplitOptions.RemoveEmptyEntries);
            // Tạo List các thành phần của chuỗi string
            foreach (string s in ViewSchedule_Name)
            {
                lst_Name.Add(s);
            }
            return lst_Name;
        }

        /// <summary>
        /// Chuyển từ số index sang ký tự chữ cái
        /// </summary>
        public static string NumberToLetter(int index)
        {
            const int ColumnBase = 26;
            const int DigitMax = 7; // ceil(log26(Int32.Max))
            //const string Digits = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            const string Digits = "abcdefghijklmnopqrstuvwxyz";

            if (index <= 0)
                throw new IndexOutOfRangeException("index must be a positive number");

            if (index <= ColumnBase)
                return Digits[index - 1].ToString();

            var sb = new StringBuilder().Append(' ', DigitMax);
            var current = index;
            var offset = DigitMax;
            while (current > 0)
            {
                sb[--offset] = Digits[--current % ColumnBase];
                current /= ColumnBase;
            }
            return sb.ToString(offset, DigitMax - offset);
        }

    }
}
