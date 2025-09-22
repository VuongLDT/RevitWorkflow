#region Namespaces

using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using View = Autodesk.Revit.DB.View;

#endregion

namespace VSolution
{
    public static class ViewSheetUtils
    {
        // <summary>
        /// Tạo SheetSet mới từ danh sách ViewSheet (KHÔNG tạo nếu trùng tên)
        /// </summary>
        /// <param name="doc">Document hiện tại</param>
        /// <param name="viewSheets">Danh sách ViewSheet</param>
        /// <param name="sheetSetName">Tên SheetSet mới</param>
        /// <returns>True nếu thành công, False nếu trùng tên hoặc lỗi</returns>
        public static bool CreateSheetSet(Document doc, List<ViewSheet> viewSheets, string sheetSetName)
        {
            if (viewSheets == null || viewSheets.Count == 0 || string.IsNullOrEmpty(sheetSetName))
                return false;

            try
            {
                // Kiểm tra trùng tên TRƯỚC KHI tạo
                if (IsSheetSetNameExists(doc, sheetSetName))
                {
                    // Trùng tên thì KHÔNG TẠO
                    return false;
                }

                // Tạo ViewSet và thêm ViewSheet vào
                ViewSet myViewSet = new ViewSet();
                foreach (ViewSheet vs in viewSheets)
                {
                    if (vs != null && vs.IsValidObject)
                        myViewSet.Insert(vs);
                }

                if (myViewSet.Size == 0) return false;

                // Lấy PrintManager và set ViewSet
                PrintManager printManager = doc.PrintManager;
                printManager.PrintRange = PrintRange.Select;
                ViewSheetSetting viewSheetSetting = printManager.ViewSheetSetting;
                viewSheetSetting.CurrentViewSheetSet.Views = myViewSet;

                // Lưu SheetSet với tên gốc (không auto-numbering)
                using (Transaction t = new Transaction(doc, "Create SheetSet"))
                {
                    t.Start();
                    viewSheetSetting.SaveAs(sheetSetName);
                    t.Commit();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Hàm test: Lấy ViewSheet có chứa ký tự chỉ định
        /// </summary>
        /// <param name="doc">Document hiện tại</param>
        /// <param name="searchText">Ký tự cần tìm</param>
        /// <param name="searchInSheetNumber">True = tìm trong SheetNumber, False = tìm trong Name</param>
        /// <returns>Danh sách ViewSheet tìm được</returns>
        public static List<ViewSheet> GetViewSheetsContaining(Document doc, string searchText, bool searchInSheetNumber = true)
        {
            #region
            if (string.IsNullOrEmpty(searchText))
                return new List<ViewSheet>();

            try
            {
                // Lấy tất cả ViewSheet trong document
                FilteredElementCollector collector = new FilteredElementCollector(doc)
                    .OfClass(typeof(ViewSheet));

                List<ViewSheet> result = new List<ViewSheet>();

                foreach (ViewSheet sheet in collector.Cast<ViewSheet>())
                {
                    if (sheet != null && sheet.IsValidObject)
                    {
                        // Tìm trong SheetNumber hoặc Name
                        string textToSearch = searchInSheetNumber ? sheet.SheetNumber : sheet.Name;

                        if (!string.IsNullOrEmpty(textToSearch) &&
                            textToSearch.Contains(searchText))
                        {
                            result.Add(sheet);
                        }
                    }
                }

                return result;
            }
            catch
            {
                return new List<ViewSheet>();
            }
            #endregion
        }

        /// <summary>
        /// Kiểm tra xem tên SheetSet đã tồn tại chưa
        /// </summary>
        /// <param name="doc">Document hiện tại</param>
        /// <param name="sheetSetName">Tên cần kiểm tra</param>
        /// <returns>True nếu đã tồn tại, False nếu chưa</returns>
        private static bool IsSheetSetNameExists(Document doc, string sheetSetName)
        {
            #region
            try
            {
                // Lấy tất cả ViewSheetSet hiện có
                FilteredElementCollector collector = new FilteredElementCollector(doc)
                    .OfClass(typeof(ViewSheetSet));

                // Kiểm tra có tên trùng không
                return collector.Cast<ViewSheetSet>()
                    .Any(vss => vss.Name.Equals(sheetSetName, StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return false;
            }
            #endregion
        }


        /// <summary>
        /// Lấy tên SheetSet không trùng (thêm _number nếu cần)
        /// </summary>
        /// <param name="doc">Document hiện tại</param>
        /// <param name="baseName">Tên gốc</param>
        /// <returns>Tên không trùng</returns>
        private static string GetUniqueSheetSetName(Document doc, string baseName)
        {
            #region
            // Lấy tất cả ViewSheetSet hiện có
            FilteredElementCollector collector = new FilteredElementCollector(doc)
                .OfClass(typeof(ViewSheetSet));

            var existingNames = new HashSet<string>(
                collector.Cast<ViewSheetSet>()
                .Select(vss => vss.Name)
                );

            // Nếu tên gốc chưa trùng thì return luôn
            if (!existingNames.Contains(baseName))
                return baseName;

            // Nếu trùng thì thêm _number
            int counter = 1;
            string newName;
            do
            {
                newName = $"{baseName}_{counter}";
                counter++;
            }
            while (existingNames.Contains(newName));

            return newName;
            #endregion
        }

        

    }

    public static class Extensions
    {
        public static HashSet<T> ToHashSet<T>(this IEnumerable<T> source)
        {
            return new HashSet<T>(source);
        }
    }
}
