using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using RevitWorkflowTool.Models;

namespace RevitWorkflowTool.Nodes
{
    /// <summary>
    /// Get the first item from a list.
    /// Lấy phần tử đầu tiên của danh sách.
    /// </summary>
    public class ListFirstItemNode : IWorkflowNode
    {
        public string NodeType => "List.FirstItem";
        public string Description => "First item of list / Phần tử đầu của danh sách";
        public string Category => "List";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var list = inputs["list"] as System.Collections.IList;

            if (list != null && list.Count > 0)
            {
                return list[0];
            }

            return null;
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("list", typeof(System.Collections.IList), "Input list")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("item", typeof(object), "First item")
            };
        }
    }

    /// <summary>
    /// Get the last item from a list.
    /// Lấy phần tử cuối cùng của danh sách.
    /// </summary>
    public class ListLastItemNode : IWorkflowNode
    {
        public string NodeType => "List.LastItem";
        public string Description => "Last item of list / Phần tử cuối của danh sách";
        public string Category => "List";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var list = inputs["list"] as System.Collections.IList;

            if (list != null && list.Count > 0)
            {
                return list[list.Count - 1];
            }

            return null;
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("list", typeof(System.Collections.IList), "Input list")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("item", typeof(object), "Last item")
            };
        }
    }

    /// <summary>
    /// Get an item at a specific index (0-based).
    /// Lấy phần tử theo vị trí chỉ số (bắt đầu từ 0).
    /// </summary>
    public class ListGetItemAtIndexNode : IWorkflowNode
    {
        public string NodeType => "List.GetItemAtIndex";
        public string Description => "Item at index / Phần tử tại vị trí chỉ số";
        public string Category => "List";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var list = inputs["list"] as System.Collections.IList;
            var index = Convert.ToInt32(inputs["index"]);

            if (list != null && index >= 0 && index < list.Count)
            {
                return list[index];
            }

            return null;
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("list", typeof(System.Collections.IList), "Input list"),
                new NodeParameter("index", typeof(int), "Index (0-based)")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("item", typeof(object), "Item at index")
            };
        }
    }

    /// <summary>
    /// Take the first N items from a list.
    /// Lấy N phần tử đầu tiên của danh sách.
    /// </summary>
    public class ListTakeNode : IWorkflowNode
    {
        public string NodeType => "List.Take";
        public string Description => "Take first N items / Lấy N phần tử đầu";
        public string Category => "List";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var list = inputs["list"] as System.Collections.IList;
            var amount = Convert.ToInt32(inputs["amount"]);

            if (list == null) return new List<object>();

            var result = new List<object>();
            int takeCount = Math.Min(amount, list.Count);

            for (int i = 0; i < takeCount; i++)
            {
                result.Add(list[i]);
            }

            return result;
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("list", typeof(System.Collections.IList), "Input list"),
                new NodeParameter("amount", typeof(int), "Number of items to take")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("list", typeof(List<object>), "First N items")
            };
        }
    }

    /// <summary>
    /// Count the number of items in a list.
    /// Đếm số lượng phần tử trong danh sách.
    /// </summary>
    public class ListCountNode : IWorkflowNode
    {
        public string NodeType => "List.Count";
        public string Description => "Count items in list / Đếm phần tử trong danh sách";
        public string Category => "List";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var list = inputs["list"] as System.Collections.IList;
            return list?.Count ?? 0;
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("list", typeof(System.Collections.IList), "Input list")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("count", typeof(int), "Number of items")
            };
        }
    }

    /// <summary>
    /// Create a numeric sequence (start, step, count).
    /// Tạo dãy số theo điểm đầu, bước nhảy, và số lượng.
    /// </summary>
    public class ListSequenceNode : IWorkflowNode
    {
        public string NodeType => "List.Sequence";
        public string Description => "Create numeric sequence / Tạo dãy số";
        public string Category => "List";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            // Đầu vào: start, step, count
            var start = Convert.ToDouble(inputs["start"]);
            var step = Convert.ToDouble(inputs["step"]);
            var count = Convert.ToInt32(inputs["count"]);

            var result = new List<object>();
            if (count <= 0) return result;

            double cur = start;
            for (int i = 0; i < count; i++)
            {
                // Trả về object để giữ tương thích kiểu (Executor extract theo 'list')
                result.Add(cur);
                cur += step;
            }
            return result;
        }

        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("start", typeof(double), "First value"),
            new NodeParameter("step",  typeof(double), "Increment"),
            new NodeParameter("count", typeof(int),    "Number of items")
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("list", typeof(List<object>), "Generated sequence")
        };
    }





}