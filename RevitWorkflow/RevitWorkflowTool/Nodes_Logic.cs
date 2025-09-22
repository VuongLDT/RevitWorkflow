using System;
using System.Collections.Generic;
using RevitWorkflowTool.Models;
using Autodesk.Revit.DB;

namespace RevitWorkflowTool.Nodes
{
    /// <summary>
    /// Return trueCase if test is true; otherwise falseCase.
    /// Trả về giá trị trueCase nếu điều kiện đúng; ngược lại trả về falseCase.
    /// </summary>
    public class IfNode : IWorkflowNode
    {
        public string NodeType => "Logic.If";
        public string Description => "Conditional if-then-else / Điều kiện nếu–thì–không thì";
        public string Category => "Logic";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var test = Convert.ToBoolean(inputs["test"]);
            var trueCase = inputs["true"];
            var falseCase = inputs["false"];

            return test ? trueCase : falseCase;
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("test", typeof(bool), "Test condition"),
                new NodeParameter("true", typeof(object), "Value if true"),
                new NodeParameter("false", typeof(object), "Value if false")
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("result", typeof(object), "Result value")
            };
        }
    }





}
