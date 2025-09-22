using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace RevitWorkflowTool.Models
{
    public class WorkflowDefinition
    {
        public WorkflowInfo WorkflowInfo { get; set; }
        public List<WorkflowNode> Nodes { get; set; }
        public ExecutionInfo ExecutionInfo { get; set; }

        public WorkflowDefinition()
        {
            Nodes = new List<WorkflowNode>();
        }
    }

    public class WorkflowInfo
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Author { get; set; }
        public string CreatedDate { get; set; }
        public string Version { get; set; }
    }

    public class WorkflowNode
    {
        public string Id { get; set; }
        public string Type { get; set; }
        public string Label { get; set; }
        public Dictionary<string, object> Parameters { get; set; }
        public NodePosition Position { get; set; }

        public WorkflowNode()
        {
            Parameters = new Dictionary<string, object>();
        }
    }

    public class NodePosition
    {
        public int X { get; set; }
        public int Y { get; set; }
    }

    public class ExecutionInfo
    {
        public bool ContinueOnError { get; set; } = false; // chạy tiếp khi 1 node lỗi
        public string Locale { get; set; } = "vi-VN";      // chuẩn bị cho song ngữ UI
        public string Notes { get; set; }                  // ghi chú tuỳ ý
    }

    public class WorkflowResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string ErrorMessage { get; set; }
        public int ProcessedCount { get; set; }
        public long ExecutionTime { get; set; }
    }
}