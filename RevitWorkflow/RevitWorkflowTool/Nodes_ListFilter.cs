using System;
using System.Collections.Generic;
using RevitWorkflowTool.Models;
using Autodesk.Revit.DB;

namespace RevitWorkflowTool.Nodes
{
    /// <summary>
    /// Filter a list using a parallel boolean mask.
    /// Lọc danh sách dựa trên mặt nạ kiểu boolean song song.
    /// </summary>
    public class ListFilterByBoolMaskNode : IWorkflowNode
    {
        public string NodeType => "List.FilterByBoolMask";
        public string Description => "Filter list by boolean mask / Lọc danh sách theo mặt nạ boolean";
        public string Category => "List";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var list = inputs["list"] as System.Collections.IList;
            var mask = inputs["mask"] as System.Collections.IList;

            var result = new List<object>();
            if (list == null || mask == null) return result;

            int n = Math.Min(list.Count, mask.Count);
            for (int i = 0; i < n; i++)
            {
                bool keep = false;
                var m = mask[i];
                if (m is bool b) keep = b;
                else if (bool.TryParse(m?.ToString() ?? "false", out var bp)) keep = bp;

                if (keep) result.Add(list[i]);
            }
            return result;
        }

        public List<NodeParameter> GetInputParameters() => new List<NodeParameter>
        {
            new NodeParameter("list", typeof(System.Collections.IList), "Input list"),
            new NodeParameter("mask", typeof(System.Collections.IList), "Boolean mask (same length)")
        };

        public List<NodeParameter> GetOutputParameters() => new List<NodeParameter>
        {
            new NodeParameter("list", typeof(List<object>), "Filtered list")
        };
    }





}
