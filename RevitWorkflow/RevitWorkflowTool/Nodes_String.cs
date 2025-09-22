using System;
using System.Collections.Generic;
using RevitWorkflowTool.Models;
using Autodesk.Revit.DB;

namespace RevitWorkflowTool.Nodes
{
    /// <summary>
    /// Concatenate two strings into one.
    /// Nối hai chuỗi thành một chuỗi.
    /// </summary>
    public class StringConcatenateNode : IWorkflowNode
    {
        public string NodeType => "String.Concat";
        public string Description => "Concatenate two strings / Nối hai chuỗi";
        public string Category => "String";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var str1 = inputs["string1"]?.ToString() ?? "";
            var str2 = inputs["string2"]?.ToString() ?? "";
            return str1 + str2;
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("string1", typeof(string), "First string"),
                new NodeParameter("string2", typeof(string), "Second string")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("result", typeof(string), "Concatenated string")
            };
        }
    }

    /// <summary>
    /// Check whether text contains a substring (optional ignore case).
    /// Kiểm tra chuỗi có chứa đoạn con (tuỳ chọn không phân biệt hoa/thường).
    /// </summary>
    public class StringContainsNode : IWorkflowNode
    {
        public string NodeType => "String.Contains";
        public string Description => "Contains substring (with ignore case option) / Kiểm tra chứa chuỗi con (có tuỳ chọn bỏ qua hoa/thường)";
        public string Category => "String";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var textIn = inputs["text"];
            var sub = (inputs["substring"]?.ToString() ?? "");
            var ignoreCase = inputs.ContainsKey("ignoreCase") && Convert.ToBoolean(inputs["ignoreCase"]);
            var comp = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

            if (textIn is System.Collections.IList list)
            {
                var result = new List<bool>();
                foreach (var it in list)
                {
                    var s = it?.ToString() ?? "";
                    result.Add(s.IndexOf(sub, comp) >= 0);
                }
                return result;
            }
            else
            {
                var s = textIn?.ToString() ?? "";
                return s.IndexOf(sub, comp) >= 0;
            }
        }

        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("text", typeof(object), "String or list of strings"),
            new NodeParameter("substring", typeof(string), "Substring to find"),
            new NodeParameter("ignoreCase", typeof(bool), "Case-insensitive (default false)", false)
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("result", typeof(object), "Bool or list of bool")
        };
    }

    /// <summary>
    /// Replace substring in a string.
    /// Thay thế chuỗi con trong chuỗi.
    /// </summary>
    public class StringReplaceNode : IWorkflowNode
    {
        public string NodeType => "String.Replace";
        public string Description => "Replace substring / Thay thế chuỗi con";
        public string Category => "String";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var text = inputs["text"]?.ToString() ?? "";
            var oldValue = inputs["oldValue"]?.ToString() ?? "";
            var newValue = inputs.ContainsKey("newValue") ? inputs["newValue"]?.ToString() ?? "" : "";
            return text.Replace(oldValue, newValue);
        }

        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("text", typeof(string), "Input string"),
            new NodeParameter("oldValue", typeof(string), "Old substring"),
            new NodeParameter("newValue", typeof(string), "New substring", false)
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("result", typeof(string), "Replaced string")
        };
    }



}
