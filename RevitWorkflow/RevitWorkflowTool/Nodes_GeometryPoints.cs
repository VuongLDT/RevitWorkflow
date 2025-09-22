using System;
using System.Collections.Generic;
using RevitWorkflowTool.Models;
using Autodesk.Revit.DB;

namespace RevitWorkflowTool.Nodes
{
    /// <summary>
    /// Create a point from X, Y, Z coordinates.
    /// Tạo điểm từ toạ độ X, Y, Z.
    /// </summary>
    public class PointByCoordinatesNode : IWorkflowNode
    {
        public string NodeType => "Point.ByCoordinates";
        public string Description => "Create point by coordinates / Tạo điểm từ toạ độ";
        public string Category => "Geometry.Points";
        public bool RequiresTransaction => false;

        public object Execute(Dictionary<string, object> inputs, Document doc)
        {
            var x = Convert.ToDouble(inputs["x"]);
            var y = Convert.ToDouble(inputs["y"]);
            var z = inputs.ContainsKey("z") ? Convert.ToDouble(inputs["z"]) : 0.0;

            var point = new XYZ(x, y, z);
            return point;
        }

        public List<NodeParameter> GetInputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("x", typeof(double), "X coordinate"),
                new NodeParameter("y", typeof(double), "Y coordinate"),
                new NodeParameter("z", typeof(double), "Z coordinate", false)
            };
        }

        public List<NodeParameter> GetOutputParameters()
        {
            return new List<NodeParameter>
            {
                new NodeParameter("point", typeof(XYZ), "Created point")
            };
        }
    }





}
