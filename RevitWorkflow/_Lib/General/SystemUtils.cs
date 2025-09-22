#region Namespaces
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
#endregion

namespace VSolution
{
    public static class SystemUtils
    {
        public static void RecordAtlasInstallingTool(string pathFolderRecord, string recordContent)
        {

        }
        public static void RecordAtlasUsingTool(string pathFolderRecord, string recordContent)
        {
            if (IsAddinManager()) return;
            try
            {
                //Create Directory
                string nameFolder = System.DateTime.Now.Year.ToString();

                if (System.DateTime.Now.Month < 10)
                    nameFolder = nameFolder + "0" + System.DateTime.Now.Month.ToString();
                else nameFolder = nameFolder + System.DateTime.Now.Month.ToString();

                if (System.DateTime.Now.Day < 10)
                    nameFolder = nameFolder + "0" + System.DateTime.Now.Day.ToString();
                else nameFolder = nameFolder + System.DateTime.Now.Day.ToString();

                string targetPath = Path.Combine(pathFolderRecord, nameFolder);

                if (!System.IO.Directory.Exists(targetPath))
                    System.IO.Directory.CreateDirectory(targetPath);

                //Write report
                string userName = System.Security.Principal.WindowsIdentity.GetCurrent().Name;
                userName = userName.Replace(@"ATLAS\", "") + ".txt";
                //userName = System.Environment.MachineName + ".txt";     // TESTING
                //string linkFileTXT = targetPath + @"\" + userName;
                string linkFileTXT = targetPath + @"\" + userName;

                try
                {
                    //get info
                    string projectPath = string.Empty;
                    string time = string.Empty;
                    string PCname = string.Empty;

                    try
                    {
                        time = System.DateTime.Now.Hour.ToString()
                                      + ":" + System.DateTime.Now.Minute.ToString()
                                      + ":" + System.DateTime.Now.Second.ToString();
                    }
                    catch { }

                    try
                    {
                        PCname = System.Environment.MachineName;
                    }
                    catch { }

                    if (!System.IO.File.Exists(linkFileTXT))
                    {
                        System.IO.StreamWriter file = new System.IO.StreamWriter(linkFileTXT);
                        file.WriteLine(recordContent);
                        file.Close();
                    }
                    else
                    {
                        System.IO.StreamWriter file = System.IO.File.AppendText(linkFileTXT);
                        file.WriteLine(recordContent);
                        file.Close();
                    }
                }
                catch { }
            }
            catch { }
        }

        static public string GetUserName()
        {
            string userName = System.Security.Principal.WindowsIdentity.GetCurrent().Name;
            userName = userName.Replace(@"ATLAS\", "");
            return userName.ToLower();
        }
        static public string GetPCName()
        {
            return System.Environment.MachineName;
        }

        public static void LoadDllAssembly()
        {
            if (!IsAddinManager())
            {
                // Khi chạy bằng Add-in Manager thì comment 2 dòng bên dưới để tránh lỗi
                // When running with Add-in Manager, comment the 2 lines below to avoid errors
                string dllFolder = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location));
                AssemblyLoader.LoadAllRibbonAssemblies(dllFolder);
            }
        }

        public static bool IsAddinManager()
        {
            UriBuilder uri = new UriBuilder(Assembly.GetCallingAssembly().CodeBase);
            string path = Uri.UnescapeDataString(uri.Path);
            return path.Contains("AddInManager") || path.Contains("Executing") || path.Contains("dotnet");
        }

        public static string separationLine = "\n\n-----------------------------------------------------";
        //C:\Users\VUONG\AppData\Local\Temp\RevitAddins\VSolutionRC.2022-Executing-20241101_230020_2962\VSolutionRC.2022.dll
    }
}
