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
#endregion

namespace VSolution
{
    public class LocationPointUtils
    {
        public void SetLocationPoint_Elements(Document doc, List<ElementId> elementIds, string param_EW_Meter, string param_NS_Meter)
        {
            #region
            if (elementIds.Count == 0)
            {
                MessageBox.Show("Không có đối tượng được chọn!", "Warning!",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            try
            {
                if (elementIds.Count != 0)
                {
                    List<Element> lst_Elements = new List<Element>();
                    bool stop = false;
                    int n = 0;
                    foreach (ElementId id in elementIds)
                    {
                        Element e = doc.GetElement(id);
                        Parameter param_NS = e.LookupParameter(param_NS_Meter);
                        Parameter param_EW = e.LookupParameter(param_EW_Meter);
                        LocationPoint locationPoint = e.Location as LocationPoint;
                        if (param_NS != null && param_EW != null && locationPoint != null)
                        {
                            lst_Elements.Add(e);
                            n++;
                        }
                    }
                    if (n == 0)
                    {
                        stop = true;
                    }
                    if (stop == true)
                    {
                        MessageBox.Show("- Các đối tượng đang chọn không có Parameter: " + param_NS_Meter + " & " + param_EW_Meter +
                            "\n=> Vui lòng thêm Parameter hoặc chỉnh lại Setting!", "Warning!",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    if (stop == false)
                    {
                        Transaction trans = new Transaction(doc, "Set Location Point");
                        trans.Start();

                        for (int i = 0; i < lst_Elements.Count; i++)
                        {
                            Element e = lst_Elements[i];
                            LocationPoint locationPoint = e.Location as LocationPoint;
                            
                            if (locationPoint != null)
                            {
                                XYZ old_Location = locationPoint.Point;

                                // Tọa độ cũ Z của đối tượng (đơn vị: feet)
                                double e_Z_Feet = old_Location.Z;

                                // Tọa độ Survey lấy từ Parameter (đơn vị: m)
                                // Bổ sung bảng chọn và đổi sang cùng đơn vị Mét nếu đơn vị nhập vào khác Mét ???
                                double e_SurveyPoint_X_Meter = e.LookupParameter(param_EW_Meter).AsDouble();
                                double e_SurveyPoint_Y_Meter = e.LookupParameter(param_NS_Meter).AsDouble();

                                XYZ newLocation = SurveyPointToInternalOrigin(doc, e_SurveyPoint_X_Meter, e_SurveyPoint_Y_Meter);

                                XYZ new_Location = new XYZ(newLocation.X, newLocation.Y, e_Z_Feet);

                                // Gán vị trí mới cho đối tượng
                                locationPoint.Point = new_Location;
                            }
                        }
                        trans.Commit();

                        // Complete
                        MessageBox.Show("Done!", "Set Location Point!",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "Error!",
                            MessageBoxButton.OK, MessageBoxImage.Error);
            }
            #endregion
        }

        public void GetSurveyPoint_Elements(Document doc, List<ElementId> elementIds)
        {
            #region
            if (elementIds.Count == 0)
            {
                MessageBox.Show("Không có đối tượng được chọn!", "Warning!",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            try
            {
                if (elementIds.Count != 0)
                {
                    for (int i = 0; i < elementIds.Count; i++)
                    {
                        Element e = doc.GetElement(elementIds[i]);
                        LocationPoint locationPoint = e.Location as LocationPoint;

                        if (locationPoint != null)
                        {
                            double e_OriginPoint_X_Feet = locationPoint.Point.X;
                            double e_OriginPoint_Y_Feet = locationPoint.Point.Y;
                            double e_OriginPoint_Z_Feet = locationPoint.Point.Z;

                            XYZ originPoint = new XYZ(e_OriginPoint_X_Feet, e_OriginPoint_Y_Feet, e_OriginPoint_Z_Feet);

                            XYZ surveyPoint_Feet = InternalOriginToSurveyPoint(doc, e_OriginPoint_X_Feet, e_OriginPoint_Y_Feet);
                            double X_Meter = Math.Round(VSolutionUnitUtils.FeetToMeter(surveyPoint_Feet.X), 3);
                            double Y_Meter = Math.Round(VSolutionUnitUtils.FeetToMeter(surveyPoint_Feet.Y), 3);
                            double Z_Meter = Math.Round(VSolutionUnitUtils.FeetToMeter(e_OriginPoint_Z_Feet), 3);

                            XYZ location_SurveyPoint_Meter = new XYZ(X_Meter, Y_Meter, Z_Meter);

                            // For showing
                            MessageBox.Show(location_SurveyPoint_Meter.ToString(), "Survey Point", 
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "Error!",
                            MessageBoxButton.OK, MessageBoxImage.Error);
            }
            #endregion
        }

        //==================================================================================================================
        /// <summary>
        /// Xác định tọa độ Internal Origin Point (Đơn vị: Feet) từ tọa độ Survey Point để nhập vào LocationPoint của đối tượng.
        /// Hàm có sẵn từ API của Revit.
        /// </summary>
        public XYZ SurveyPointToInternalOrigin(Document doc, double survey_EW_Meter, double survey_NS_Meter)
        {
            #region
            XYZ surveyPoint_Feet = new XYZ(VSolutionUnitUtils.MeterToFeet(survey_EW_Meter), VSolutionUnitUtils.MeterToFeet(survey_NS_Meter), 0);

            // Tọa độ Internal Origin của đối tượng
            XYZ pointLocation = doc.ActiveProjectLocation.GetTotalTransform().OfPoint(surveyPoint_Feet);

            return pointLocation;
            #endregion
        }

        /// <summary>
        /// Xác định tọa độ Internal Origin Point (Đơn vị: Feet) từ tọa độ Survey Point để nhập vào LocationPoint của đối tượng.
        /// Hàm xác định thủ công.
        /// </summary>
        public XYZ SurveyPointToInternalOrigin2(Document doc, double survey_EW_Meter, double survey_NS_Meter)
        {
            #region
            // Lấy góc xoay "Angle to True North" của Project Base Point
            BasePoint projectBasePoint = GetProjectBasePoint(doc);
            double projectBasePoint_AngleToTrueNorth_Radian = projectBasePoint.get_Parameter(BuiltInParameter.BASEPOINT_ANGLETON_PARAM).AsDouble();
            double angleToTrueNorth_Degrees = VSolutionUnitUtils.RadiansToDegrees(projectBasePoint_AngleToTrueNorth_Radian);

            // Lấy tọa độ của Survey Point
            BasePoint basePoint = GetSurveyPoint(doc);
            XYZ survey_Position = GetBasePointPosition(basePoint);
            XYZ survey_SharedPosition = GetBasePointSharedPosition(basePoint);
            //double internalPoint_X_Feet = survey_SharedPosition.X - survey_Position.X;
            //double internalPoint_Y_Feet = survey_SharedPosition.Y - survey_Position.Y;

            //----------------------------------------------------
            // Đổi đơn vị Survey Point của đối tượng sang Feet
            double e_SurveyPoint_X_Feet = VSolutionUnitUtils.MeterToFeet(survey_EW_Meter);
            double e_SurveyPoint_Y_Feet = VSolutionUnitUtils.MeterToFeet(survey_NS_Meter);

            // Tính LocationPoint theo Internal Origin để gán cho đối tượng (đơn vị: Feet)
            // bỏ qua cách này, cách này chỉ đúng trong trường hợp "Angle to True North = 0"
            //e_NewPoint_X_Feet = e_SurveyPoint_X_Feet - internalPoint_X_Feet;
            //e_NewPoint_Y_Feet = e_SurveyPoint_Y_Feet - internalPoint_Y_Feet;

            #region Tính LocationPoint
            //*** Tính LocationPoint 
            // Xem công thức tính và hình mô tả trong folder "Công thức tính tọa độ"
            //- Góc của đường chéo giữa (Survey_Position tới gốc 0) và (cạnh Survey_Position_Y)
            double X = survey_Position.X;
            double Y = survey_Position.Y;

            e_SurveyPoint_X_Feet = e_SurveyPoint_X_Feet - survey_SharedPosition.X;
            e_SurveyPoint_Y_Feet = e_SurveyPoint_Y_Feet - survey_SharedPosition.Y;

            double surveyPoint_Angle_Hypotenuse_Degree = 0;
            if (Y == 0)
            {
                surveyPoint_Angle_Hypotenuse_Degree = 90;
            }
            if (Y != 0)
            {
                surveyPoint_Angle_Hypotenuse_Degree = VSolutionUnitUtils.RadiansToDegrees(Math.Atan(X / Y));
            }
            //- Đường chéo của (Survey Position) và (điểm gốc 0)
            double surveyPoint_Length_Hypotenuse_Feet = 0;

            if (X == 0)
            {
                surveyPoint_Length_Hypotenuse_Feet = Y;
            }
            if (Y == 0)
            {
                surveyPoint_Length_Hypotenuse_Feet = X;
            }
            if (X != 0 && Y != 0)
            {
                surveyPoint_Length_Hypotenuse_Feet = X / Math.Sin(VSolutionUnitUtils.DegreesToRadians(surveyPoint_Angle_Hypotenuse_Degree));
            }

            //- Dời về gốc tọa độ
            double Y1_Transform = e_SurveyPoint_Y_Feet
                + (surveyPoint_Length_Hypotenuse_Feet * Math.Cos(VSolutionUnitUtils.DegreesToRadians(angleToTrueNorth_Degrees + surveyPoint_Angle_Hypotenuse_Degree)));
            double X1_Transform = e_SurveyPoint_X_Feet
                + (surveyPoint_Length_Hypotenuse_Feet * Math.Sin(VSolutionUnitUtils.DegreesToRadians(angleToTrueNorth_Degrees + surveyPoint_Angle_Hypotenuse_Degree)));

            //- Xoay
            // Góc tạo bởi N và E
            double angle_N_E_Degrees = VSolutionUnitUtils.RadiansToDegrees(Math.Atan(Y1_Transform / X1_Transform));
            // Chiều dài đường chéo sau khi dời về gốc tọa độ
            double length_Hypotenuse_Feet = Y1_Transform / Math.Sin(VSolutionUnitUtils.DegreesToRadians(angle_N_E_Degrees));

            //- Tính tọa độ Internal Origin mới
            double e_NewOrigin_Y_Feet = length_Hypotenuse_Feet * Math.Sin(VSolutionUnitUtils.DegreesToRadians(angleToTrueNorth_Degrees + angle_N_E_Degrees));
            double e_NewOrigin_X_Feet = length_Hypotenuse_Feet * Math.Cos(VSolutionUnitUtils.DegreesToRadians(angleToTrueNorth_Degrees + angle_N_E_Degrees));
            #endregion

            // Tọa độ Internal Origin của đối tượng
            XYZ pointLocation = new XYZ(e_NewOrigin_X_Feet, e_NewOrigin_Y_Feet, 0);

            return pointLocation;
            #endregion
        }

        /// <summary>
        /// Xác định tọa độ Survey Point (Đơn vị: Feet) từ tọa độ Internal Origin Point trong LocationPoint của đối tượng.
        /// Hàm có sẵn từ API của Revit.
        /// </summary>
        public XYZ InternalOriginToSurveyPoint(Document doc, double Origin_X_Feet, double Origin_Y_Feet)
        {
            #region
            XYZ originPoint_Feet = new XYZ(Origin_X_Feet, Origin_Y_Feet, 0);

            // Tọa độ Survey Point của đối tượng
            XYZ location_SurveyPoint = doc.ActiveProjectLocation.GetTotalTransform().Inverse.OfPoint(originPoint_Feet);

            return location_SurveyPoint;
            #endregion
        }

        /// <summary>
        /// Xác định tọa độ Survey Point (Đơn vị: Feet) từ tọa độ Internal Origin Point trong LocationPoint của đối tượng.
        /// Hàm xác định thủ công.
        /// </summary>
        public XYZ InternalOriginToSurveyPoint2(Document doc, double Origin_X_Feet, double Origin_Y_Feet)
        {
            #region
            // Lấy góc xoay "Angle to True North" của Project Base Point
            BasePoint projectBasePoint = GetProjectBasePoint(doc);
            double projectBasePoint_AngleToTrueNorth_Radian = projectBasePoint.get_Parameter(BuiltInParameter.BASEPOINT_ANGLETON_PARAM).AsDouble();
            double angleToTrueNorth_Degrees = VSolutionUnitUtils.RadiansToDegrees(projectBasePoint_AngleToTrueNorth_Radian);

            // Lấy tọa độ của Survey Point
            BasePoint basePoint = GetSurveyPoint(doc);
            XYZ survey_Position = GetBasePointPosition(basePoint);
            XYZ survey_SharedPosition = GetBasePointSharedPosition(basePoint);

            #region Tính Survey Point 
            //*** Tính Survey Point 
            // Xem công thức tính và hình mô tả trong folder "Công thức tính tọa độ"
            //- Góc của đường chéo
            double X = survey_Position.X;
            double Y = survey_Position.Y;

            double surveyPoint_Angle_Hypotenuse_Degree = 0;
            if (Y == 0)
            {
                surveyPoint_Angle_Hypotenuse_Degree = 90;
            }
            if (Y != 0)
            {
                surveyPoint_Angle_Hypotenuse_Degree = VSolutionUnitUtils.RadiansToDegrees(Math.Atan(X / Y));
            }
            //- Đường chéo
            double surveyPoint_Length_Hypotenuse_Feet = 0;

            if (X == 0)
            {
                surveyPoint_Length_Hypotenuse_Feet = Y;
            }
            if (Y == 0)
            {
                surveyPoint_Length_Hypotenuse_Feet = X;
            }
            if (X != 0 && Y != 0)
            {
                surveyPoint_Length_Hypotenuse_Feet = X / Math.Sin(VSolutionUnitUtils.DegreesToRadians(surveyPoint_Angle_Hypotenuse_Degree));
            }

            // Góc tạo bởi N và E 
            double angle_N_E_Degrees = VSolutionUnitUtils.RadiansToDegrees(Math.Atan(Origin_Y_Feet / Origin_X_Feet)) - angleToTrueNorth_Degrees;

            // Chiều dài đường chéo sau khi dời SurveyPoint về gốc tọa độ
            double length_Hypotenuse_Feet = Origin_Y_Feet / Math.Sin(Math.Atan(Origin_Y_Feet / Origin_X_Feet));

            //- Khoảng dời từ gốc tọa độ tới điểm Survey thực tế
            double Y1_Transform = length_Hypotenuse_Feet * Math.Sin(VSolutionUnitUtils.DegreesToRadians(angle_N_E_Degrees));
            double X1_Transform = length_Hypotenuse_Feet * Math.Cos(VSolutionUnitUtils.DegreesToRadians(angle_N_E_Degrees));

            double e_SurveyPoint_Y_Feet = Y1_Transform - (surveyPoint_Length_Hypotenuse_Feet * Math.Cos(VSolutionUnitUtils.DegreesToRadians(angleToTrueNorth_Degrees + surveyPoint_Angle_Hypotenuse_Degree)));
            double e_SurveyPoint_X_Feet = X1_Transform - (surveyPoint_Length_Hypotenuse_Feet * Math.Sin(VSolutionUnitUtils.DegreesToRadians(angleToTrueNorth_Degrees + surveyPoint_Angle_Hypotenuse_Degree)));

            e_SurveyPoint_X_Feet = e_SurveyPoint_X_Feet + survey_SharedPosition.X;
            e_SurveyPoint_Y_Feet = e_SurveyPoint_Y_Feet + survey_SharedPosition.Y;
            #endregion

            // Tọa độ Survey Point của đối tượng
            XYZ location_SurveyPoint = new XYZ(e_SurveyPoint_X_Feet, e_SurveyPoint_Y_Feet, 0);

            return location_SurveyPoint;
            #endregion
        }

        public static BasePoint GetProjectBasePoint(Document doc)
        {
            #region
            BasePoint projectBasePoint = null;
#if RELEASE2018 || RELEASE2019 || RELEASE2020
            FilteredElementCollector allElem = new FilteredElementCollector(doc);
            projectBasePoint = allElem.OfCategory(BuiltInCategory.OST_ProjectBasePoint).FirstElement() as BasePoint;
#else
            // Version 2020.1 trở xuống không có hàm này
            projectBasePoint = BasePoint.GetProjectBasePoint(doc);
#endif
            return projectBasePoint;
        }
        public static BasePoint GetSurveyPoint(Document doc)
        {
            BasePoint sharedBasePoint = null;
#if RELEASE2018 || RELEASE2019 || RELEASE2020
            FilteredElementCollector allElem = new FilteredElementCollector(doc);
            sharedBasePoint = allElem.OfCategory(BuiltInCategory.OST_SharedBasePoint).FirstElement() as BasePoint;
#else
            // Version 2020.1 trở xuống không có hàm này
            sharedBasePoint = BasePoint.GetSurveyPoint(doc);
#endif
            return sharedBasePoint;
            #endregion
        }

        public XYZ GetBasePointPosition(BasePoint basePoint)
        {
            #region
            XYZ point = new XYZ();
#if RELEASE2018
            point = basePoint.get_BoundingBox(null).Min;
#else
            point = basePoint.Position;
#endif
            return point;
            #endregion
        }

        public XYZ GetBasePointSharedPosition(BasePoint basePoint)
        {
            #region
            XYZ point = new XYZ();
#if RELEASE2018
            double EW_Feet = basePoint.get_Parameter(BuiltInParameter.BASEPOINT_EASTWEST_PARAM).AsDouble();
            double NS_Feet = basePoint.get_Parameter(BuiltInParameter.BASEPOINT_NORTHSOUTH_PARAM).AsDouble();
            double ELEV_Feet = basePoint.get_Parameter(BuiltInParameter.BASEPOINT_ELEVATION_PARAM).AsDouble();
            point = new XYZ(EW_Feet, NS_Feet, ELEV_Feet);
#else
            point = basePoint.SharedPosition;
#endif
            return point;
            #endregion
        }

        /// <summary>
        /// Chuyển đổi tọa độ XYZ từ môi trường project sang môi trường family
        /// </summary>
        /// <param name="familyInstance"> Family trong project.</param>
        /// <param name="pointOnProject"> Điểm trong môi trường project.</param>
        /// <returns></returns>
        public XYZ ConvertPointFromProjectToFamily(FamilyInstance familyInstance, XYZ pointOnProject)
        {
            #region
            Transform transform = familyInstance.GetTotalTransform();
            XYZ newPoint = transform.Inverse.OfPoint(pointOnProject);
            return newPoint;
            #endregion
        }

        /// <summary>
        /// Chuyển đổi tọa độ từ family sang project (ngược lại)
        /// </summary>
        public XYZ ConvertPointFromFamilyToProject(FamilyInstance familyInstance, XYZ pointOnFamily)
        {
            Transform transform = familyInstance.GetTotalTransform();
            XYZ newPoint = transform.OfPoint(pointOnFamily);  // Không cần .Inverse
            return newPoint;
        }
    }
}
