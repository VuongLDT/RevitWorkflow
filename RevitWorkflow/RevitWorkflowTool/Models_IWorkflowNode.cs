using System;
using System.Collections.Generic;
using Autodesk.Revit.DB;

namespace RevitWorkflowTool.Models
{
    public interface IWorkflowNode
    {
        string NodeType { get; }
        string Description { get; }
        string Category { get; }
        bool RequiresTransaction { get; }

        object Execute(Dictionary<string, object> inputs, Document doc);
        List<NodeParameter> GetInputParameters();
        List<NodeParameter> GetOutputParameters();
    }

    public class NodeParameter
    {
        public string Name { get; set; }
        public Type DataType { get; set; }
        public string Description { get; set; }
        public bool IsRequired { get; set; }

        public NodeParameter(string name, Type dataType, string description, bool isRequired = true)
        {
            Name = name;
            DataType = dataType;
            Description = description;
            IsRequired = isRequired;
        }
    }

    public class NodeMetadata
    {
        public string NodeType { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public bool RequiresTransaction { get; set; }
        public List<NodeParameter> InputParameters { get; set; }
        public List<NodeParameter> OutputParameters { get; set; }

        public NodeMetadata()
        {
            InputParameters = new List<NodeParameter>();
            OutputParameters = new List<NodeParameter>();
        }
    }
}