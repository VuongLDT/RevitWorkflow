#region using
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
using System.Reflection;
#endregion

namespace VSolution
{
    public class MaterialUtils
    {
        public static void RenameMaterial(Document doc)
        {
            FilteredElementCollector materials = new FilteredElementCollector(doc).OfClass(typeof(Material));
            List<Material> materialList = new List<Material>();
            foreach (Material material in materials)
            {
                //if (material.Name.Contains(".") || material.Name.Contains("_") || material.Name.Contains("/") || material.Name.Contains("\\") || material.Name.Contains(","))
                //{
                //    materialList.Add(material);
                //}
                materialList.Add(material);
            }


            Transaction trans = new Transaction(doc);
            trans.Start("Testing");


            foreach (Material mat in materialList)
            {
                ElementId eid = mat.Id as ElementId;
                Element type = doc.GetElement(eid);

                if (null != type)
                {
                    if (mat.Name.Contains("TTN"))
                    {
                        mat.Name = mat.Name.Replace("TTN", "SS");
                    }
                    if (mat.Name.Contains("NPD"))
                    {
                        mat.Name = mat.Name.Replace("NPD", "SS");
                    }
                    if (mat.AppearanceAssetId.IntegerValue > 0)
                    {
                        AppearanceAssetElement appearanceAssetElement = (AppearanceAssetElement)doc.GetElement(mat.AppearanceAssetId);
                        if (appearanceAssetElement.Name.Contains("TTN"))
                        {
                            appearanceAssetElement.Name = appearanceAssetElement.Name.Replace("TTN", "SS");
                        }
                        if (appearanceAssetElement.Name.Contains("NPD"))
                        {
                            appearanceAssetElement.Name = appearanceAssetElement.Name.Replace("TTN", "SS");
                        }
                    }
                    if (mat.StructuralAssetId.IntegerValue > 0)
                    {
                        PropertySetElement structuralAsset = (PropertySetElement)doc.GetElement(mat.StructuralAssetId);
                        if (structuralAsset.Name.Contains("TTN"))
                        {
                            structuralAsset.Name = structuralAsset.Name.Replace("TTN", "SS");
                        }
                        if (structuralAsset.Name.Contains("NPD"))
                        {
                            structuralAsset.Name = structuralAsset.Name.Replace("TTN", "SS");
                        }
                    }
                }
            }


        }




    }
}
