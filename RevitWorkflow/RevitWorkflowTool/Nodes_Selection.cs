using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;
using Autodesk.Revit.UI;
using RevitWorkflowTool.Models;

namespace RevitWorkflowTool.Nodes
{
    /// <summary>
    /// Get current selection
    /// Lấy các phần tử đang được chọn trong Revit
    /// </summary>
    public class CurrentSelectionNode : IWorkflowNode
    {
        public string NodeType => "Selection.CurrentSelection";
        public string Description => "Get current selection / Lấy selection hiện tại";
        public string Category => "Selection";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            try
            {
                var uiApp = new UIApplication(doc.Application);
                var uiDoc = uiApp.ActiveUIDocument;
                var outs = new List<Element>();

                if (uiDoc == null) return outs;

                var ids = uiDoc.Selection.GetElementIds();
                if (ids == null || ids.Count == 0) return outs;

                foreach (var id in ids)
                {
                    var e = doc.GetElement(id);
                    if (e != null) outs.Add(e);
                }
                return outs;
            }
            catch
            {
                return new List<Element>();
            }
        }

        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>();

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("elements", typeof(List<Element>), "Currently selected elements")
        };
    }

    /// <summary>
    /// Select a single element from the active model.
    /// Chọn một phần tử duy nhất trong mô hình đang mở.
    /// </summary>
    public class SelectModelElementNode : IWorkflowNode
    {
        public string NodeType => "Selection.SelectModelElement";
        public string Description => "Select one element from the model / Chọn một phần tử từ mô hình";
        public string Category => "Selection";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            try
            {
                var uiApp = new UIApplication(doc.Application);
                var uiDoc = uiApp.ActiveUIDocument;

                if (uiDoc == null)
                    throw new Exception("No active UI document");

                var selectedRef = uiDoc.Selection.PickObject(
                    ObjectType.Element,
                    "Select an element:");

                return doc.GetElement(selectedRef);
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return null;
            }
            catch (Exception ex)
            {
                throw new Exception($"Selection failed: {ex.Message}");
            }
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>();
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("element", typeof(Element), "Selected element")
            };
        }
    }

    /// <summary>
    /// Select multiple elements from the active model.
    /// Chọn nhiều phần tử trong mô hình đang mở.
    /// </summary>
    public class SelectModelElementsNode : IWorkflowNode
    {
        public string NodeType => "Selection.SelectModelElements";
        public string Description => "Select multiple elements from the model / Chọn nhiều phần tử từ mô hình";
        public string Category => "Selection";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            try
            {
                var uiApp = new UIApplication(doc.Application);
                var uiDoc = uiApp.ActiveUIDocument;

                if (uiDoc == null)
                    throw new Exception("No active UI document");

                var selectedRefs = uiDoc.Selection.PickObjects(
                    ObjectType.Element,
                    "Select elements (ESC to finish):");

                var selectedElements = new List<Element>();
                foreach (var reference in selectedRefs)
                {
                    var element = doc.GetElement(reference);
                    if (element != null)
                        selectedElements.Add(element);
                }

                return selectedElements;
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return new List<Element>();
            }
            catch (Exception ex)
            {
                throw new Exception($"Selection failed: {ex.Message}");
            }
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>();
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("elements", typeof(List<Element>), "Selected elements")
            };
        }
    }

    /// <summary>
    /// Select elements by a specified category.
    /// Chọn các phần tử theo danh mục chỉ định.
    /// </summary>
    public class SelectModelElementsByCategoryNode : IWorkflowNode
    {
        public string NodeType => "Selection.SelectElementsByCategory";
        public string Description => "Select elements by category / Chọn phần tử theo danh mục";
        public string Category => "Selection";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            try
            {
                var uiApp = new UIApplication(doc.Application);
                var uiDoc = uiApp.ActiveUIDocument;

                if (uiDoc == null)
                    throw new Exception("No active UI document");

                var categoryName = inputs["category"].ToString();

                // Create category filter
                ISelectionFilter filter = null;
                if (CategoryHelper.TryParse(categoryName, out var category))
                {
                    filter = new CategorySelectionFilter(category);
                }

                var selectedRefs = uiDoc.Selection.PickObjects(
                    ObjectType.Element,
                    filter,
                    $"Select {categoryName} elements (ESC to finish):");

                var selectedElements = new List<Element>();
                foreach (var reference in selectedRefs)
                {
                    var element = doc.GetElement(reference);
                    if (element != null)
                        selectedElements.Add(element);
                }

                return selectedElements;
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return new List<Element>();
            }
            catch (Exception ex)
            {
                throw new Exception($"Selection failed: {ex.Message}");
            }
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("category", typeof(string), "Category name (e.g., OST_Walls)")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("elements", typeof(List<Element>), "Selected elements")
            };
        }
    }

    /// <summary>
    /// Get all elements of a category in the active view.
    /// Lấy toàn bộ phần tử thuộc danh mục trong khung nhìn hiện tại.
    /// </summary>
    public class AllElementsOfCategoryInViewNode : IWorkflowNode
    {
        public string NodeType => "Selection.AllElementsOfCategoryInView";
        public string Description => "All elements of category in active view / Tất cả phần tử của danh mục trong khung nhìn hiện tại";
        public string Category => "Selection";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var categoryName = inputs["category"].ToString();

            if (CategoryHelper.TryParse(categoryName, out var category))
            {
                var activeView = doc.ActiveView;
                var collector = new FilteredElementCollector(doc, activeView.Id);
                var elements = collector.OfCategory(category)
                                       .WhereElementIsNotElementType()
                                       .ToList();
                return elements;
            }

            return new List<Element>();
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("category", typeof(string), "Category name (e.g., OST_Walls)")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("elements", typeof(List<Element>), "Elements in view")
            };
        }
    }

    /// <summary>
    /// Get all elements of a specified category in the document.
    /// Lấy toàn bộ phần tử của danh mục trong tài liệu.
    /// </summary>
    public class AllElementsOfCategoryNode : IWorkflowNode
    {
        public string NodeType => "Selection.AllElementsOfCategory";
        public string Description => "All elements of category in document / Tất cả phần tử của danh mục trong tài liệu";
        public string Category => "Selection";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var categoryName = inputs["category"].ToString();

            if (CategoryHelper.TryParse(categoryName, out var category))
            {
                var collector = new FilteredElementCollector(doc);
                var elements = collector.OfCategory(category)
                                       .WhereElementIsNotElementType()
                                       .ToList();

                return elements;
            }

            return new List<Element>();
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("category", typeof(string), "Category name (e.g., OST_Walls)")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("elements", typeof(List<Element>), "List of elements")
            };
        }
    }





    /// <summary>
    /// Selection filter by category.
    /// Bộ lọc lựa chọn theo danh mục.
    /// </summary>
    public class CategorySelectionFilter : ISelectionFilter
    {
        private BuiltInCategory _category;
        public CategorySelectionFilter(BuiltInCategory category)
        {
            _category = category;
        }
        public bool AllowElement(Element elem)
        {
            return elem.Category != null && elem.Category.Id.IntegerValue == (int)_category;
        }
        public bool AllowReference(Reference reference, XYZ position)
        {
            return true;
        }
    }

    // === Add: Helper map danh mục ===
    static class CategoryHelper
    {
        static readonly System.Collections.Generic.Dictionary<string, Autodesk.Revit.DB.BuiltInCategory> Map =
            new System.Collections.Generic.Dictionary<string, Autodesk.Revit.DB.BuiltInCategory>(StringComparer.OrdinalIgnoreCase)
            {
            { "Walls", Autodesk.Revit.DB.BuiltInCategory.OST_Walls },
            { "Tường", Autodesk.Revit.DB.BuiltInCategory.OST_Walls },
            { "OST_Walls", Autodesk.Revit.DB.BuiltInCategory.OST_Walls },

            { "Doors", Autodesk.Revit.DB.BuiltInCategory.OST_Doors },
            { "Cửa", Autodesk.Revit.DB.BuiltInCategory.OST_Doors },
            { "OST_Doors", Autodesk.Revit.DB.BuiltInCategory.OST_Doors },

                // ... mày thêm dần tuỳ nhu cầu
            };

        public static bool TryParse(string input, out Autodesk.Revit.DB.BuiltInCategory bic)
        {
            if (!string.IsNullOrWhiteSpace(input) && Map.TryGetValue(input.Trim(), out bic))
                return true;

            // fallback Enum chuẩn
            return System.Enum.TryParse(input, out bic);
        }
    }
}