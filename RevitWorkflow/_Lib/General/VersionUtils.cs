#region using
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Collections;
using System.Reflection;
using System.Drawing;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Documents;
using System.Diagnostics;

using MessageBox = System.Windows.MessageBox;
using Button = System.Windows.Controls.Button;
using Orientation = System.Windows.Controls.Orientation;
#endregion

namespace VSolution
{
    public class VersionUtilsATL
    {
        public static string _PathFileLatestVersion_VSolutionRC = @"\\vnhcmpublic\Atlas\ZZ_V\Sample\RBG\latest.txt";
        public static string _PathFileLatestVersion_STRGeneral = @"\\vnhcmpublic\Atlas\ZZ_V\Sample\STRGeneral\latest.txt";
        public static string _Folder_InstallTool_RebarGeneral = @"\\SRVPRD4\Structure\ATLAS TOOLS - STR\ATLAS Tools - Rebar General";
        public static string _Folder_InstallTool_STRGeneral = @"\\SRVPRD4\Structure\ATLAS TOOLS - STR\ATLAS Tools - STR General";

        public static void CheckVersionInAtlas_VSolutionRC()
        {
            // Check version in Atlas
            string _pathFileLatestVersion = _PathFileLatestVersion_VSolutionRC;
            if (GetCurrentAddinVersion_ATL() < GetLatestAddinVersion_ATL(_pathFileLatestVersion))
            {
                ShowUpdateMessageBox_RebarGeneral(_Folder_InstallTool_RebarGeneral);
            }
        }

        public static void CheckVersionInAtlas_STRGeneral()
        {
            // Check version in Atlas
            string _pathFileLatestVersion = _PathFileLatestVersion_STRGeneral;
            if (GetCurrentAddinVersion_ATL() < GetLatestAddinVersion_ATL(_pathFileLatestVersion))
            {
                ShowUpdateMessageBox_STRGeneral(_Folder_InstallTool_STRGeneral);
            }
        }

        private static void ShowUpdateMessageBox_RebarGeneral(string updateFolderPath)
        {
            #region
            Window window = new Window
            {
                Title = "Rebar General",
                Width = 400,
                Height = 170,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize, // Tắt nút phóng to thu nhỏ
                ShowInTaskbar = false,
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(10) };

            // Thêm biểu tượng cảnh báo
            System.Windows.Controls.Image warningIcon = new System.Windows.Controls.Image
            {
                Source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                    SystemIcons.Warning.Handle,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions()),
                Width = 32,
                Height = 32,
                Margin = new Thickness(10, 8, 10, 0)
            };
            StackPanel messagePanel = new StackPanel { Orientation = Orientation.Horizontal };
            messagePanel.Children.Add(warningIcon);

            TextBlock messageText = new TextBlock
            {
                Text = "You're using an old version of ATL REBAR - GEN \n>>> Please update!",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(8, 8, 0, 0)
            };

            messagePanel.Children.Add(messageText);
            panel.Children.Add(messagePanel);

            Hyperlink hyperlink = new Hyperlink { NavigateUri = new Uri(updateFolderPath) };
            hyperlink.Inlines.Add("Click here to open the update file");
            hyperlink.RequestNavigate += (sender, e) =>
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = updateFolderPath,
                    UseShellExecute = true
                });
            };

            TextBlock linkTextBlock = new TextBlock();
            linkTextBlock.Margin = new Thickness(10, 15, 0, 0);
            linkTextBlock.Inlines.Add(hyperlink);

            panel.Children.Add(linkTextBlock);

            Button okButton = new Button
            {
                Content = "OK",
                Width = 80,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                Margin = new Thickness(0, 15, 0, 0)
            };
            okButton.Click += (sender, e) => window.Close();

            panel.Children.Add(okButton);
            window.Content = panel;

            window.ShowDialog();
            #endregion
        }

        private static void ShowUpdateMessageBox_STRGeneral(string updateFolderPath)
        {
            #region
            Window window = new Window
            {
                Title = "STR General",
                Width = 400,
                Height = 170,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize, // Tắt nút phóng to thu nhỏ
                ShowInTaskbar = false,
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(10) };

            // Thêm biểu tượng cảnh báo
            System.Windows.Controls.Image warningIcon = new System.Windows.Controls.Image
            {
                Source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                    SystemIcons.Warning.Handle,
                    Int32Rect.Empty,
                    BitmapSizeOptions.FromEmptyOptions()),
                Width = 32,
                Height = 32,
                Margin = new Thickness(10, 8, 10, 0)
            };
            StackPanel messagePanel = new StackPanel { Orientation = Orientation.Horizontal };
            messagePanel.Children.Add(warningIcon);

            TextBlock messageText = new TextBlock
            {
                Text = "You're using an old version of ATL STR - GENERAL \n>>> Please update!",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(8, 8, 0, 0)
            };

            messagePanel.Children.Add(messageText);
            panel.Children.Add(messagePanel);

            Hyperlink hyperlink = new Hyperlink { NavigateUri = new Uri(updateFolderPath) };
            hyperlink.Inlines.Add("Click here to open the update file");
            hyperlink.RequestNavigate += (sender, e) =>
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = updateFolderPath,
                    UseShellExecute = true
                });
            };

            TextBlock linkTextBlock = new TextBlock();
            linkTextBlock.Margin = new Thickness(10, 15, 0, 0);
            linkTextBlock.Inlines.Add(hyperlink);

            panel.Children.Add(linkTextBlock);

            Button okButton = new Button
            {
                Content = "OK",
                Width = 80,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                Margin = new Thickness(0, 15, 0, 0)
            };
            okButton.Click += (sender, e) => window.Close();

            panel.Children.Add(okButton);
            window.Content = panel;

            window.ShowDialog();
            #endregion
        }

        private static int GetCurrentAddinVersion_ATL()
        {
            #region
            int currentVersion = 1000;

            if (IsAtlasServer())
            {
                try
                {
                    UriBuilder uri = new UriBuilder(Assembly.GetCallingAssembly().CodeBase);
                    string path = Uri.UnescapeDataString(uri.Path);

                    List<string> lst_paths = StringUtils.SplitString(path, new Char[] { '/' });
                    string folderName = lst_paths[lst_paths.Count - 2];
                    if (folderName.StartsWith("V"))
                    {
                        folderName = folderName.Remove(0, 1);

                        currentVersion = Int32.Parse(folderName);
                    }
                }
                catch (Exception ex)
                {
                }
            }
            return currentVersion;
            #endregion
        }

        private static int GetLatestAddinVersion_ATL(string pathFileLatestVersion)
        {
            #region
            int lastestVersion = 0;

            if (IsAtlasServer())
            {
                try
                {
                    string str_Version = File.ReadAllText(pathFileLatestVersion);
                    str_Version = str_Version.Remove(0, 1);

                    lastestVersion = Int32.Parse(str_Version);
                }
                catch (Exception ex)
                {

                }
            }
            return lastestVersion;
            #endregion
        }

        private static bool IsAtlasServer()
        {
            string path_AtlasServer = @"\\vnhcmpublic\Atlas";
            string path_AtlasServer2 = @"\\vnhcmpublic\Atlas\ZZ_V";

            if (Directory.Exists(path_AtlasServer) && Directory.Exists(path_AtlasServer2))
            {
                return true;
            }
            return false;
        }

        




    }
}
