using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace VSolution
{
    public class RebarSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is Rebar) return true; //Nếu đối tượng là Rebar trả về true (cho phép lọt qua) và thoát phương thức
            return false; //Đối tượng không phải Rebar, trả về false (chặn lại)
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return false; // Ở trường hợp này, ta xử lý các đối tượng Revit (Rebar), nên sẽ loại bỏ hoàn toàn các tham chiếu
        }
    }

    public class RebarAndReferenceSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is Rebar) return true; //Nếu đối tượng là Rebar trả về true (cho phép lọt qua) và thoát phương thức
            return false; //Đối tượng không phải Rebar, trả về false (chặn lại)
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return true;
        }
    }

    public class RebarAndFabricSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is Rebar || elem is RebarInSystem || elem is FabricSheet) return true; //Nếu đối tượng là Rebar trả về true (cho phép lọt qua) và thoát phương thức
            return false; //Đối tượng không phải Rebar, trả về false (chặn lại)
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false; // Ở trường hợp này, ta xử lý các đối tượng Revit (Rebar), nên sẽ loại bỏ hoàn toàn các tham chiếu
        }
    }

    public class RebarInGroupSelectionFilter : ISelectionFilter
    {
        public List<ElementId> rebarIds = new List<ElementId>();
        public RebarInGroupSelectionFilter(List<ElementId> ids)
        {
            rebarIds = ids;
        }
        public bool AllowElement(Element elem)
        {
            if (elem is Rebar)
            {
                foreach (ElementId id in rebarIds)
                {
                    if (elem.Id == id)
                    {
                        return true;
                    }
                }
            }
            return false; //Đối tượng không phải Rebar, trả về false (chặn lại)
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return true; // Ở trường hợp này, ta xử lý các đối tượng Revit (Rebar), nên sẽ loại bỏ hoàn toàn các tham chiếu
        }
    }

    /// <summary>
    /// Chỉ cho phép Element input được chọn
    /// </summary>
    public class ElementAllowSelectionFilter : ISelectionFilter
    {
        public Element element = null;
        public ElementAllowSelectionFilter(Element elemInput)
        {
            element = elemInput;
        }
        public bool AllowElement(Element elem)
        {
            if (elem.Id == element.Id) return true;
            else return false;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return true; // Ở trường hợp này, ta xử lý các đối tượng Revit (Rebar), nên sẽ loại bỏ hoàn toàn các tham chiếu
        }
    }

    public class TextNoteSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is TextNote) return true; 
            return false;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }

    public class IndependentTagSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is IndependentTag) return true;
            return false;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }

    public class DetailLineSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is DetailLine) return true;
            return false;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }

    public class ModelLineSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is ModelLine) return true;
            return false;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }

    public class ModelLineAndDetailLineSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is ModelLine || elem is DetailLine) return true;
            return false;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }

    public class ImportInstanceSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            return elem is ImportInstance;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }

    public class FamilyInstanceSelectionFilter : ISelectionFilter
    {
        //public bool AllowElement(Element elem)
        //{
        //    return elem is FamilyInstance;
        //}
        //public bool AllowReference(Reference reference, XYZ position)
        //{
        //    return false;
        //}

        private UIDocument _uidoc;

        public FamilyInstanceSelectionFilter(UIDocument uidoc)
        {
            _uidoc = uidoc;
        }

        public bool AllowElement(Element elem)
        {
            // ✅ Cho phép tất cả element để AllowReference() xử lý chi tiết
            return elem is FamilyInstance;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            // 🔍 Kiểm tra reference có hợp lệ không
            if (reference == null || reference.ElementId == ElementId.InvalidElementId)
                return false;

            // 🚫 Không cho phép reference từ linked element
            if (reference.LinkedElementId != ElementId.InvalidElementId)
                return false;

            try
            {
                // 📄 Lấy element từ document hiện tại
                Element element = _uidoc.Document.GetElement(reference.ElementId);

                if (element == null)
                    return false;

                // 🎯 Kiểm tra có phải FamilyInstance không
                if (!(element is FamilyInstance familyInstance))
                    return false;

                // 📋 Kiểm tra thêm Family có hợp lệ không
                FamilySymbol familySymbol = familyInstance.Symbol;
                if (familySymbol == null)
                    return false;

                Family family = familySymbol.Family;
                if (family == null)
                    return false;

                // ✅ Passed tất cả kiểm tra - cho phép chọn
                return true;
            }
            catch (Exception)
            {
                // 🚨 Có lỗi xảy ra -> không cho phép
                return false;
            }
        }
    }

    public class LinkedFamilyInstanceFilter : ISelectionFilter
    {
        private UIDocument _uidoc;

        public LinkedFamilyInstanceFilter(UIDocument uidoc)
        {
            _uidoc = uidoc;
        }

        public bool AllowElement(Element elem)
        {
            // ✅ Chỉ cho phép RevitLinkInstance (container của linked elements)
            return elem is RevitLinkInstance;
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            // 🔍 Kiểm tra reference có phải từ linked element không
            if (reference == null || reference.LinkedElementId == ElementId.InvalidElementId)
                return false;

            try
            {
                // 📄 Lấy RevitLinkInstance
                Element linkElement = _uidoc.Document.GetElement(reference.ElementId);
                if (!(linkElement is RevitLinkInstance linkInstance))
                    return false;

                // 📋 Lấy linked document
                Document linkedDoc = linkInstance.GetLinkDocument();
                if (linkedDoc == null)
                    return false;

                // 🎯 Lấy element trong linked document
                Element linkedElement = linkedDoc.GetElement(reference.LinkedElementId);

                // ✅ Chỉ cho phép FamilyInstance
                return linkedElement is FamilyInstance;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    public class GroupSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            return elem is Group;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }

    public class RebarTagSelectionFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem)
        {
            if (elem is IndependentTag || elem is MultiReferenceAnnotation) return true;
            return false;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }
    }

}
