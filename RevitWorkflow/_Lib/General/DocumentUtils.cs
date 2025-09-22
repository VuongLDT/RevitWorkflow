#region
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using Autodesk.Revit.DB;
using View = Autodesk.Revit.DB.View;
using MessageBox = System.Windows.MessageBox;
#endregion

namespace VSolution
{
    public static class DocumentUtils
    {
        internal static List<ParameterFilterElement> GetAllRuleFilters(this Document doc)
        {
            List<ParameterFilterElement> allRuleFilters = new FilteredElementCollector(doc)
                .OfClass(typeof(ParameterFilterElement))
                .Cast<ParameterFilterElement>()
                .ToList();

            return allRuleFilters;
        }

        internal static List<SelectionFilterElement> GetAllSelectionFilters(this Document doc)
        {
            List<SelectionFilterElement> allSelectionFilters = new FilteredElementCollector(doc)
                .OfClass(typeof(SelectionFilterElement))
                .Cast<SelectionFilterElement>().ToList();

            return allSelectionFilters;
        }

        public static void CheckMissingElement(Document doc)
        {
            try
            {
                string path_RecordingFile = null;
                string recordingFileName = null;

                //string userPath = Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
                //string path_Journals_Folder = Path.Combine(userPath, @"AppData\Local\Autodesk\Revit", doc.Application.VersionName, "Journals");
                //var directory = new DirectoryInfo(path_Journals_Folder);
                //FileInfo myFile = (from f in directory.GetFiles() orderby f.LastWriteTime descending select f).First();

                //List<FileInfo> fileInfos = new List<FileInfo>();
                //foreach (FileInfo f in directory.GetFiles())
                //{
                //    if (f.Name.Contains("journal") && !f.Name.Contains("worker"))
                //    {
                //        fileInfos.Add(f);
                //    }
                //}
                //if (fileInfos.Count > 0)
                //{
                //    FileInfo fileLatest = fileInfos[0];
                //    DateTime dateTime = fileInfos[0].LastWriteTime;
                //    foreach (FileInfo f in fileInfos)
                //    {
                //        if (dateTime < f.LastWriteTime)
                //        {
                //            dateTime = f.LastWriteTime;
                //            fileLatest = f;
                //            recordingFileName = f.Name;
                //        }
                //    }
                //    path_RecordingFile = Path.Combine(path_Journals_Folder, fileLatest.Name);
                //}

                path_RecordingFile = doc.Application.RecordingJournalFilename;
                string strSplit = path_RecordingFile;
                List<string> lst_Name = new List<string>();
                // Tách chuỗi String được ngăn cách bởi dấu "\"
                string[] ViewSchedule_Name = strSplit.Split(new Char[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
                // Tạo List các thành phần của chuỗi string
                foreach (string s in ViewSchedule_Name)
                {
                    lst_Name.Add(s);
                }
                recordingFileName = lst_Name[lst_Name.Count - 1];

                if (!string.IsNullOrEmpty(path_RecordingFile) && !string.IsNullOrEmpty(recordingFileName))
                {
                    // Copy file to Temp folder to openread
                    string path_RecordingFile_Temp = Path.Combine(Path.GetTempPath(), recordingFileName);
                    File.Copy(path_RecordingFile, path_RecordingFile_Temp, true);

                    StreamReader streamReader = new StreamReader(path_RecordingFile_Temp);
                    bool check_missing = false;
                    string line = "";
                    int count = 0;
                    while ((line = streamReader.ReadLine()) != null)
                    {
                        string str_notif = "";
                        count++;
                        if (line.Contains("FileCheckDiagnostic") && line.Contains("missing elem "))
                        {
                            str_notif = "File bạn đang làm CÓ KHẢ NĂNG CAO đã bị Missing Elements !!!" + "\n" + "=> Vui lòng TẮT REVIT và mở lại để kiểm tra.";
                            MessageBox.Show(str_notif, "ERROR", MessageBoxButton.OK, MessageBoxImage.Error);
                            check_missing = true;
                            break;
                        }

                        if (line.Contains("Detect if missing elements"))
                        {
                            str_notif = "File bạn đang làm CÓ THỂ đã bị Missing Elements !!!" + "\n" + "=> Vui lòng TẮT REVIT và mở lại để kiểm tra.";
                            MessageBox.Show(str_notif, "ERROR", MessageBoxButton.OK, MessageBoxImage.Error);
                            check_missing = true;
                            break;
                        }
                    }
                    //if (!check_missing)
                    //{
                    //    MessageBox.Show("No Missing", "Notification", MessageBoxButton.OK, MessageBoxImage.Information);
                    //}
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }
    }
}
