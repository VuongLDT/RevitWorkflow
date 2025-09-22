#region Namespaces
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using Autodesk.Revit.UI;
using System.Threading.Tasks;
using System.Windows;
using Application = Autodesk.Revit.ApplicationServices.Application;
using MessageBox = System.Windows.MessageBox;
#endregion

namespace VSolution
{
    public static class FamilySymbolUtils
    {
        

        //==================================================================================
        /// <summary>
        /// Get Famly Type (FamilySymbol).
        /// </summary>
        internal static FamilySymbol GetFamilySymbol(Document doc, BuiltInCategory builtInCategory, string familyName, string familyTypeName)
        {
            #region
            FamilySymbol familyType = new FilteredElementCollector(doc)
                .OfClass(typeof(FamilySymbol))
                .OfCategory(builtInCategory)
                .Cast<FamilySymbol>().FirstOrDefault(f => f.FamilyName.Equals(familyName) && f.Name.Equals(familyTypeName));
            return familyType;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Get Famly Type (FamilySymbol).
        /// </summary>
        internal static FamilySymbol GetFamilySymbol_OLD(Document doc, BuiltInCategory builtInCategory, string FamilyName, string FamilyType)
        {
            #region
            List<Family> allFamilies = new List<Family>();
            //allFamilies = new FilteredElementCollector(doc)
            //    .OfClass(typeof(Family))
            //    .Cast<Family>()
            //    .Where(f => f.FamilyCategory.Name.Equals(Category))
            //    .ToList();
            allFamilies = new FilteredElementCollector(doc)
                .OfClass(typeof(Family))
                .OfCategory(builtInCategory)
                .Cast<Family>()
                .ToList();

            Family family = null;
            FamilySymbol familySymbol = null;

            foreach (Family f in allFamilies)
            {
                if (f.Name == FamilyName)
                {
                    family = f;
                }
            }
            if (family != null)
            {

                List<FamilySymbol> allFamilySymbol = family.GetAllFamilySymbol();
                foreach (FamilySymbol fs in allFamilySymbol)
                {
                    if (fs.Name == FamilyType)
                    {
                        familySymbol = fs;
                    }
                }
                if (family != null && familySymbol == null)
                {
                    MessageBox.Show("- Không tìm thấy Family Type: " + FamilyType, "Warning!",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
                if (familySymbol != null)
                {
                    if (familySymbol.IsActive == false)
                    {
                        familySymbol.Activate();
                    }
                }
            }
            else
            {
                MessageBox.Show("- Không tìm thấy Family: " + FamilyName, "Warning!",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            return familySymbol;
            #endregion
        }
        //----------------------------------------
        internal static FamilySymbol GetFamilySymbolNotNotify_OLD(Document doc, BuiltInCategory builtInCategory, string FamilyName, string FamilyType)
        {
            #region
            List<Family> allFamilies = new List<Family>();
            //allFamilies = new FilteredElementCollector(doc)
            //    .OfClass(typeof(Family))
            //    .Cast<Family>()
            //    .Where(f => f.FamilyCategory.Name.Equals(Category))
            //    .ToList();
            allFamilies = new FilteredElementCollector(doc)
                .OfClass(typeof(Family))
                .OfCategory(builtInCategory)
                .Cast<Family>()
                .ToList();

            Family family = null;
            FamilySymbol familySymbol = null;

            foreach (Family f in allFamilies)
            {
                if (f.Name == FamilyName)
                {
                    family = f;
                }
            }
            if (family != null)
            {
                List<FamilySymbol> allFamilySymbol = family.GetAllFamilySymbol();
                foreach (FamilySymbol fs in allFamilySymbol)
                {
                    if (fs.Name == FamilyType)
                    {
                        familySymbol = fs;
                    }
                }

                if (familySymbol != null)
                {
                    if (familySymbol.IsActive == false)
                    {
                        Transaction trans = new Transaction(doc, "Active FamilySymbol");
                        trans.Start();
                        familySymbol.Activate();
                        trans.Commit();
                    }
                }
            }

            return familySymbol;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Lấy FamilySymbol có sẵn của Framing nếu khớp với bxh nhập vào.
        /// Nếu không có thì tạo mới.
        /// </summary>
        /// <param name="family"></param>
        /// <param name="b">don vi la feet</param>
        /// <param name="h">don vi la feet</param>
        /// <returns></returns>
        public static FamilySymbol GetFamilySymbolFraming(Family family, double b, double h)
        {
            #region
            List<FamilySymbol> allFamilySymbol = family.GetAllFamilySymbol();


            // Tìm trong list Type của Column đã có Type với kích thước b, h chưa
            // Nếu đã có thì lấy về Type đó.
            foreach (FamilySymbol familySymbol in allFamilySymbol)
            {
                Parameter bParameter = familySymbol.LookupParameter("b");
                Parameter hParameter = familySymbol.LookupParameter("h");
                double bvalue = bParameter.AsDouble();
                double hvalue = hParameter.AsDouble();
                
                // Loại bỏ sai số nếu có trong khi chuyển đổi đơn vị
                // Vì khi chuyển đổi đơn vị Feet <=> mm/m sẽ có thể xuất hiện sai số rất nhỏ.
                if (Math.Abs(bvalue - b) < 0.001 && Math.Abs(hvalue - h) < 0.001)
                {
                    return familySymbol;
                }
            }

            // Nếu Type chưa có sẵn thì tạo Type mới
            // 300 x 600mm
            // Làm tròn đến hàng đơn vị, ví dụ: 2995.5 -> 2996
            double b_Width = Math.Round(VSolutionUnitUtils.FeetToMm(b), 0);
            double h_Height = Math.Round(VSolutionUnitUtils.FeetToMm(h), 0);
            string name = string.Concat(b_Width, " x ", h_Height, "mm");

            FamilySymbol result = null;
            using (Transaction tx = new Transaction(family.Document))
            {
                tx.Start("Create new Framing Type");
                ElementType s1 = allFamilySymbol[0].Duplicate(name);
                s1.LookupParameter("b").Set(b);
                s1.LookupParameter("h").Set(h);

                result = s1 as FamilySymbol;
                tx.Commit();
            }
            return result;
            #endregion
        }

        /// <summary>
        /// Lấy về hoặc tạo ra một FamilySymbol của một Family Cột, với kích thước b,h
        /// </summary>
        /// <param name="family"></param>
        /// <param name="b">don vi la feet</param>
        /// <param name="h">don vi la feet</param>
        /// <param name="bPara"></param>
        /// <param name="hPara"></param>
        /// <returns></returns>
        public static FamilySymbol GetFamilySymbolColumn(Family family, double b, double h, string bPara, string hPara)
        {
            #region
            // FamilySymbol là các FamilyType của Family
            List<FamilySymbol> allFamilySymbol = family.GetAllFamilySymbol();

            Parameter bParameter = allFamilySymbol[0].LookupParameter(bPara);
            Parameter hParameter = allFamilySymbol[0].LookupParameter(hPara);

            if (bParameter == null || hParameter == null)
            {
                MessageBox.Show("Two parameters dimemsion of column family have to name is"
                                + bPara +" & "+ hPara);
                return null;
            }

            // Tìm trong list Type của Column đã có Type với kích thước b, h chưa
            // Nếu đã có thì lấy về Type đó.
            foreach (FamilySymbol symbol in allFamilySymbol)
            {
                bParameter = symbol.LookupParameter(bPara);
                hParameter = symbol.LookupParameter(hPara);

                double bvalue = bParameter.AsDouble();
                double hvalue = hParameter.AsDouble();

                if (Math.Abs(bvalue - b) < 0.001 && Math.Abs(hvalue - h) < 0.001)
                {
                    return symbol;
                }
            }

            // Nếu Type chưa có sẵn thì tạo Type mới
            // 300 x 600mm
            // Làm tròn đến hàng đơn vị, ví dụ: 2995.5 -> 2996
            double b_Width = Math.Round(VSolutionUnitUtils.FeetToMm(b), 0);
            double h_Height = Math.Round(VSolutionUnitUtils.FeetToMm(h), 0);
            string newName = string.Concat(b_Width, " x ", h_Height, "mm");

            FamilySymbol result = null;
            using (Transaction tx = new Transaction(family.Document))
            {
                tx.Start("Create new Column Type");

                ElementType s1 = allFamilySymbol[0].Duplicate(newName);

                s1.LookupParameter(bPara).Set(b);
                s1.LookupParameter(hPara).Set(h);

                result = s1 as FamilySymbol;

                tx.Commit();
            }

            return result;
            #endregion
        }
        public static List<FamilySymbol> GetAllFamilySymbol(this Family family)
        {
            #region
            List<FamilySymbol> familySymbols = new List<FamilySymbol>();

            foreach (ElementId familySymbolId in family.GetFamilySymbolIds())
            {
                FamilySymbol familySymbol = family.Document.GetElement(familySymbolId) as FamilySymbol;
                familySymbols.Add(familySymbol);
            }

            return familySymbols;
            #endregion
        }

        public static FamilySymbol GetFamilySymbolGenericModels(Family family)
        {
            #region
            List<FamilySymbol> allFamilySymbol = family.GetAllFamilySymbol();

            FamilySymbol fs = allFamilySymbol[0];

            return fs;
            #endregion
        }

        /// <summary>
        /// Active all FamilySymbol in project
        /// </summary>
        /// <param name="doc"></param>
        public static void ActiveAllFamilySymbol(Document doc)
        {
            #region
            List< FamilySymbol> allFamilySymbols = new FilteredElementCollector(doc)
                .OfClass(typeof(FamilySymbol))
                .Cast<FamilySymbol>().ToList();

            bool autoTransaction = false;
            Transaction trans = new Transaction(doc, "Active All FamilySymbol");
            if (!doc.IsModifiable)
            {
                trans.Start();
                autoTransaction = true;
            }

            foreach (FamilySymbol symbol in allFamilySymbols)
            {
                if (symbol.IsActive == false) symbol.Activate();
            }

            if (autoTransaction) trans.Commit();
            #endregion
        }



    }
}