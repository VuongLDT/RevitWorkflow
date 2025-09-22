using System;
using System.Collections.Generic;
using RevitWorkflowTool.Models;
using Autodesk.Revit.DB;

namespace RevitWorkflowTool.Nodes
{
    /// <summary>
    /// Add two numbers together.
    /// Cộng hai số với nhau.
    /// </summary>
    public class MathAddNode : IWorkflowNode
    {
        public string NodeType => "Math.Add";
        public string Description => "Add two numbers / Cộng hai số";
        public string Category => "Math";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var a = Convert.ToDouble(inputs["a"]);
            var b = Convert.ToDouble(inputs["b"]);
            return a + b;
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("a", typeof(double), "First number"),
                new NodeParameter("b", typeof(double), "Second number")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("sum", typeof(double), "Sum result")
            };
        }
    }





}
