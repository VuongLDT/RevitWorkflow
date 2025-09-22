using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using RevitWorkflowTool.Models;

namespace RevitWorkflowTool.Nodes
{
    /// <summary>
    /// Set a parameter by name for one or many elements.
    /// Gán giá trị tham số theo tên cho một hoặc nhiều phần tử.
    /// </summary>
    // PATCHED: không throw exception khi transaction fail, chỉ log và bỏ qua
    public class ElementSetParameterByNameNode : IWorkflowNode
    {
        public string NodeType => "Element.SetParameterByName";
        public string Description => "Set parameter value by name / Gán giá trị theo tên tham số";
        public string Category => "Revit.Elements";
        public bool RequiresTransaction => true;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var element = inputs["element"] as Element;
            var paramName = inputs["parameterName"]?.ToString();
            var value = inputs["value"];

            if (element == null || string.IsNullOrEmpty(paramName)) return null;

            try
            {
                using (Transaction t = new Transaction(doc, "Set Parameter"))
                {
                    t.Start();
                    var param = element.LookupParameter(paramName);
                    if (param != null)
                    {
                        if (param.StorageType == StorageType.String)
                            param.Set(value?.ToString());
                        else if (param.StorageType == StorageType.Integer && int.TryParse(value?.ToString(), out int intVal))
                            param.Set(intVal);
                        else if (param.StorageType == StorageType.Double && double.TryParse(value?.ToString(), out double dblVal))
                            param.Set(dblVal);
                        else if (param.StorageType == StorageType.ElementId && value is ElementId eid)
                            param.Set(eid);
                    }
                    t.Commit();
                }
            }
            catch (Exception ex)
            {
                // Chỉ log, không throw để tránh treo Revit
                System.Diagnostics.Debug.WriteLine($"SetParameter failed: {ex.Message}");
            }

            return element;
        }

        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("element", typeof(Element), "Input element"),
            new NodeParameter("parameterName", typeof(string), "Parameter name"),
            new NodeParameter("value", typeof(object), "Value to set")
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("element", typeof(Element), "Updated element")
        };
    }


    /// <summary>
    /// Get a parameter value by name from an element.
    /// Lấy giá trị tham số theo tên từ một phần tử.
    /// </summary>
    public class ElementGetParameterValueByNameNode : IWorkflowNode
    {
        public string NodeType => "Element.GetParameterValueByName";
        public string Description => "Get parameter value by name / Lấy giá trị tham số theo tên";
        public string Category => "Revit.Elements";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var element = inputs["element"] as Element;
            var parameterName = inputs["parameterName"].ToString();

            if (element == null) return null;

            var param = element.LookupParameter(parameterName);
            if (param == null) return null;

            switch (param.StorageType)
            {
                case StorageType.String:
                    return param.AsString();
                case StorageType.Double:
                    return param.AsDouble();
                case StorageType.Integer:
                    return param.AsInteger();
                case StorageType.ElementId:
                    return param.AsElementId();
                default:
                    return null;
            }
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("element", typeof(Element), "Input element"),
                new NodeParameter("parameterName", typeof(string), "Parameter name")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("value", typeof(object), "Parameter value")
            };
        }
    }

    /// <summary>
    /// List all parameter names of an element.
    /// Liệt kê toàn bộ tên tham số của một phần tử.
    /// </summary>
    public class ElementParametersNode : IWorkflowNode
    {
        public string NodeType => "Element.Parameters";
        public string Description => "Get all parameter names of element / Lấy toàn bộ tên tham số của phần tử";
        public string Category => "Revit.Elements";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var element = inputs["element"] as Element;

            if (element == null) return new List<string>();

            var paramNames = new List<string>();

            foreach (Parameter param in element.Parameters)
            {
                if (!string.IsNullOrEmpty(param.Definition?.Name))
                {
                    paramNames.Add(param.Definition.Name);
                }
            }

            return paramNames;
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("element", typeof(Element), "Input element")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("parameterNames", typeof(List<string>), "Parameter names")
            };
        }
    }

    /// <summary>
    /// Set a parameter by name using a parallel values list (1-1 mapping).
    /// Gán tham số theo tên bằng danh sách giá trị song song (tương ứng 1-1).
    /// </summary>
    public class ElementSetParameterByNameFromListNode : IWorkflowNode
    {
        public string NodeType => "Element.SetParameterByNameFromList";
        public string Description => "Set parameter by name from values list / Gán tham số theo danh sách giá trị";
        public string Category => "Revit.Elements";
        public bool RequiresTransaction => true;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var elementInput = inputs["element"];
            var parameterName = inputs["parameterName"].ToString();
            var valuesInput = inputs["values"] as System.Collections.IList;

            // Gom elements về List<Element>
            var elements = new List<Element>();
            if (elementInput is System.Collections.IList inList)
            {
                foreach (var it in inList) if (it is Element e) elements.Add(e);
            }
            else if (elementInput is Element single)
            {
                elements.Add(single);
            }

            if (elements.Count == 0 || valuesInput == null || valuesInput.Count == 0)
                return new List<Element>(); // không ném lỗi để giống style Dynamo

            int n = Math.Min(elements.Count, valuesInput.Count);
            var okElements = new List<Element>();

            using (var t = new Transaction(doc, $"Set Parameter (List): {parameterName}"))
            {
                t.Start();
                try
                {
                    for (int i = 0; i < n; i++)
                    {
                        var el = elements[i];
                        var val = valuesInput[i];

                        try
                        {
                            if (el == null) continue;
                            var p = el.LookupParameter(parameterName);
                            if (p == null || p.IsReadOnly) continue;

                            switch (p.StorageType)
                            {
                                case StorageType.String:
                                    p.Set(val?.ToString() ?? "");
                                    break;
                                case StorageType.Double:
                                    if (NodeUnitsHelper.TryParseNumberWithUnit(val, out var internalVal2))
                                        p.Set(internalVal2);
                                    else
                                        p.Set(Convert.ToDouble(val));
                                    break;
                                case StorageType.Integer:
                                    p.Set(Convert.ToInt32(val));
                                    break;
                                case StorageType.ElementId:
                                    // Cho phép truyền int hoặc ElementId
                                    if (val is ElementId eid) p.Set(eid);
                                    else p.Set(new ElementId(Convert.ToInt32(val)));
                                    break;
                                default:
                                    // Không hỗ trợ kiểu này -> bỏ qua
                                    continue;
                            }

                            okElements.Add(el);
                        }
                        catch
                        {
                            // Bỏ qua phần tử lỗi — giữ tinh thần "best-effort" kiểu Dynamo
                        }
                    }

                    t.Commit();
                }
                catch (Exception ex)
                {
                    t.RollBack();
                    throw new Exception($"Transaction failed: {ex.Message}");
                }
            }

            // Trả về list Element đã set thành công
            return okElements;
        }

        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("element",       typeof(object),                "Element or list of elements"),
            new NodeParameter("parameterName", typeof(string),                "Parameter name"),
            new NodeParameter("values",        typeof(System.Collections.IList), "Parallel values list")
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            // Đặt tên 'element' hay 'list' đều được — executor biết extract cho cả Element và List<Element>.
            new NodeParameter("element", typeof(object), "Modified element(s)")
        };
    }

    /// <summary>
    /// Get ElementType(s) from element(s).
    /// Lấy đối tượng ElementType từ phần tử.
    /// </summary>
    public class ElementElementTypeNode : IWorkflowNode
    {
        public string NodeType => "Element.ElementType";
        public string Description => "Get ElementType from element(s) / Lấy ElementType từ phần tử";
        public string Category => "Revit.Elements";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var inObj = inputs["element"];
            var outs = new List<ElementType>();
            var cache = new Dictionary<ElementId, ElementType>(new ElementIdComparer());

            void AddFrom(Element e)
            {
                var tid = e?.GetTypeId();
                if (tid == null || tid == ElementId.InvalidElementId) return;
                if (!cache.TryGetValue(tid, out var et))
                {
                    et = doc.GetElement(tid) as ElementType;
                    if (et != null) cache[tid] = et;
                }
                if (et != null) outs.Add(et);
            }

            if (inObj is System.Collections.IList list)
            {
                foreach (var it in list) if (it is Element e) AddFrom(e);
                return outs;
            }
            else if (inObj is Element el)
            {
                AddFrom(el);
                return outs;
            }
            return outs;
        }

        class ElementIdComparer : IEqualityComparer<ElementId>
        {
            public bool Equals(ElementId x, ElementId y) => x?.IntegerValue == y?.IntegerValue;
            public int GetHashCode(ElementId obj) => obj?.IntegerValue.GetHashCode() ?? 0;
        }


        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("element", typeof(object), "Element or list of elements")
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("list", typeof(List<ElementType>), "Element types")
        };
    }

    /// <summary>
    /// Get the name(s) of ElementType(s).
    /// Lấy tên của các ElementType.
    /// </summary>
    public class ElementTypeNameNode : IWorkflowNode
    {
        public string NodeType => "ElementType.Name";
        public string Description => "Get ElementType name(s) / Lấy tên ElementType";
        public string Category => "Revit.Elements";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var inObj = inputs["elementType"];
            var names = new List<string>();

            void AddName(ElementType et)
            {
                if (et != null) names.Add(et.Name ?? "");
            }

            if (inObj is System.Collections.IList list)
            {
                foreach (var it in list) if (it is ElementType et) AddName(et);
                return names;
            }
            else if (inObj is ElementType single)
            {
                AddName(single);
                return names;
            }
            return names;
        }

        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("elementType", typeof(object), "ElementType or list of ElementType")
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("list", typeof(List<string>), "Type names")
        };
    }




    // === Add: Helper đổi đơn vị ===
    static class NodeUnitsHelper
    {
        public static bool TryParseNumberWithUnit(object raw, out double internalVal)
        {
            internalVal = 0;
            if (raw == null) return false;

            var s = raw.ToString().Trim();
            if (string.IsNullOrEmpty(s)) return false;

            string unit = "";
            double num;

            // nhận hậu tố đơn vị đơn giản
            if (s.EndsWith("mm", StringComparison.OrdinalIgnoreCase))
            {
                unit = "mm";
                s = s.Substring(0, s.Length - 2).Trim(); // <— thay s[..^2]
            }
            else if (s.EndsWith("m", StringComparison.OrdinalIgnoreCase))
            {
                unit = "m";
                s = s.Substring(0, s.Length - 1).Trim(); // <— thay s[..^1]
            }

            if (!double.TryParse(s, out num)) return false;

            if (string.IsNullOrEmpty(unit))
            {
                // không có đơn vị -> hiểu là đã ở đơn vị nội bộ (feet)
                internalVal = num;
                return true;
            }

            // Dùng UnitUtils để đổi về đơn vị nội bộ (API Revit: UnitUtils.ConvertToInternalUnits, UnitTypeId.Millimeters/Meters)
            if (unit == "mm")
                internalVal = UnitUtils.ConvertToInternalUnits(num, UnitTypeId.Millimeters);
            else if (unit == "m")
                internalVal = UnitUtils.ConvertToInternalUnits(num, UnitTypeId.Meters);
            else
                return false;

            return true;
        }
    }

}