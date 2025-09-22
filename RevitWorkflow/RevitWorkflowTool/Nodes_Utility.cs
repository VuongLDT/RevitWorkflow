using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using RevitWorkflowTool.Models;

namespace RevitWorkflowTool.Nodes
{
    /// <summary>
    /// Kiểm tra chuỗi có bắt đầu bằng prefix hay không (hỗ trợ list).
    /// </summary>
    public class StringStartsWithNode : IWorkflowNode
    {
        public string NodeType => "String.StartsWith";
        public string Description => "Check if string(s) start with prefix / Kiểm tra chuỗi bắt đầu bằng prefix";
        public string Category => "String";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var textIn = inputs["text"];
            var prefix = inputs["prefix"]?.ToString() ?? "";
            bool ignoreCase = inputs.ContainsKey("ignoreCase") && Convert.ToBoolean(inputs["ignoreCase"]);

            StringComparison comp = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

            if (textIn is IList list)
            {
                var result = new List<bool>();
                foreach (var it in list)
                {
                    var s = it?.ToString() ?? "";
                    result.Add(s.StartsWith(prefix, comp));
                }
                return result;
            }
            else
            {
                var s = textIn?.ToString() ?? "";
                return s.StartsWith(prefix, comp);
            }
        }

        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("text", typeof(object), "String or list of strings"),
            new NodeParameter("prefix", typeof(string), "Prefix to check"),
            new NodeParameter("ignoreCase", typeof(bool), "Ignore case (default false)", false)
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("result", typeof(object), "Bool or list of bool")
        };
    }

    /// <summary>
    /// Chuyển đổi chuỗi (hoặc list chuỗi) thành số nguyên.
    /// </summary>
    public class StringToNumberNode : IWorkflowNode
    {
        public string NodeType => "String.ToNumber";
        public string Description => "Convert string(s) to integer(s) / Chuyển chuỗi thành số";
        public string Category => "String";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var input = inputs["text"];
            if (input is IList list)
            {
                var result = new List<int>();
                foreach (var it in list)
                {
                    if (int.TryParse(it?.ToString(), out var num)) result.Add(num);
                    else result.Add(0);
                }
                return result;
            }
            else
            {
                if (int.TryParse(input?.ToString(), out var num)) return num;
                return 0;
            }
        }

        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("text", typeof(object), "String or list of strings")
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("number", typeof(object), "Int or list of int")
        };
    }

    /// <summary>
    /// Lấy giá trị nhiều parameter theo danh sách tên (song song).
    /// </summary>
    public class ElementGetParametersByNamesNode : IWorkflowNode
    {
        public string NodeType => "Element.GetParametersByNames";
        public string Description => "Get parameter values by list of names / Lấy nhiều tham số theo danh sách tên";
        public string Category => "Revit.Elements";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var element = inputs["element"] as Element;
            var names = inputs["parameterNames"] as IList;

            if (element == null || names == null) return new List<object>();

            var values = new List<object>();
            foreach (var nameObj in names)
            {
                var paramName = nameObj?.ToString();
                if (string.IsNullOrEmpty(paramName)) { values.Add(null); continue; }

                var param = element.LookupParameter(paramName);
                if (param == null) { values.Add(null); continue; }

                switch (param.StorageType)
                {
                    case StorageType.String:
                        values.Add(param.AsString());
                        break;
                    case StorageType.Double:
                        values.Add(param.AsDouble());
                        break;
                    case StorageType.Integer:
                        values.Add(param.AsInteger());
                        break;
                    case StorageType.ElementId:
                        values.Add(param.AsElementId());
                        break;
                    default:
                        values.Add(null);
                        break;
                }
            }
            return values;
        }

        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("element", typeof(Element), "Input element"),
            new NodeParameter("parameterNames", typeof(IList), "List of parameter names")
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("values", typeof(List<object>), "List of parameter values")
        };
    }

    /// <summary>
    /// Tìm giá trị lớn nhất trong danh sách và trả về cả index.
    /// </summary>
    public class ListMaxWithIndexNode : IWorkflowNode
    {
        public string NodeType => "List.MaxWithIndex";
        public string Description => "Find max value in list with index / Tìm giá trị lớn nhất kèm vị trí";
        public string Category => "List";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var list = inputs["list"] as IList;
            if (list == null || list.Count == 0)
            {
                return new Dictionary<string, object>
                {
                    { "value", 0.0 },
                    { "index", -1 }
                };
            }

            int maxIndex = -1;
            double maxValue = double.MinValue;

            for (int i = 0; i < list.Count; i++)
            {
                if (double.TryParse(list[i]?.ToString(), out double num))
                {
                    if (num > maxValue)
                    {
                        maxValue = num;
                        maxIndex = i;
                    }
                }
            }

            // Nếu không parse được gì, trả mặc định
            if (maxIndex == -1)
            {
                return new Dictionary<string, object>
                {
                    { "value", 0.0 },
                    { "index", -1 }
                };
            }

            return new Dictionary<string, object>
            {
                { "value", maxValue },
                { "index", maxIndex }
            };
        }


        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("list", typeof(IList), "Input list of numbers")
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("value", typeof(double), "Maximum value"),
            new NodeParameter("index", typeof(int), "Index of maximum value")
        };
    }
}
