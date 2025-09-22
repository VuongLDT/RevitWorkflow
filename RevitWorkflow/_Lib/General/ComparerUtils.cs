using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;
using View = Autodesk.Revit.DB.View;

namespace VSolution
{
    public class ComparerUtils
    {
        /// <summary>
        /// So sánh 2 Points có bằng nhau không
        /// </summary>
        public bool Compare2Points(XYZ Point1, XYZ Point2)
        {
            bool comparison = false;

            // Để nguyên số của Point sẽ so sánh không đúng, cần phải làm tròn ngắn phấn thập phân lại
            bool compare_X = Math.Round(Point1.X, 10) == Math.Round(Point2.X, 10);
            bool compare_Y = Math.Round(Point1.Y, 10) == Math.Round(Point2.Y, 10);
            bool compare_Z = Math.Round(Point1.Z, 10) == Math.Round(Point2.Z, 10);

            if (compare_X && compare_Y && compare_Z)
            {
                comparison = true;
            }
            return comparison;
        }

        /// <summary>
        /// Hàm so sánh 2 Points, được giảm RoundingNumber về 0 để 2 điểm gần sát nhau xem như 1 điểm
        /// </summary>
        /// <param name="Point1"></param>
        /// <param name="Point2"></param>
        /// <returns></returns>
        public bool Compare2Points_Rounding0(XYZ Point1, XYZ Point2)
        {
            #region
            int roundingNumber = 0;
            // Để nguyên số của Point sẽ so sánh không đúng, cần phải làm tròn ngắn phấn thập phân lại
            bool compare_X = Math.Round(Point1.X, roundingNumber) == Math.Round(Point2.X, roundingNumber);
            bool compare_Y = Math.Round(Point1.Y, roundingNumber) == Math.Round(Point2.Y, roundingNumber);
            bool compare_Z = Math.Round(Point1.Z, roundingNumber) == Math.Round(Point2.Z, roundingNumber);

            if (compare_X && compare_Y && compare_Z)
            {
                return true;
            }
            return false;
            #endregion
        }


        /// <summary>
        /// So sánh 2 Curve có trùng nhau không, trùng điểm đầu - điểm cuối - chiều dài.
        /// Trả về True nếu 2 Curves trùng nhau, False nếu ko trùng.
        /// </summary>
        public bool Compare2Curves(Curve curve1, Curve curve2)
        {
            #region
            int roundingNumber = 3;

            XYZ curve1_StartPoint = curve1.GetEndPoint(0);
            XYZ curve1_EndPoint = curve1.GetEndPoint(1);
            XYZ curve2_StartPoint = curve2.GetEndPoint(0);
            XYZ curve2_EndPoint = curve2.GetEndPoint(1);

            double curve1_Length = Math.Round(curve1.Length, roundingNumber);
            double curve2_Length = Math.Round(curve2.Length, roundingNumber);

            int count = 0;
            if (curve1_Length == curve2_Length)
            {
                if (Compare2Points_Rounding0(curve1_StartPoint, curve2_StartPoint))
                {
                    count++;
                    if (Compare2Points_Rounding0(curve1_EndPoint, curve2_EndPoint))
                    {
                        count++;
                    }
                }
                if (Compare2Points_Rounding0(curve1_EndPoint, curve2_StartPoint))
                {
                    count++;
                    if (Compare2Points_Rounding0(curve1_StartPoint, curve2_EndPoint))
                    {
                        count++;
                    }
                }
                if (count == 2)
                {
                    return true;
                }
            }
            return false;
            #endregion
        }

    }
    //===========================================================================
    internal class EqualityComparer : IEqualityComparer<ElementId>,
        IEqualityComparer<Face>, IEqualityComparer<FamilySymbol>,
        IEqualityComparer<ElementType>, IEqualityComparer<ViewType>
    {
        public bool Equals(ElementId firstInstance, ElementId secondInstance)
        {
            return firstInstance == secondInstance;
        }

        public bool Equals(Face face1, Face face2)
        {
            return face1.Area == face1.Area;
        }

        public int GetHashCode(Face obj)
        {
            return 0;
        }

        public int GetHashCode(ElementId obj)
        {
            return 0;
        }

        public int GetHashCode(Element obj)
        {
            return 0;
        }

        public bool Equals(FamilySymbol x, FamilySymbol y)
        {
            if (x == null || y == null) return false;
            return x.Id == y.Id;
        }

        public int GetHashCode(FamilySymbol obj)
        {
            return 0;
        }

        public bool Equals(ElementType x, ElementType y)
        {
            if (x == null || y == null) return false;
            return x.Id == y.Id;
        }

        public int GetHashCode(ElementType obj)
        {
            return 0;
        }

        public bool Equals(ViewType x, ViewType y)
        {
            return x.ToString().Equals(y.ToString());
        }

        public int GetHashCode(ViewType obj)
        {
            return 0;
        }
    }

    //===========================================================================
    internal class ViewComparer : IComparer<View>,
        IComparer<ViewType>
    {
        public int Compare(View x, View y)
        {
            return string.Compare(x.Name, y.Name, StringComparison.Ordinal);
        }

        public int Compare(ViewType x, ViewType y)
        {
            return string.Compare(x.ToString(), y.ToString(), StringComparison.Ordinal);
        }

        //public int Compare(ViewExtension2 x, ViewExtension2 y)
        //{
        //    return string.Compare(x.View.Name, y.View.Name, StringComparison.Ordinal);
        //}
    }

    //===========================================================================
    public class IEqualityComparer : IEqualityComparer<Element>
    {
        // Lo?i bõ 1 trong 2 element trùng nhau n?u k?t qu? c?a hàm này tr? v? true
        public bool Equals(Element x, Element y)
        {
            if (x == null || y == null)
                return false;

            Category firstCategory = x.Category;
            Category secondCategory = y.Category;

            if (firstCategory == null || secondCategory == null)
            {
                return false;
            }

            return x.Category.Name.Equals(y.Category.Name);
        }
        public int GetHashCode(Element obj)
        {
            return 0;
        }
    }


}