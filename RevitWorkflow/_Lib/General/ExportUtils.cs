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
using System.Collections;
using OfficeOpenXml; //EPPlus

namespace VSolution
{
    public class ExportUtils
    {

        public static void GetExportDWGLayerTalbe(Document doc)
        {
            DWGExportOptions dwgOptions = DWGExportOptions.GetPredefinedOptions(doc, "ExportSettingName");
            ExportLayerTable layerTable = dwgOptions.GetExportLayerTable();
            IList<ExportLayerKey> listLayerKey = layerTable.GetKeys();

            foreach (ExportLayerKey layerKey in listLayerKey)
            {
                ExportLayerInfo exportLayerInfo = layerTable.GetExportLayerInfo(layerKey);
                string categoryName = layerKey.CategoryName;
                string subCategoryName = layerKey.SubCategoryName;
                string layerName = exportLayerInfo.LayerName;
                string colorName = exportLayerInfo.ColorName;
                int colorNumber = exportLayerInfo.ColorNumber;
                string cutLayerName = exportLayerInfo.CutLayerName;
                int cutColorNumber = exportLayerInfo.CutColorNumber;
            }
        }



    }
}
