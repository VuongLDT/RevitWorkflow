#region Namespaces

using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using OfficeOpenXml.FormulaParsing.Excel.Functions.Math;
#endregion

namespace VSolution
{
    public static class CadUtils
    {
        /// <summary>
        /// Lấy về tất cả Solid có Faces.Count > 0 của file CAD.
        /// </summary>
        /// <param name="cadInstance"></param>
        /// <returns></returns>
        public static List<Solid> GetSolids(ImportInstance cadInstance)
        {
            #region
            List<Solid> allSolids = new List<Solid>();

            // Defaults to medium detail, no references and no view.
            Options option = new Options();
            GeometryElement geoElement = cadInstance.get_Geometry(option);

            foreach (GeometryObject geoObject in geoElement)
            {
                if (geoObject is GeometryInstance)
                {
                    GeometryInstance geoInstance = geoObject as GeometryInstance;
                    GeometryElement geoElement2 = geoInstance.GetInstanceGeometry();
                    foreach (GeometryObject geoObject2 in geoElement2)
                    {
                        if (geoObject2 is Solid)
                        {
                            Solid solid = geoObject2 as Solid;
                            if (solid.SurfaceArea > 0) allSolids.Add(solid);
                        }
                    }
                }
            }

            return allSolids;
            #endregion
        }

        public static List<PlanarFace> GetHatchHaveName(ImportInstance cadInstance, string layerName)
        {
            #region
            List<PlanarFace> allHatch = new List<PlanarFace>();
            List<Solid> solids = GetSolids(cadInstance);

            if (solids.Count == 0) return allHatch;

            foreach (Solid solid in solids)
            {
                foreach (Face face in solid.Faces)
                {
                    GraphicsStyle graphicsStyle = cadInstance.Document.GetElement(face.GraphicsStyleId) as GraphicsStyle;

                    if (graphicsStyle == null) continue;
                    Category styleCategory = graphicsStyle.GraphicsStyleCategory;

                    if (styleCategory.Name.Equals(layerName))
                    {
                        allHatch.Add(face as PlanarFace);
                    }
                }
            }

            return allHatch;
            #endregion
        }

        internal static List<string> GetAllLayer(ImportInstance cadInstance)
        {
            #region
            List<string> allLayer = new List<string>();

            Options option = new Options();
            //option.View = cadInstance.Document.ActiveView;

            GeometryElement geometryElement = cadInstance.get_Geometry(option);

            foreach (GeometryObject geoObject in geometryElement)
            {
                if (geoObject is GeometryInstance)
                {
                    GeometryInstance geoInstance = geoObject as GeometryInstance;
                    GeometryElement geometryElement2 = geoInstance.GetInstanceGeometry();

                    foreach (GeometryObject geo in geometryElement2)
                    {
                        if (geo is Solid)
                        {
                            Solid solid = geo as Solid;

                            //Bỏ điều kiện if này bởi vì solid của cad luôn bằng 0
                            //if (solid.Volume == 0) continue;

                            foreach (Face face in solid.Faces)
                            {
                                ElementId graphicsStyleId = face.GraphicsStyleId;

                                GraphicsStyle graphicsStyle = cadInstance.Document.GetElement(graphicsStyleId) as GraphicsStyle;

                                if (graphicsStyle == null) continue;

                                Category styleCategory = graphicsStyle.GraphicsStyleCategory;

                                allLayer.Add(styleCategory.Name);
                            }
                        }
                        else // line, polyline,...
                        {
                            ElementId graphicsStyleId =  geo.GraphicsStyleId;

                            GraphicsStyle graphicsStyle = cadInstance.Document.GetElement(graphicsStyleId) as GraphicsStyle;

                            if (graphicsStyle == null) continue;

                            Category styleCategory = graphicsStyle.GraphicsStyleCategory;

                            allLayer.Add(styleCategory.Name);
                        }
                    }
                }
            }

            List<string> result = allLayer.Distinct().ToList();

            result.Sort();
            return result;
            #endregion
        }

        /// <summary>
        /// Lấy đối tượng Line, PolyLine trong AutoCAD theo LayerName.
        /// </summary>
        /// <param name="dCadFileInstance"></param>
        /// <param name="layerName"></param>
        /// <returns></returns>
        public static List<GeometryObject> GetLinePolyLineFromCADByLayerName(ImportInstance dCadFileInstance, string layerName)
        {
            #region
            List<GeometryObject> lines = new List<GeometryObject>();

            // * Lấy đối tượng trong CAD
            ImportInstance cadInstance = dCadFileInstance as ImportInstance;
            Options option = new Options();
            option.ComputeReferences = true;
            option.IncludeNonVisibleObjects = true;
            
            GeometryElement geometryElement = cadInstance.get_Geometry(option);
            foreach (GeometryObject geoObject in geometryElement)
            {
                if (geoObject is GeometryInstance)
                {
                    GeometryInstance geoInstance = geoObject as GeometryInstance;
                    GeometryElement geometryElement2 = geoInstance.GetInstanceGeometry();

                    foreach (GeometryObject geo in geometryElement2)
                    {
                        if (geo is Solid)
                        {
                            Solid solid = geo as Solid;
                            foreach (Face face in solid.Faces)
                            {
                                ElementId graphicsStyleId = face.GraphicsStyleId;
                                GraphicsStyle graphicsStyle = cadInstance.Document.GetElement(graphicsStyleId) as GraphicsStyle;
                                if (graphicsStyle == null) continue;
                                Category styleCategory = graphicsStyle.GraphicsStyleCategory;

                                if (styleCategory.Name == layerName)
                                {
                                    EdgeArrayArray edgeArrayArray = face.EdgeLoops;
                                    foreach (EdgeArray edgeArray in edgeArrayArray)
                                    {
                                        foreach (Edge edge in edgeArray)
                                        {
                                            Curve curve = edge.AsCurve();
                                            if (curve is Line)
                                            {
                                                Line elem = (Line)curve;
                                                lines.Add(elem);
                                            }
                                            if (curve is Arc)
                                            {
                                                Arc elem = (Arc)curve;
                                                lines.Add(elem);
                                            }
                                        }
                                    }
                                }   
                            }

                            foreach (Edge edge in solid.Edges)
                            {
                                ElementId graphicsStyleId = edge.GraphicsStyleId;
                                GraphicsStyle graphicsStyle = cadInstance.Document.GetElement(graphicsStyleId) as GraphicsStyle;
                                if (graphicsStyle == null) continue;
                                Category styleCategory = graphicsStyle.GraphicsStyleCategory;

                                if (styleCategory.Name == layerName)
                                {
                                    Curve curve = edge.AsCurve();
                                    
                                    if (curve is Line)
                                    {
                                        Line elem = (Line)curve;
                                        lines.Add(elem);
                                    }
                                    if (curve is Arc)
                                    {
                                        Arc elem = (Arc)curve;
                                        lines.Add(elem);
                                    }
                                }
                            }
                        }
                        else // line, polyline,...
                        {
                            ElementId graphicsStyleId = geo.GraphicsStyleId;
                            GraphicsStyle graphicsStyle = cadInstance.Document.GetElement(graphicsStyleId) as GraphicsStyle;
                            if (graphicsStyle == null) continue;
                            Category styleCategory = graphicsStyle.GraphicsStyleCategory;

                            if (styleCategory.Name == layerName)
                            {
                                if (geo is PolyLine)
                                {
                                    PolyLine elem = (PolyLine)geo;
                                    lines.Add(geo);
                                }
                                if (geo is Line)
                                {
                                    Line elem = (Line)geo;
                                    lines.Add(geo);
                                }
                                if (geo is Arc)
                                {
                                    Arc elem = (Arc)geo;
                                    lines.Add(elem);
                                }
                            }
                        }
                    }
                }
            }
            return lines;
            #endregion
        }







    }
}