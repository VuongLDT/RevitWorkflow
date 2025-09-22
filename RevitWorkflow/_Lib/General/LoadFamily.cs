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

namespace VSolution
{
    public class LoadFamily
    {
        // ==========================
        public void LoadAllFamilyInFolder(Document doc, BuiltInCategory builtInCategory, string PathFolderFamily, string TypeOfFamily)
        {
            DirectoryInfo sourcePathFolder = new DirectoryInfo(Path.Combine(PathFolderFamily));
            FileInfo[] files = sourcePathFolder.GetFiles();
            int countLoad = 0;

            using (TransactionGroup transGroup = new TransactionGroup(doc, "Load Families"))
            {
                transGroup.Start();

                foreach (FileInfo file in files)
                {
                    string fileName = file.Name;
                    if (fileName.EndsWith(".rfa") == false) continue;
                    // Remove phần mở rộng của tên file .rfa
                    fileName = fileName.Remove(fileName.Length - 4, 4);

                    string familyPath = System.IO.Path.Combine(sourcePathFolder.ToString(), file.Name);

                    int count = 0;
                    
                    FilteredElementCollector collector = new FilteredElementCollector(doc);
                    collector = collector.OfCategory(builtInCategory);
                    IList<FamilySymbol> familySymbols = collector.Cast<FamilySymbol>().ToList();

                    foreach (FamilySymbol fs in familySymbols)
                    {
                        if (fs.Name == fileName)
                        {
                            count++;
                        }
                    }
                    if (count == 0)
                    {
                        bool loadFamily = LoadFamilyToProject(doc, familyPath, fileName);
                        if (loadFamily == true)
                        {
                            countLoad++;
                        }
                    }
                }

                // .Assimilate: gom tất cả Transaction thành 1 Group Transaction để có thể Undo 1 lần
                transGroup.Assimilate();

                string str_Notif = "";
                if (countLoad == 0)
                {
                    str_Notif = "No family " + TypeOfFamily + " has been loaded.";
                }
                if (countLoad == 1)
                {
                    str_Notif = countLoad.ToString() + " " + TypeOfFamily + " family has been loaded.";
                }
                if (countLoad > 1)
                {
                    str_Notif = countLoad.ToString() + " " + TypeOfFamily + " families have been loaded.";
                }
                MessageBox.Show(str_Notif, "Notification!", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // ==========================
        public static void LoadAllFamilyInFolder2(Document doc, string PathFolderFamily)
        {
            DirectoryInfo sourcePathFolder = new DirectoryInfo(Path.Combine(PathFolderFamily));
            FileInfo[] files = sourcePathFolder.GetFiles();
            int countLoad = 0;

            using (TransactionGroup transGroup = new TransactionGroup(doc, "Load Families"))
            {
                transGroup.Start();
                int countTotalFile = 0;
                foreach (FileInfo file in files)
                {
                    string fileName = file.Name;
                    if (fileName.EndsWith(".rfa") == false) continue;
                    countTotalFile++;
                    // Remove phần mở rộng của tên file .rfa
                    fileName = fileName.Remove(fileName.Length - 4, 4);

                    string familyPath = System.IO.Path.Combine(sourcePathFolder.ToString(), file.Name);

                    int count = 0;

                    FilteredElementCollector collector = new FilteredElementCollector(doc);
                    IList<Element> family = collector.OfClass(typeof(Family)).ToElements();

                    foreach (Family f in family)
                    {
                        if (f.Name == fileName)
                        {
                            count++;
                        }
                    }
                    if (count == 0)
                    {
                        bool loadFamily = LoadFamilyToProject(doc, familyPath, fileName);
                        if (loadFamily == true)
                        {
                            countLoad++;
                        }
                    }
                }

                // .Assimilate: gom tất cả Transaction thành 1 Group Transaction để có thể Undo 1 lần
                transGroup.Assimilate();

                string str_Notif = "";
                if (countLoad == 0)
                {
                    str_Notif = "No family " + " has been loaded.";
                }
                if (countLoad == 1)
                {
                    str_Notif = countLoad.ToString() + "/" + countTotalFile + " family has been loaded.";
                }
                if (countLoad > 1)
                {
                    str_Notif = countLoad.ToString() + "/" + countTotalFile + " families have been loaded.";
                }
                MessageBox.Show(str_Notif, "Notification!",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // ==========================
        public static bool LoadFamilyToProject(Document doc, string FamilyPath, string FamilyName)
        {
            bool result = true;

            Family family = null;
            if (!File.Exists(FamilyPath))
            {
                MessageBox.Show("- Can not find Family " + FamilyName + "\n=> Please check again!", "Warning!",
                    MessageBoxButton.OK, MessageBoxImage.Warning);

                result = false;
            }
            else
            {
                using (Transaction trans = new Transaction(doc, "Load Family"))
                {
                    trans.Start();

                    doc.LoadFamily(FamilyPath, out family);

                    trans.Commit();
                }
                if (family == null)
                {
                    MessageBox.Show("- Can not load Family " + FamilyName + "\n=> Please check again!", "Warning!",
                        MessageBoxButton.OK, MessageBoxImage.Warning);

                    result = false;
                }
            }

            return result;
        }

        // ==========================
        public static bool LoadFamilyAndOverride(Document doc, string FamilyPath, string FamilyName)
        {
            bool result = true;

            Family family = null;

            if (!File.Exists(FamilyPath))
            {
                MessageBox.Show("- Can not find Family " + FamilyName + "\n=> Please check again!", "Warning!",
                    MessageBoxButton.OK, MessageBoxImage.Warning);

                result = false;
            }

            using (Transaction trans = new Transaction(doc, "Load Family"))
            {
                trans.Start();

                doc.LoadFamily(FamilyPath, new LoadFamilyOption(), out family);

                trans.Commit();
            }
            if (family == null)
            {
                MessageBox.Show("- Can not load Family " + FamilyName + "\n=> Please check again!", "Warning!",
                    MessageBoxButton.OK, MessageBoxImage.Warning);

                result = false;
            }
            return result;
        }




    }

    //====================================================
    class LoadFamilyOption : IFamilyLoadOptions
    {
        bool IFamilyLoadOptions.OnFamilyFound(bool familyInUse, out bool overwriteParameterValues)
        {
            overwriteParameterValues = true;
            return true;
        }

        bool IFamilyLoadOptions.OnSharedFamilyFound(Family sharedFamily, bool familyInUse, out FamilySource source, out bool overwriteParameterValues)
        {
            source = default;
            overwriteParameterValues = true;
            return true;
        }
    }
}
