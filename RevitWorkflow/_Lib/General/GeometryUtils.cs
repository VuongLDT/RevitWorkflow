#region using
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using MessageBox = System.Windows.MessageBox;

using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI.Selection;
using Autodesk.Revit.UI;
using Application = Autodesk.Revit.ApplicationServices.Application;
using View = Autodesk.Revit.DB.View;
#endregion

namespace VSolution
{
    public class GeometryUtils
    {
        //==================================================================================================================
        /// <summary>
        /// Xác định UV Point trong Plane từ XYZ Point
        /// </summary>
        public UV GetUVPointFromXYZPoint(Document doc, XYZ point)
        {
            #region
            Plane plane = GetPlaneOfVew(doc.ActiveView);
            UV uV = new UV();
            plane.Project(point, out uV, out double distance);
            return uV;
            #endregion
        }

        //==================================================================================================================
        /// <summary>
        /// Xác định UV Point trong Plane từ XYZ Point của View
        /// </summary>
        public UV GetUVPointFromXYZPointInView(View view, XYZ point)
        {
            #region
            Plane plane = GetPlaneOfVew(view);
            UV uV = new UV();
            plane.Project(point, out uV, out double distance);
            return uV;
            #endregion
        }

        //==================================================================================================================
        /// <summary>
        /// Xác định XYZ Point từ UV Point trong Plane
        /// </summary>
        public XYZ GetXYZPointFromUVPoint(Plane plane, UV uV)
        {
            #region
            XYZ point_XYZ = plane.Origin + uV.U * plane.XVec + uV.V * plane.YVec;
            return point_XYZ;
            #endregion
        }

        //==================================================================================================================
        /// <summary>
        /// Xác định XYZ Point từ UV Point trong Plane của View
        /// </summary>
        public XYZ GetXYZPointFromUVPointInView(View view, UV uV)
        {
            #region
            Plane plane = GetPlaneOfVew(view);
            XYZ point_XYZ = plane.Origin + uV.U * plane.XVec + uV.V * plane.YVec;
            return point_XYZ;
            #endregion
        }

        //==================================================================================================================
        /// <summary>
        /// Tìm giao điểm giữa 2 curve được chiếu lên mặt phẳng 2D của View
        /// </summary>
        public static XYZ GetIntersectionPointFromCurveOn2DView(Document doc, Curve curve1, Curve curve2)
        {
            #region
            GeometryUtils geometryUtils = new GeometryUtils();
            XYZ intersectionPoint = null;

            XYZ p0_Curve1 = curve1.GetEndPoint(0);
            XYZ p1_Curve1 = curve1.GetEndPoint(1);
            XYZ p0_Curve2 = curve2.GetEndPoint(0);
            XYZ p1_Curve2 = curve2.GetEndPoint(1);

            XYZ flatten_P0_Curve1 = GeometryUtils.FlattenXYZOnViewPlane(doc, p0_Curve1);
            XYZ flatten_P1_Curve1 = GeometryUtils.FlattenXYZOnViewPlane(doc, p1_Curve1);
            XYZ flatten_P0_Curve2 = GeometryUtils.FlattenXYZOnViewPlane(doc, p0_Curve2);
            XYZ flatten_P1_Curve2 = GeometryUtils.FlattenXYZOnViewPlane(doc, p1_Curve2);

            Curve curve1Extended = Line.CreateUnbound(flatten_P0_Curve1, geometryUtils.CreateVector(flatten_P0_Curve1, flatten_P1_Curve1));
            Curve curve2Extended = Line.CreateUnbound(flatten_P0_Curve2, geometryUtils.CreateVector(flatten_P0_Curve2, flatten_P1_Curve2));

            curve1Extended.Intersect(curve2Extended, out IntersectionResultArray intersectionResultArray);

            if (intersectionResultArray != null) intersectionPoint = intersectionResultArray.get_Item(0).XYZPoint;

            return intersectionPoint;
            #endregion
        }

        //==================================================================================================================
        /// <summary>
        /// Tìm giao điểm giữa của CurveLoop và đường thẳng Line
        /// </summary>
        public static List<XYZ> GetIntersectionsCurveLoopWithLine(CurveLoop curveLoop, Line line)
        {
            #region
            List<XYZ> intersectionPoints = new List<XYZ>();

            // Duyệt qua từng đường cong trong CurveLoop
            foreach (Curve curve in curveLoop)
            {
                // Tìm giao điểm giữa curve và line
                IntersectionResultArray resultArray = null;
                SetComparisonResult comparisonResult = line.Intersect(curve, out resultArray);

                // Kiểm tra kết quả giao điểm
                if (comparisonResult == SetComparisonResult.Overlap ||
                    comparisonResult == SetComparisonResult.Subset)
                {
                    if (resultArray != null)
                    {
                        foreach (IntersectionResult result in resultArray)
                        {
                            // Kiểm tra tính hợp lệ của giao điểm
                            if (result != null)
                            {
                                XYZ intersectionPoint = result.XYZPoint;

                                // Kiểm tra để tránh trùng lặp
                                if (!intersectionPoints.Any(p => p.IsAlmostEqualTo(intersectionPoint)))
                                {
                                    intersectionPoints.Add(intersectionPoint);
                                }
                            }
                        }
                    }
                }
            }
            // Kiểm tra xem line có phải là Bound hay Unbound
            if (line.IsBound)
            {
                // Nếu là Bound line, sắp xếp theo khoảng cách từ điểm bắt đầu
                return intersectionPoints
                    .OrderBy(p => line.GetEndPoint(0).DistanceTo(p))
                    .ToList();
            }
            else
            {
                // Nếu là Unbound line, sắp xếp theo khoảng cách từ một điểm tham chiếu 
                // (ví dụ: gốc tọa độ hoặc một điểm cố định)
                XYZ referencePoint = XYZ.Zero; // Hoặc một điểm tham chiếu khác phù hợp với ngữ cảnh của bạn
                return intersectionPoints
                    .OrderBy(p => referencePoint.DistanceTo(p))
                    .ToList();
            }
            #endregion
        }

        //==================================================================================================================
        /// <summary>
        /// Tìm giao điểm giữa của CurveLoop và danh sách Points,
        /// List Points sẽ tạo Line liên tục qua các Points và tìm giao điểm
        /// </summary>
        public static List<XYZ> GetIntersectionsCurveLoopWithPointsList(CurveLoop curveLoop, List<XYZ> points)
        {
            #region
            List<XYZ> intersectionPoints = new List<XYZ>();

            // Duyệt qua các điểm để tạo line
            for (int i = 0; i < points.Count - 1; i++)
            {
                // Tạo line nối 2 điểm liên tiếp
                Line line = Line.CreateBound(points[i], points[i + 1]);

                // Duyệt qua từng đường cong trong CurveLoop
                foreach (Curve curve in curveLoop)
                {
                    // Tìm giao điểm giữa curve và line
                    IntersectionResultArray resultArray = null;
                    SetComparisonResult comparisonResult = line.Intersect(curve, out resultArray);

                    // Kiểm tra kết quả giao điểm
                    if (comparisonResult == SetComparisonResult.Overlap ||
                        comparisonResult == SetComparisonResult.Subset)
                    {
                        if (resultArray != null)
                        {
                            foreach (IntersectionResult result in resultArray)
                            {
                                // Kiểm tra tính hợp lệ của giao điểm
                                if (result != null)
                                {
                                    XYZ intersectionPoint = result.XYZPoint;
                                    // Kiểm tra để tránh trùng lặp
                                    if (!intersectionPoints.Any(p => p.IsAlmostEqualTo(intersectionPoint)))
                                    {
                                        intersectionPoints.Add(intersectionPoint);
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // Sắp xếp các điểm giao theo thứ tự xuất hiện
            return intersectionPoints
                .OrderBy(p => points.IndexOf(points.OrderBy(pt => pt.DistanceTo(p)).First()))
                .ToList();
            #endregion
        }
        //==================================================================================================================
        /// <summary>
        /// Tìm điểm gần nhất trên Bound Line với một điểm được chỉ định 'otherPoint'.
        /// </summary>
        public static XYZ GetClosestPointOnLineToOtherPoint(Line boundLine, XYZ otherPoint)
        {
            #region
            Line line = Line.CreateUnbound(boundLine.GetEndPoint(0), boundLine.Direction);
            return line.Project(otherPoint).XYZPoint;
            #endregion
        }

        //==================================================================================================================
        /// <summary>
        /// Tìm điểm gần nhất từ một điểm đã cho đến CurveLoop
        /// </summary>
        /// <param name="curveLoop">CurveLoop cần kiểm tra</param>
        /// <param name="point">Điểm tham chiếu</param>
        /// <returns>Điểm gần nhất trên CurveLoop so với điểm tham chiếu</returns>
        public static XYZ GetClosestPointFromPointToCurveLoop(CurveLoop curveLoop, XYZ point)
        {
            #region
            // Điểm gần nhất (khởi tạo ban đầu là null)
            XYZ closestPoint = null;

            // Khoảng cách nhỏ nhất (khởi tạo ban đầu là giá trị lớn)
            double minDistance = double.MaxValue;

            // Duyệt qua từng đường cong trong CurveLoop
            foreach (Curve curve in curveLoop)
            {
                // Tìm điểm gần nhất từ điểm point đến curve
                IntersectionResult result = curve.Project(point);

                // Nếu tìm được điểm chiếu
                if (result != null)
                {
                    XYZ projectedPoint = result.XYZPoint;
                    double distance = point.DistanceTo(projectedPoint);

                    // Nếu tìm thấy điểm gần hơn, cập nhật closestPoint và minDistance
                    if (distance < minDistance)
                    {
                        minDistance = distance;
                        closestPoint = projectedPoint;
                    }
                }
            }

            return closestPoint;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Tạo vector từ 2 Point
        /// </summary>
        public XYZ CreateVector(XYZ point_Origin, XYZ point_Top)
        {
            #region
            // Subtract(điểm gốc vector)
            // Fuction .Normalize() sẽ trả về tọa độ vector có độ dài bằng 1
            // Nếu không dùng function .Normalize() sẽ trả về vector có độ dài bằng khoảng cách giữa 2 điểm
            XYZ vector = point_Top.Subtract(point_Origin);
            return vector;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Lấy chiều dài của Vector
        /// </summary>
        public double GetLengthVector(XYZ vector)
        {
            #region
            double length = Math.Abs(vector.GetLength());
            return length;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Kiểm tra Point nằm trên Line thẳng
        /// </summary>
        public bool CheckPointInLine(XYZ point, Curve _Line)
        {
            #region
            if (_Line is Arc) return false;
            XYZ v1 = CreateVector(_Line.GetEndPoint(0), point);
            XYZ v2 = CreateVector(_Line.GetEndPoint(1), point);
            XYZ v3 = CreateVector(_Line.GetEndPoint(0), _Line.GetEndPoint(1));
            double l1 = GetLengthVector(v1);
            double l2 = GetLengthVector(v2);
            double l3 = GetLengthVector(v3);

            return ((l1 + l2) / l3) < 1.01;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Kiểm tra Point nằm trên Arc
        /// </summary>
        public bool CheckPointInArc(XYZ point, Arc _Arc)
        {
            #region
            ComparerUtils comparerUtils = new ComparerUtils();
            GeometryUtils geometryUtils = new GeometryUtils();

            XYZ vetor = geometryUtils.CreateVector(point, _Arc.Center);
            double DaiCung = _Arc.Length;

            if (comparerUtils.Compare2Points(_Arc.GetEndPoint(0), point) || comparerUtils.Compare2Points(_Arc.GetEndPoint(1), point)) return true;

            if (Math.Abs(vetor.GetLength() - _Arc.Radius) < 0.001) // dk nam tren duong tron
            {
                XYZ St_pt = _Arc.GetEndPoint(0);
                XYZ end_pt = _Arc.GetEndPoint(1);
                XYZ cen_pt = _Arc.Center;

                XYZ St_Vto_pt = geometryUtils.CreateVector(cen_pt, St_pt);
                XYZ end_Vto_pt = geometryUtils.CreateVector(cen_pt, end_pt);
                XYZ Pt_Vto = geometryUtils.CreateVector(cen_pt, point);

                Arc _arc = Arc.Create(_Arc.GetEndPoint(0), _Arc.GetEndPoint(1), point);
                XYZ St_pt1 = _arc.GetEndPoint(0);
                XYZ end_pt1 = _arc.GetEndPoint(1);
                XYZ cen_pt1 = _arc.Center;

                XYZ St_Vto_pt1 = geometryUtils.CreateVector(cen_pt1, St_pt1);
                XYZ end_Vto_pt1 = geometryUtils.CreateVector(cen_pt1, end_pt1);

                Plane plane0 = Plane.CreateByThreePoints(St_Vto_pt, end_Vto_pt, Pt_Vto);
                Plane plane1 = Plane.CreateByThreePoints(St_Vto_pt1, end_Vto_pt1, Pt_Vto);

                bool hCu = IsCounterClockwiseVector2(St_Vto_pt, end_Vto_pt, Pt_Vto);
                bool hMoi = IsCounterClockwiseVector2(St_Vto_pt1, end_Vto_pt1, Pt_Vto);

                if (Math.Abs(_arc.Length - DaiCung) < 0.001 && (hCu == hMoi))
                {
                    return true;
                }

            }
            return false;
            #endregion
        }
        private static bool IsCounterClockwiseVector2(XYZ baseVector, XYZ secondVector, XYZ specifieddVector)
        {
            #region
            Plane temp_plane = Plane.CreateByThreePoints(baseVector, secondVector, specifieddVector);
            double angle_Rad = baseVector.AngleOnPlaneTo(specifieddVector, temp_plane.Normal);
            if (angle_Rad < Math.PI) return true;
            if (angle_Rad > Math.PI) return false;
            return false;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Kiểm tra Point nằm trên Curve (Line and Arc)
        /// </summary>
        public static bool IsPointOnCurve(Curve curve, XYZ point, double tolerance = 0.001)
        {
            #region
            try
            {
                // Thử lấy tham số của điểm trên curve
                double param = curve.Project(point).Parameter;

                // Chỗ này phải dùng false vì giá trị param vừa lấy có thể lớn hơn 1,
                // True chỉ dùng khi param được normalized [0..1]
                XYZ projectedPoint = curve.Evaluate(param, false);

                // So sánh điểm được chiếu với điểm gốc
                return projectedPoint.DistanceTo(point) < tolerance;
            }
            catch
            {
                return false;
            }
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Tính khoảng cách từ điểm đầu đến điểm được chọn trên curve (Line and Arc)
        /// </summary>
        public static double GetDistanceAlongCurve(Curve curve, XYZ targetPoint)
        {
            #region
            // Lấy tham số của điểm được chiếu
            double param = curve.Project(targetPoint).Parameter;

            // Trường hợp chung cho mọi loại curve
            if (param >= 0)
            {
                // Lấy curve từ điểm đầu đến điểm đang xét
                Curve subCurve = null;

                try
                {
                    // Tạo subcurve từ điểm đầu tới điểm chiếu
                    subCurve = curve.Clone();
                    subCurve.MakeUnbound();
                    subCurve = subCurve.CreateTransformed(Transform.Identity);

                    // Tạo đoạn từ 0 đến param
                    if (curve.IsBound)
                    {
                        double startParam = curve.GetEndParameter(0);
                        subCurve.MakeBound(startParam, param);
                    }
                    else
                    {
                        // Cho curve không bị ràng buộc
                        subCurve.MakeBound(0, param);
                    }

                    // Trả về độ dài của đoạn subcurve
                    return subCurve.Length;
                }
                catch (Exception)
                {
                    // Phương pháp dự phòng: Chia nhỏ curve và tính tổng
                    if (curve.IsBound)
                    {
                        double startParam = curve.GetEndParameter(0);
                        int steps = 100; // Số bước chia nhỏ
                        double distance = 0;
                        double stepSize = (param - startParam) / steps;
                        XYZ prevPoint = curve.Evaluate(startParam, true);

                        for (int i = 1; i <= steps; i++)
                        {
                            double currentParam = startParam + i * stepSize;
                            if (currentParam > param) currentParam = param;
                            XYZ currentPoint = curve.Evaluate(currentParam, true);
                            distance += currentPoint.DistanceTo(prevPoint);
                            prevPoint = currentPoint;

                            if (currentParam >= param) break;
                        }
                        return distance;
                    }
                }
            }

            // Trường hợp không xử lý được - trả về 0
            return 0;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Tìm khoảng cách 0..1 trên CurveLoop giao điểm với Line, lấy giao điểm là điểm đầu tiên nếu số giao điểm > 1
        /// </summary>
        public static double GetParameterAtIntersectionPoint_WithLine_OnCurveLoop(CurveLoop curveLoop, Line line)
        {
            #region
            double totalLength = 0;
            List<Curve> curves = curveLoop.ToList();

            // Tính tổng chiều dài toàn bộ CurveLoop
            foreach (Curve curve in curves)
            {
                totalLength += curve.Length;
            }

            // Tìm giao điểm đầu tiên giữa Line và CurveLoop
            XYZ intersectionPoint = null;
            double accumulatedLength = 0;

            foreach (Curve curve in curves)
            {
                IntersectionResultArray resultArray = null;
                SetComparisonResult comparisonResult = line.Intersect(curve, out resultArray);

                if (comparisonResult == SetComparisonResult.Overlap ||
                    comparisonResult == SetComparisonResult.Subset)
                {
                    if (resultArray != null && resultArray.Size > 0)
                    {
                        intersectionPoint = resultArray.get_Item(0).XYZPoint;
                        break;
                    }
                }
                accumulatedLength += curve.Length;
            }

            // Nếu không có giao điểm
            if (intersectionPoint == null)
            {
                return -1;
            }

            // Reset accumulatedLength để tính từ đầu
            accumulatedLength = 0;

            // Tìm curve chứa giao điểm và tính khoảng cách
            foreach (Curve curve in curves)
            {
                // Kiểm tra xem giao điểm có nằm trên curve này không
                if (IsPointOnCurve(curve, intersectionPoint))
                {
                    // Tính khoảng cách từ điểm đầu đến giao điểm trên curve này
                    double distanceAlongCurve = GetDistanceAlongCurve(curve, intersectionPoint);

                    // Tính toán parameter: (accumulated length + distance on current curve) / total length
                    double parameter = (accumulatedLength + distanceAlongCurve) / totalLength;

                    return parameter;
                }
                accumulatedLength += curve.Length;
            }

            return -1;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Extend line tại điểm đầu và cuối
        /// </summary>
        //public static Line ExtendLine(Line originalLine, double startExtension, double endExtension)
        //{
        //    #region
        //    // Lấy điểm đầu và cuối của line gốc
        //    XYZ startPoint = originalLine.GetEndPoint(0);
        //    XYZ endPoint = originalLine.GetEndPoint(1);

        //    // Tính vector chỉ hướng của line
        //    XYZ lineDirection = (endPoint - startPoint).Normalize();

        //    // Tính điểm mới cho đầu line
        //    XYZ newStartPoint = startPoint - lineDirection * startExtension;

        //    // Tính điểm mới cho cuối line
        //    XYZ newEndPoint = endPoint + lineDirection * endExtension;

        //    // Tạo line mới với các điểm được mở rộng
        //    return Line.CreateBound(newStartPoint, newEndPoint);
        //    #endregion
        //}

        //==================================================================================
        /// <summary>
        /// Tạo Line từ 2 điểm và chọn ra Line có chiều dài lớn nhất
        /// </summary>
        public static Line GetLineMaxLengthFromPoints(List<XYZ> points)
        {
            #region
            if (points == null || points.Count < 2)
                return null;

            Line lineMaxLength = null;
            double maxLength = 0;

            for (int i = 0; i < points.Count; i++)
            {
                for (int j = i + 1; j < points.Count; j++)
                {
                    // Kiểm tra hai điểm có trùng nhau không
                    if (!points[i].IsAlmostEqualTo(points[j]))
                    {
                        Line currentLine = Line.CreateBound(points[i], points[j]);
                        double currentLength = currentLine.ApproximateLength;

                        if (currentLength > maxLength)
                        {
                            maxLength = currentLength;
                            lineMaxLength = currentLine;
                        }
                    }
                }
            }
            return lineMaxLength;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Offset Point với vector và khoảng cách
        /// </summary>
        public XYZ OffsetPoint(XYZ originPoint, XYZ vector, double length)
        {
            #region
            // - Đưa vector đầu vào thành vector có độ dài bằng 1, giữ nguyên hướng
            XYZ normalizeVector = vector.Normalize();

            // - Nhân normalizeVector với giá trị chiều dài 'length', 
            // tạo ra vector dịch chuyển có hướng giống vector ban đầu, có độ dài bằng 'length'
            XYZ displacement = normalizeVector.Multiply(length);

            // - Cộng 'displacement' với điểm gốc 'originPoint' để có điểm mới
            XYZ newPoint = originPoint + displacement;

            return newPoint;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Khoảng cách từ Top-Point của Line đến Plane
        /// </summary>

        // Return the 3D intersection point between
        // a line and a plane.
        // https://forums.autodesk.com/t5/revit-api-forum/how-can-we-calculate-the-intersection-between-the-plane-and-the/m-p/9785834
        // https://stackoverflow.com/questions/5666222/3d-line-plane-intersection
        // Determine the point of intersection between 
        // a plane defined by a point and a normal vector 
        // and a line defined by a point and a direction vector.
        // planePoint - A point on the plane.
        // planeNormal - The normal vector of the plane.
        // linePoint - A point on the line.
        // lineDirection - The direction vector of the line.
        // lineParameter - The intersection distance along the line.
        // Return - The point of intersection between the 
        // line and the plane, null if the line is parallel 
        // to the plane.
        public static XYZ Distance_Line_Plane_Intersection(XYZ Line_PointTop, XYZ Line_PointOrigin, Plane plane,
            out double distanceTopPointToPlane)
        {
            #region
            Line line = Line.CreateBound(Line_PointOrigin, Line_PointTop);

            XYZ planePoint = plane.Origin;
            XYZ planeNormal = plane.Normal;
            XYZ linePoint = line.GetEndPoint(1);

            XYZ lineDirection = (line.GetEndPoint(0) - linePoint).Normalize();

            // Is the line parallel to the plane, i.e.,
            // perpendicular to the plane normal?

            if (planeNormal.DotProduct(lineDirection) == 0.0)
            {
                distanceTopPointToPlane = double.NaN;
                return null;
            }

            distanceTopPointToPlane =
                (planeNormal.DotProduct(planePoint) - planeNormal.DotProduct(linePoint))
                / planeNormal.DotProduct(lineDirection);

            //distanceLineAndPlane = Math.Abs(distanceLineAndPlane);

            return linePoint + distanceTopPointToPlane * lineDirection;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Tạo Plane vuông góc với Top-Point.
        /// </summary>
        public Plane PlanePerpendicularAtTopPoint(Document doc, XYZ TopPoint, XYZ OriginPoint)
        {
            #region
            // Vector giữa 2 điểm Origin và Arrow
            XYZ vector_Origin_Arrow = CreateVector(OriginPoint, TopPoint);

            // Điểm vuông góc với vector Origin_Arrow
            XYZ point_Perpendicular_Origin_And_Arrow = TopPoint.CrossProduct(OriginPoint);

            // Vector từ điểm Perpendicular tới điểm Origin
            XYZ vector_Origin_PerpendicularPoint = CreateVector(OriginPoint, point_Perpendicular_Origin_And_Arrow);

            // Góc giữa vector Origin_PerpendicularPoint và vector Origin_Arrow
            double angle_Degrees = VSolutionUnitUtils.RadiansToDegrees(vector_Origin_PerpendicularPoint.AngleTo(vector_Origin_Arrow));

            // Khoảng cách giữa điểm Origin và điểm Perpendicular
            double distance_Origin_PerpendicularPoint = OriginPoint.DistanceTo(point_Perpendicular_Origin_And_Arrow);

            // Khoảng cách từ điểm Origin tới điểm chiếu vuông góc của điểm Perpendicular lên vector Origin_Arrow
            double distance_PerpPoint_PointPerp = distance_Origin_PerpendicularPoint * Math.Sin(VSolutionUnitUtils.DegreesToRadians(angle_Degrees - 90));

            // Điểm vuông góc mới có điểm chiếu vuông góc lên vector Origin_Arrow tại điểm Origin
            XYZ new_PerpPoint = point_Perpendicular_Origin_And_Arrow;
            if (distance_Origin_PerpendicularPoint != 0.0)
            {
                new_PerpPoint = OffsetPoint(point_Perpendicular_Origin_And_Arrow, vector_Origin_Arrow, distance_PerpPoint_PointPerp);
            }

            // Vector vuông góc với vector Origin_Arrow nằm trong cùng mặt phẳng
            XYZ vector_Perp = CreateVector(OriginPoint, new_PerpPoint);

            // Điểm thứ 2 tại mũi vector để xác định Ref Plane đi qua 2 điểm
            // Điểm này phải nằm trong mặt phẳng O & ArrowPoint & OriginPoint
            XYZ point2_Perpendicular_Arrow = OffsetPoint(TopPoint, vector_Perp, GetLengthVector(vector_Perp));

            // Vector vuông góc với vector của Origin và Arrow
            // Vector này phải nằm trong mặt phẳng chứa vector (0 >> Origin_Point) và (0 >> Arrow_Point)
            XYZ vector_Perpendicular_Point2_Arrow_Point2_Origin = vector_Origin_Arrow.CrossProduct(vector_Perp);

            Transaction trans = new Transaction(doc, "Create Plane");
            if (doc.IsModifiable == false)
            {
                trans.Start();
            }
            // Mặt phẳng vuông góc với Line tại Top-Point
            ReferencePlane refPlane = doc.Create.NewReferencePlane(TopPoint, point2_Perpendicular_Arrow, vector_Perpendicular_Point2_Arrow_Point2_Origin, doc.ActiveView);
            refPlane.Name = refPlane.Id.ToString();
            Plane plane = refPlane.GetPlane();
            doc.Delete(refPlane.Id);

            if (trans.HasStarted())
            {
                trans.Commit();
            }
            return plane;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Tạo và set Plane cho ActiveView.
        /// </summary>
        public void SetPlaneActiveView(Document doc)
        {
            #region
            Plane plane = GetPlaneOfVew(doc.ActiveView);
            SketchPlane skp = SketchPlane.Create(doc, plane);
            doc.ActiveView.SketchPlane = skp;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Kiểm tra 2 Line có song song với nhau không.
        /// </summary>
        public bool CheckParallelLine(Line line1, Line line2)
        {
            #region
            bool parallel = false;
            XYZ point0_Line1 = line1.GetEndPoint(0);
            XYZ point1_Line1 = line1.GetEndPoint(1);
            XYZ vector_Line1 = CreateVector(point0_Line1, point1_Line1);

            XYZ point0_Line2 = line2.GetEndPoint(0);
            XYZ point1_Line2 = line2.GetEndPoint(1);
            XYZ vector_Line2 = CreateVector(point0_Line2, point1_Line2);

            double angle_Line1_Line2 = Math.Round(VSolutionUnitUtils.RadiansToDegrees(vector_Line1.AngleTo(vector_Line2)), 10);

            if (angle_Line1_Line2 == 0.0 || angle_Line1_Line2 == 180.0)
            {
                parallel = true;
            }
            return parallel;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Chọn và trả về Edge của đối tượng
        /// </summary>
        public Edge GetElementEdge(Document doc, UIDocument uidoc)
        {
            #region
            int old_DetailLevel = doc.ActiveView.get_Parameter(BuiltInParameter.VIEW_DETAIL_LEVEL).AsInteger();

            using (Transaction trans = new Transaction(doc, "Set Detail Level for Active View to Medium"))
            {
                trans.Start();

                doc.ActiveView.get_Parameter(BuiltInParameter.VIEW_DETAIL_LEVEL).Set(2);

                trans.Commit();
            }

            Selection pick_sel = uidoc.Selection;
            Reference ref_Edge = pick_sel.PickObject(ObjectType.Edge, "Select Edge") as Reference;

            using (Transaction trans = new Transaction(doc, "Set Detail Level for Active View to Origin"))
            {
                trans.Start();

                doc.ActiveView.get_Parameter(BuiltInParameter.VIEW_DETAIL_LEVEL).Set(old_DetailLevel);

                trans.Commit();
            }

            GeometryObject geometryObject = doc.GetElement(ref_Edge).GetGeometryObjectFromReference(ref_Edge);

            Edge edge_selected = geometryObject as Edge;

            bool SolidInstance = ref_Edge.ConvertToStableRepresentation(doc).Contains("INSTANCE");

            if (SolidInstance)
            {
                Edge instEdge = null;
                Reference symbolRef = ref_Edge;

                Options gOptions = new Options();
                gOptions.ComputeReferences = true;
                gOptions.DetailLevel = ViewDetailLevel.Medium;
                gOptions.IncludeNonVisibleObjects = false;

                Element elem = doc.GetElement(symbolRef.ElementId);

                string stableRefSymbol = symbolRef.ConvertToStableRepresentation(doc);

                string[] tokenList = stableRefSymbol.Split(new char[] { ':' });

                string stableRefInst = tokenList[3] + ":" + tokenList[4] + ":" + tokenList[5];

                GeometryElement geomElem = elem.get_Geometry(gOptions);

                foreach (GeometryObject geomElemObj in geomElem)
                {
                    GeometryInstance geomInst = geomElemObj as GeometryInstance;

                    if (geomInst != null)
                    {
                        GeometryElement gInstGeom = geomInst.GetInstanceGeometry();

                        foreach (GeometryObject gGeomObject in gInstGeom)
                        {
                            Solid solid = gGeomObject as Solid;
                            if (solid != null)
                            {
                                foreach (Edge edge in solid.Edges)
                                {
                                    string stableRef = edge.Reference.ConvertToStableRepresentation(doc);

                                    if (stableRef == stableRefInst)
                                    {
                                        instEdge = edge;
                                        edge_selected = edge;
                                        break;
                                    }
                                }
                            }
                            if (instEdge != null)
                            {
                                // already found, exit early
                                break;
                            }
                        }
                    }
                    if (instEdge != null)
                    {
                        // already found, exit early
                        break;
                    }
                }
            }
            return edge_selected;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Trả về OuterLoop EdgeArray từ Face
        /// </summary>
        // In Revit API discussion forum thread
        // https://forums.autodesk.com/t5/revit-api-forum/is-the-first-edgeloop-still-the-outer-loop/m-p/7225379
        public static EdgeArray OuterLoop(Face F)
        {
            #region
            EdgeArray eaMin = null;
            EdgeArrayArray loops = F.EdgeLoops;
            double uMin = double.MaxValue;
            foreach (EdgeArray a in loops)
            {
                double uMin2 = double.MaxValue;
                foreach (Edge e in a)
                {
                    double min = MinU(e.AsCurve(), F);
                    if (min < uMin2) { uMin2 = min; }
                }
                if (uMin2 < uMin)
                {
                    uMin = uMin2;
                    eaMin = a;
                }
            }
            return eaMin;
            #endregion
        }

        public static double MinU(Curve C, Face F)
        {
            #region
            return C.Tessellate()
              .Select<XYZ, IntersectionResult>(p => F.Project(p))
              .Min<IntersectionResult>(ir => ir.UVPoint.U);
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Trả về OuterLoop Planar Face từ Face
        /// </summary>
        public static EdgeArray PlanarFaceOuterLoop(Face F)
        {
            #region
            PlanarFace face = F as PlanarFace;
            if (face == null)
            {
                return null;
            }
            Transform T = Transform.Identity;
            T.BasisZ = face.FaceNormal;
            T.BasisX = face.XVector;
            T.BasisY = face.YVector;
            T.Origin = face.Origin;
            Transform Tinv = T.Inverse;

            EdgeArray eaMin = null;
            EdgeArrayArray loops = F.EdgeLoops;
            double uMin = double.MaxValue;
            foreach (EdgeArray a in loops)
            {
                double uMin2 = double.MaxValue;
                foreach (Edge e in a)
                {
                    double min = MinX(e.AsCurve(), Tinv);
                    if (min < uMin2) { uMin2 = min; }
                }
                if (uMin2 < uMin)
                {
                    uMin = uMin2;
                    eaMin = a;
                }
            }
            return eaMin;
            #endregion
        }
        public static double MinX(Curve C, Transform Tinv)
        {
            #region
            return C.Tessellate()
              .Select<XYZ, XYZ>(p => Tinv.OfPoint(p))
              .Min<XYZ>(p => p.X);
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Get Element from face reference
        /// </summary>
        public static Element GetElementFromFaceRef(Document doc, Reference faceRef)
        {
            #region
            string stableRef = faceRef.ConvertToStableRepresentation(doc);

            string baseStableRef = stableRef;
            if (stableRef.Contains(":INSTANCE:"))
            {
                baseStableRef = stableRef.Split(new string[] { ":INSTANCE:" }, StringSplitOptions.None).FirstOrDefault();
            }
            Reference baseRef = Reference.ParseFromStableRepresentation(doc, baseStableRef);
            Element baseElem = doc.GetElement(baseRef.ElementId);

            return baseElem;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Chiếu 3D point lên mặt phẳng 2D của view
        /// </summary>
        public static XYZ FlattenXYZOnViewPlane(Document doc, XYZ xYZ)
        {
            #region
            GeometryUtils geometryUtils = new GeometryUtils();
            UV uv = geometryUtils.GetUVPointFromXYZPoint(doc, xYZ);
            Plane plane = GetPlaneOfVew(doc.ActiveView);
            return geometryUtils.GetXYZPointFromUVPoint(plane, uv);
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Get Plane of view
        /// </summary>
        public static Plane GetPlaneOfVew(View view)
        {
            #region
            // Nếu view là 3D view
            if (view.ViewType == ViewType.ThreeD)
            {
                // Lấy direction của view
                XYZ viewDir = view.ViewDirection;
                XYZ viewUp = view.UpDirection;
                XYZ viewRight = viewUp.CrossProduct(viewDir);

                // Tạo plane vuông góc với view direction
                XYZ origin = view.Origin;
                return Plane.CreateByOriginAndBasis(origin, viewRight, viewUp);
            }

            // Nếu là 2D view và có SketchPlane
            if (view.SketchPlane != null)
            {
                return view.SketchPlane.GetPlane();
            }

            // Fallback cho các loại view khác
            XYZ normal = view.ViewDirection;
            XYZ viewOrigin = view.Origin;

            if (view.GenLevel != null)
            {
                viewOrigin = new XYZ(0, 0, view.GenLevel.Elevation);
            }

            return Plane.CreateByNormalAndOrigin(normal, viewOrigin);
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Trả về True nếu SecondVector ngược chiều kim đồng hồ với BaseVector.
        /// Ngược chiều tính trên 1/2 đường tròn (180 độ).
        /// </summary>
        public static bool IsCounterClockwiseVector(Document doc, XYZ baseVector, XYZ secondVector)
        {
            #region
            Plane temp_plane = GeometryUtils.GetPlaneOfVew(doc.ActiveView);
            double angle_Rad = baseVector.AngleOnPlaneTo(secondVector, temp_plane.Normal);
            if (angle_Rad < Math.PI) return true;
            if (angle_Rad > Math.PI) return false;
            return false;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Tạo Line ngang trong View.
        /// </summary>
        public static Line HorizontalLineOnViewPlane(View view)
        {
            #region
            // Note: Dựa vào RightDirection của View
            GeometryUtils geometryUtils = new GeometryUtils();

            BoundingBoxXYZ boundingBox = view.get_BoundingBox(null);

            XYZ bottomLeft = boundingBox.Min;
            XYZ topRight = boundingBox.Max;

            XYZ startPoint = 0.5 * (bottomLeft + topRight);
            XYZ endPoint = geometryUtils.OffsetPoint(startPoint, view.RightDirection, 1);

            return Line.CreateBound(startPoint, endPoint);
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Tạo Line dọc trong View.
        /// </summary>
        public static Line VerticalLineOnViewPlane(View view)
        {
            #region
            // Note: Dựa vào UpDirection của View
            GeometryUtils geometryUtils = new GeometryUtils();

            BoundingBoxXYZ boundingBox = view.get_BoundingBox(null);

            XYZ bottomLeft = boundingBox.Min;
            XYZ topRight = boundingBox.Max;

            // Tạo điểm đầu và điểm cuối của đường thẳng
            XYZ startPoint = 0.5 * (bottomLeft + topRight);
            XYZ endPoint = geometryUtils.OffsetPoint(startPoint, view.UpDirection, 1);
            return Line.CreateBound(startPoint, endPoint);
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Tạo Vector dọc hướng lên trên trong View.
        /// </summary>
        public static XYZ UpVectorOnViewPlane(View view)
        {
            #region
            //GeometryUtils geometryUtils = new GeometryUtils();
            //XYZ rightVector = view.RightDirection;
            //XYZ flatten_p0_Origin = GeometryUtils.FlattenXYZOnViewPlane(doc, new XYZ());
            //XYZ flatten_p1_Origin = GeometryUtils.FlattenXYZOnViewPlane(doc, rightVector);
            //Line line_Horizontal = Line.CreateBound(flatten_p0_Origin, flatten_p1_Origin);
            //XYZ axis = geometryUtils.CreateVector(flatten_p0_Origin, geometryUtils.OffsetPoint(flatten_p0_Origin, view.ViewDirection, 1));
            //Transform rotate = Transform.CreateRotation(axis, Math.PI / 2);
            //Curve lineRotate = line_Horizontal.CreateTransformed(rotate);
            //Line linePerp = lineRotate as Line;
            //XYZ upVector = linePerp.Direction;

            XYZ upVector = view.UpDirection;

            return upVector;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Tạo Vector vuông góc với OriginLine và hướng lên phía trên OriginLine
        /// </summary>
        public static XYZ PerpendicularVectorWithOriginLine(Document doc, View view, Line originLine, double vectorLength)
        {
            #region
            GeometryUtils geometryUtils = new GeometryUtils();

            XYZ p0_Origin = originLine.GetEndPoint(0);
            XYZ p1_Origin = originLine.GetEndPoint(1);
            XYZ flatten_p0_Origin = GeometryUtils.FlattenXYZOnViewPlane(doc, p0_Origin);
            XYZ flatten_p1_Origin = GeometryUtils.FlattenXYZOnViewPlane(doc, p1_Origin);

            // Tạo Line mới từ line gốc
            Line line = Line.CreateBound(flatten_p0_Origin, flatten_p1_Origin);
            XYZ startPoint = line.GetEndPoint(0);
            XYZ endPoint = line.GetEndPoint(1);
            // Lấy điểm giữa line
            XYZ centerLine = 0.5 * (startPoint + endPoint);
            // Offset CenterLine Point theo hướng vuông góc với view
            XYZ centerLineOffset = geometryUtils.OffsetPoint(centerLine, view.ViewDirection, 1);
            // Trục xoay tại điểm centerline
            XYZ axis = geometryUtils.CreateVector(centerLine, centerLineOffset);
            // Tạo Transform xoay 90 độ
            Transform rotate = Transform.CreateRotation(axis, Math.PI / 2);
            // Tạo Curve xoay 90 độ từ line
            Curve lineRotate = line.CreateTransformed(rotate);
            // Line mới đã xoay 90 độ
            Line linePerp = lineRotate as Line;
            XYZ p0 = linePerp.GetEndPoint(0);
            XYZ p0_Offset = geometryUtils.OffsetPoint(p0, linePerp.Direction, vectorLength);
            // Tạo vector của line đã xoay 90 độ
            XYZ vectorPerpendicular = geometryUtils.CreateVector(p0, p0_Offset);
            // Vector hướng về bên phải trong của view
            XYZ rightVector = view.RightDirection;
            // Góc tạo bởi vector ngang và vector vuông góc với RangeLine
            double angle_Rad_PerpVector = rightVector.AngleOnPlaneTo(vectorPerpendicular, view.ViewDirection);
            double angle_Deg_PerpVector = VSolutionUnitUtils.RadiansToDegrees(angle_Rad_PerpVector);
            // Góc tạo bởi vector ngang và vector hướng của RangeLine
            double angle_Rad_WithOriginLine = rightVector.AngleOnPlaneTo(originLine.Direction, view.ViewDirection);
            double angle_Deg_WithOriginLine = VSolutionUnitUtils.RadiansToDegrees(angle_Rad_WithOriginLine);
            // Trường hợp đường chéo đi từ (> 0) độ tới (<= 90) độ, góc phần tư 1 và 3 ngược chiều kim đồng hồ
            if (angle_Deg_WithOriginLine > 0 && angle_Deg_WithOriginLine <= 90 || angle_Deg_WithOriginLine > 180 && angle_Deg_WithOriginLine <= 270)
            {
                // Điều kiện vector hướng lên phía trên Line
                bool flag1 = angle_Deg_PerpVector > 90 && angle_Deg_PerpVector <= 180;
                if (!flag1) vectorPerpendicular = vectorPerpendicular.Negate();
            }
            //  Trường hợp đường chéo đi từ (> 90) độ tới (<= 180) độ, góc phần tư 2 và 4 ngược chiều kim đồng hồ
            if (angle_Deg_WithOriginLine > 90 && angle_Deg_WithOriginLine <= 180 || angle_Deg_WithOriginLine > 270 && angle_Deg_WithOriginLine <= 360)
            {
                // Điều kiện vector hướng lên phía trên Line
                bool flag1 = angle_Deg_PerpVector > 0 && angle_Deg_PerpVector <= 90;
                if (!flag1) vectorPerpendicular = vectorPerpendicular.Negate();
            }
            return vectorPerpendicular;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Convert IList to List.
        /// </summary>
        public static List<T> ConvertToListOf<T>(IList iList)
        {
            #region
            List<T> result = new List<T>();
            foreach (T value in iList)
                result.Add(value);

            return result;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Lấy UniqueId ko chứa dấu gạch ngang
        /// </summary> 
        public static string GetElementUniqueId(Element element)
        {
            string uniqueId = element.UniqueId.ToLower();
            uniqueId = uniqueId.Replace("-", "");
            return uniqueId;
        }

        //==================================================================================
        /// <summary>
        /// Khôi phục chuỗi UniqueId chứa dấu gạch ngang
        /// </summary> 
        public static string RestoreUniqueId(string uniqueIdWithoutHyphens)
        {
            if (uniqueIdWithoutHyphens.Length != 40)
                //throw new ArgumentException("Invalid input length. Must be 40 characters.");
                return "";

            return uniqueIdWithoutHyphens.Insert(8, "-")
                                            .Insert(13, "-")
                                            .Insert(18, "-")
                                            .Insert(23, "-")
                                            .Insert(36, "-");
        }


        //=================================================================================================================
        // TESTING CODE
        //==================================================================================
        /// <summary>
        /// Vẽ Detail Line trên view hiện tại từ 2 điểm
        /// </summary>
        public static DetailCurve DrawDetailLineOnViewPlane(Document doc, XYZ startPoint, XYZ endPoint)
        {
            #region
            bool autoTransaction = false;
            Transaction trans = new Transaction(doc, "Draw Detail Line");
            if (!doc.IsModifiable)
            {
                trans.Start();
                autoTransaction = true;
            }

            // Flatten các điểm xuống view plane (giống như trong hàm mẫu)
            XYZ flattenStart = GeometryUtils.FlattenXYZOnViewPlane(doc, startPoint);
            XYZ flattenEnd = GeometryUtils.FlattenXYZOnViewPlane(doc, endPoint);

            // Tạo Curve geometry
            Curve curveGeometry = Line.CreateBound(flattenStart, flattenEnd);

            // Tạo DetailCurve
            DetailCurve detailLine = doc.Create.NewDetailCurve(doc.ActiveView, curveGeometry);

            // Tùy chỉnh hiển thị
            GraphicsStyle gs = detailLine.LineStyle as GraphicsStyle;
            gs.GraphicsStyleCategory.SetLineWeight(7, GraphicsStyleType.Projection);
            gs.GraphicsStyleCategory.LineColor = new Autodesk.Revit.DB.Color(250, 0, 255);

            if (autoTransaction) trans.Commit();
            return detailLine;
            #endregion
        }

        //public static DetailCurve DrawDetailLineOnViewPlaneAtPoint(Document doc, XYZ startPoint, XYZ endPoint)
        //{
        //    #region
        //    bool autoTransaction = false;
        //    Transaction trans = new Transaction(doc, "Set LeaderElbow Position");
        //    if (!doc.IsModifiable)
        //    {
        //        trans.Start();
        //        autoTransaction = true;
        //    }
        //    XYZ flatten_StartPoint = FlattenXYZOnViewPlane(doc, startPoint);
        //    XYZ flatten_EndPoint = FlattenXYZOnViewPlane(doc, endPoint);
        //    Line line = Line.CreateBound(flatten_StartPoint, flatten_EndPoint);
        //    DetailCurve curve = doc.Create.NewDetailCurve(doc.ActiveView, line);

        //    GraphicsStyle gs = curve.LineStyle as GraphicsStyle;
        //    gs.GraphicsStyleCategory.SetLineWeight(7, GraphicsStyleType.Projection);
        //    gs.GraphicsStyleCategory.LineColor = new Autodesk.Revit.DB.Color(250, 0, 255);

        //    if (autoTransaction) trans.Commit();

        //    return curve;
        //    #endregion
        //}

        //==================================================================================
        /// <summary>
        /// Vẽ đường tròn 2D tại tọa độ chỉ định
        /// </summary>
        public static DetailCurve DrawDetailCircleOnViewPlane(Document doc, XYZ xYZ, double radius)
        {
            #region
            bool autoTransaction = false;
            Transaction trans = new Transaction(doc, "Set LeaderElbow Position");
            if (!doc.IsModifiable)
            {
                trans.Start();
                autoTransaction = true;
            }

            XYZ centerPoint = FlattenXYZOnViewPlane(doc, xYZ);
            Plane temp_plane = GeometryUtils.GetPlaneOfVew(doc.ActiveView);
            Curve circle_Curve = Arc.Create(centerPoint, radius, 0, Math.PI * 2, temp_plane.XVec, temp_plane.YVec);
            DetailCurve curve = doc.Create.NewDetailCurve(doc.ActiveView, circle_Curve);

            GraphicsStyle gs = curve.LineStyle as GraphicsStyle;
            gs.GraphicsStyleCategory.SetLineWeight(7, GraphicsStyleType.Projection);
            gs.GraphicsStyleCategory.LineColor = new Autodesk.Revit.DB.Color(250, 0, 255);

            if (autoTransaction) trans.Commit();
            return curve;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Vẽ Detail Arc trên view hiện tại từ 3 điểm
        /// </summary>
        public static DetailCurve DrawDetailArcOnViewPlane(Document doc, XYZ startPoint, XYZ endPoint, XYZ pointOnArc)
        {
            #region
            bool autoTransaction = false;
            Transaction trans = new Transaction(doc, "Draw Detail Arc");
            if (!doc.IsModifiable)
            {
                trans.Start();
                autoTransaction = true;
            }

            // Flatten các điểm xuống view plane (giống như trong hàm mẫu)
            XYZ flattenStart = FlattenXYZOnViewPlane(doc, startPoint);
            XYZ flattenEnd = FlattenXYZOnViewPlane(doc, endPoint);
            XYZ flattenPoint = FlattenXYZOnViewPlane(doc, pointOnArc);

            // Tạo Arc geometry
            Arc arcGeometry = Arc.Create(flattenStart, flattenEnd, flattenPoint);

            // Tạo DetailCurve
            DetailCurve detailArc = doc.Create.NewDetailCurve(doc.ActiveView, arcGeometry);

            // Tùy chỉnh hiển thị
            GraphicsStyle gs = detailArc.LineStyle as GraphicsStyle;
            gs.GraphicsStyleCategory.SetLineWeight(7, GraphicsStyleType.Projection);
            gs.GraphicsStyleCategory.LineColor = new Autodesk.Revit.DB.Color(250, 0, 255);

            if (autoTransaction) trans.Commit();
            return detailArc;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Vẽ Model Line trong không gian 3D của Revit. 
        /// Khác với Detail Line chỉ tồn tại trong view, Model Line sẽ hiển thị ở tất cả view có thể nhìn thấy.
        /// </summary>
        public static ModelLine DrawModelLineAtPoint(Document doc, XYZ startPoint, XYZ endPoint)
        {
            #region
            bool autoTransaction = false;
            Transaction trans = new Transaction(doc, "Draw Model Line");
            if (!doc.IsModifiable)
            {
                trans.Start();
                autoTransaction = true;
            }

            // Tạo đường thẳng geometry từ 2 điểm
            Line geomLine = Line.CreateBound(startPoint, endPoint);

            // Tạo mặt phẳng sketch - cần thiết cho Model Line
            // Sử dụng vector pháp tuyến mặc định là XY plane (Z lên trên)
            XYZ origin = startPoint;
            XYZ normal = XYZ.BasisZ;  // Vector Z làm pháp tuyến
            Plane geomPlane = Plane.CreateByNormalAndOrigin(normal, origin);

            // Tạo sketch plane từ geometric plane
            SketchPlane sketchPlane = SketchPlane.Create(doc, geomPlane);

            // Tạo Model Line sử dụng geometry curve và sketch plane
            ModelLine modelLine = doc.Create.NewModelCurve(geomLine, sketchPlane) as ModelLine;

            // Tùy chỉnh hiển thị (tương tự Detail Line)
            if (modelLine != null)
            {
                GraphicsStyle gs = modelLine.LineStyle as GraphicsStyle;
                if (gs != null)
                {
                    gs.GraphicsStyleCategory.SetLineWeight(7, GraphicsStyleType.Projection);
                    gs.GraphicsStyleCategory.LineColor = new Autodesk.Revit.DB.Color(250, 0, 255);
                }
            }

            if (autoTransaction) trans.Commit();
            return modelLine;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Vẽ Model Line với sketch plane tùy chỉnh theo hướng của đường
        /// </summary>
        public static ModelLine DrawModelLineWithCustomPlane(Document doc, XYZ startPoint, XYZ endPoint, XYZ normalVector = null)
        {
            #region
            bool autoTransaction = false;
            Transaction trans = new Transaction(doc, "Draw Model Line Custom");
            if (!doc.IsModifiable)
            {
                trans.Start();
                autoTransaction = true;
            }

            Line geomLine = Line.CreateBound(startPoint, endPoint);

            // Nếu không có normal vector, tự động tính toán
            if (normalVector == null)
            {
                XYZ lineDirection = (endPoint - startPoint).Normalize();
                // Tìm vector vuông góc với đường thẳng
                normalVector = lineDirection.CrossProduct(XYZ.BasisZ);
                if (normalVector.IsAlmostEqualTo(XYZ.Zero))
                    normalVector = lineDirection.CrossProduct(XYZ.BasisX);
            }

            Plane geomPlane = Plane.CreateByNormalAndOrigin(normalVector, startPoint);
            SketchPlane sketchPlane = SketchPlane.Create(doc, geomPlane);

            ModelLine modelLine = doc.Create.NewModelCurve(geomLine, sketchPlane) as ModelLine;

            if (modelLine != null)
            {
                GraphicsStyle gs = modelLine.LineStyle as GraphicsStyle;
                if (gs != null)
                {
                    gs.GraphicsStyleCategory.SetLineWeight(7, GraphicsStyleType.Projection);
                    gs.GraphicsStyleCategory.LineColor = new Autodesk.Revit.DB.Color(250, 0, 255);
                }
            }

            if (autoTransaction) trans.Commit();
            return modelLine;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Vẽ "polyline" bằng cách tạo nhiều ModelLine nối tiếp nhau
        /// </summary>
        public static List<ModelLine> DrawModelPolylineAsLines(Document doc, IList<XYZ> points)
        {
            #region
            bool autoTransaction = false;
            Transaction trans = new Transaction(doc, "Draw Model Polyline as Lines");
            if (!doc.IsModifiable)
            {
                trans.Start();
                autoTransaction = true;
            }

            List<ModelLine> lines = new List<ModelLine>();

            // Tạo sketch plane
            XYZ normal = XYZ.BasisZ;
            Plane geomPlane = Plane.CreateByNormalAndOrigin(normal, points[0]);
            SketchPlane sketchPlane = SketchPlane.Create(doc, geomPlane);

            // Vẽ từng đoạn line
            for (int i = 0; i < points.Count - 1; i++)
            {
                Line line = Line.CreateBound(points[i], points[i + 1]);
                ModelLine modelLine = doc.Create.NewModelCurve(line, sketchPlane) as ModelLine;

                if (modelLine != null)
                {
                    GraphicsStyle gs = modelLine.LineStyle as GraphicsStyle;
                    if (gs != null)
                    {
                        gs.GraphicsStyleCategory.SetLineWeight(7, GraphicsStyleType.Projection);
                        gs.GraphicsStyleCategory.LineColor = new Autodesk.Revit.DB.Color(250, 0, 255);
                    }
                    lines.Add(modelLine);
                }
            }

            if (autoTransaction) trans.Commit();
            return lines;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Vẽ đường cong qua các điểm bằng NurbSpline
        /// </summary>
        public static ModelCurve DrawModelSplineThruPoints(Document doc, IList<XYZ> points)
        {
            #region
            bool autoTransaction = false;
            Transaction trans = new Transaction(doc, "Draw Model Spline");
            if (!doc.IsModifiable)
            {
                trans.Start();
                autoTransaction = true;
            }

            // Tạo NurbSpline qua các điểm
            NurbSpline spline = (NurbSpline)NurbSpline.CreateCurve((HermiteSpline)points);

            // Tạo sketch plane
            XYZ normal = XYZ.BasisZ;
            Plane geomPlane = Plane.CreateByNormalAndOrigin(normal, points[0]);
            SketchPlane sketchPlane = SketchPlane.Create(doc, geomPlane);

            // Tạo ModelCurve
            ModelCurve modelSpline = doc.Create.NewModelCurve(spline, sketchPlane);

            if (modelSpline != null)
            {
                GraphicsStyle gs = modelSpline.LineStyle as GraphicsStyle;
                if (gs != null)
                {
                    gs.GraphicsStyleCategory.SetLineWeight(7, GraphicsStyleType.Projection);
                    gs.GraphicsStyleCategory.LineColor = new Autodesk.Revit.DB.Color(250, 0, 255);
                }
            }

            if (autoTransaction) trans.Commit();
            return modelSpline;
            #endregion
        }

        //==================================================================================
        /// <summary>
        /// Vẽ Model Arc qua 3 điểm: điểm đầu, điểm cuối, và 1 điểm trên cung
        /// </summary>
        public static ModelArc DrawModelArcByThreePoints(Document doc, XYZ startPoint, XYZ endPoint, XYZ pointOnArc)
        {
            #region
            bool autoTransaction = false;
            Transaction trans = new Transaction(doc, "Draw Model Arc - Three Points");
            if (!doc.IsModifiable)
            {
                trans.Start();
                autoTransaction = true;
            }

            // Tạo Arc geometry từ 3 điểm
            Arc arcGeometry = Arc.Create(startPoint, endPoint, pointOnArc);

            // Tạo sketch plane cho arc
            // Tính vector pháp tuyến từ 3 điểm
            XYZ vec1 = (endPoint - startPoint).Normalize();
            XYZ vec2 = (pointOnArc - startPoint).Normalize();
            XYZ normal = vec1.CrossProduct(vec2).Normalize();

            if (normal.IsAlmostEqualTo(XYZ.Zero))
                normal = XYZ.BasisZ; // Fallback nếu 3 điểm thẳng hàng

            Plane geomPlane = Plane.CreateByNormalAndOrigin(normal, startPoint);
            SketchPlane sketchPlane = SketchPlane.Create(doc, geomPlane);

            // Tạo ModelArc
            ModelArc modelArc = doc.Create.NewModelCurve(arcGeometry, sketchPlane) as ModelArc;

            // Tùy chỉnh hiển thị
            if (modelArc != null)
            {
                GraphicsStyle gs = modelArc.LineStyle as GraphicsStyle;
                if (gs != null)
                {
                    gs.GraphicsStyleCategory.SetLineWeight(7, GraphicsStyleType.Projection);
                    gs.GraphicsStyleCategory.LineColor = new Autodesk.Revit.DB.Color(250, 0, 255);
                }
            }

            if (autoTransaction) trans.Commit();
            return modelArc;
            #endregion
        }
        
        /// <summary>
        /// Vẽ Model Arc từ tâm, bán kính, góc bắt đầu và góc kết thúc
        /// </summary>
        public static ModelArc DrawModelArcByCenterRadius(Document doc, XYZ center, double radius,
            double startAngle, double endAngle, XYZ normalVector = null)
        {
            #region
            bool autoTransaction = false;
            Transaction trans = new Transaction(doc, "Draw Model Arc - Center Radius");
            if (!doc.IsModifiable)
            {
                trans.Start();
                autoTransaction = true;
            }

            // Vector pháp tuyến mặc định là Z
            if (normalVector == null)
                normalVector = XYZ.BasisZ;

            // Tạo các vector X và Y cho mặt phẳng arc
            XYZ xAxis = XYZ.BasisX;
            XYZ yAxis = normalVector.CrossProduct(xAxis).Normalize();

            // Nếu normal = X thì tính lại
            if (yAxis.IsAlmostEqualTo(XYZ.Zero))
            {
                xAxis = XYZ.BasisY;
                yAxis = normalVector.CrossProduct(xAxis).Normalize();
            }

            // Tạo Arc geometry
            Arc arcGeometry = Arc.Create(center, radius, startAngle, endAngle, xAxis, yAxis);

            // Tạo sketch plane
            Plane geomPlane = Plane.CreateByNormalAndOrigin(normalVector, center);
            SketchPlane sketchPlane = SketchPlane.Create(doc, geomPlane);

            // Tạo ModelArc
            ModelArc modelArc = doc.Create.NewModelCurve(arcGeometry, sketchPlane) as ModelArc;

            // Tùy chỉnh hiển thị
            if (modelArc != null)
            {
                GraphicsStyle gs = modelArc.LineStyle as GraphicsStyle;
                if (gs != null)
                {
                    gs.GraphicsStyleCategory.SetLineWeight(7, GraphicsStyleType.Projection);
                    gs.GraphicsStyleCategory.LineColor = new Autodesk.Revit.DB.Color(250, 0, 255);
                }
            }

            if (autoTransaction) trans.Commit();
            return modelArc;
            #endregion
        }

    }
}
