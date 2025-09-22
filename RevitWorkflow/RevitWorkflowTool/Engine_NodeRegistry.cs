using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Autodesk.Revit.UI;            // TaskDialog
using RevitWorkflowTool.Models;

namespace RevitWorkflowTool.Engine
{
    public static class NodeRegistry
    {
        private static Dictionary<string, Type> _nodeTypes;
        private static Dictionary<string, NodeMetadata> _nodeMetadata;

        // === static ctor: KHÔNG để exception thoát ra ngoài ===
        static NodeRegistry()
        {
            _nodeTypes = new Dictionary<string, Type>();
            _nodeMetadata = new Dictionary<string, NodeMetadata>();
            try
            {
                LoadNodes();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[NodeRegistry] Init failed: {ex}");
                // để trống, UI vẫn mở được Node Browser (sẽ thấy 0 node)
            }
        }

        // === LoadNodes: chịu lỗi ReflectionTypeLoadException khi Assembly.GetTypes() ===
        private static void LoadNodes()
        {
            var assembly = Assembly.GetExecutingAssembly();

            Type[] allTypes;
            try
            {
                allTypes = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException rtle)
            {
                // lấy các type load được, đồng thời log chi tiết loader exceptions
                allTypes = rtle.Types?.Where(t => t != null).ToArray() ?? Array.Empty<Type>();
                foreach (var le in rtle.LoaderExceptions ?? Array.Empty<Exception>())
                    System.Diagnostics.Debug.WriteLine($"[NodeRegistry] LoaderException: {le.Message}");
            }

            var nodeTypes = allTypes
                .Where(t => typeof(IWorkflowNode).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

            foreach (var type in nodeTypes)
            {
                try
                {
                    var instance = Activator.CreateInstance(type) as IWorkflowNode;
                    if (instance == null) continue;

                    _nodeTypes[instance.NodeType] = type;

                    var metadata = new NodeMetadata
                    {
                        NodeType = instance.NodeType,
                        DisplayName = instance.NodeType,
                        Description = instance.Description,
                        Category = instance.Category,
                        RequiresTransaction = instance.RequiresTransaction,
                        InputParameters = instance.GetInputParameters(),
                        OutputParameters = instance.GetOutputParameters()
                    };

                    _nodeMetadata[instance.NodeType] = metadata;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[NodeRegistry] Skip type {type.FullName}: {ex.Message}");
                }
            }
        }


        // ===== Helpers an toàn =====
        private static T SafeGet<T>(Func<T> getter, T fallback)
        {
            try { return getter(); } catch { return fallback; }
        }

        private static List<NodeParameter> SafeGetInputs(IWorkflowNode node)
        {
            try
            {
                var list = node.GetInputParameters() ?? new List<NodeParameter>();
                // tránh null field bên trong
                foreach (var p in list)
                {
                    if (p == null) continue;
                    if (p.Name == null) p.Name = "(unnamed)";
                    if (p.Description == null) p.Description = "";
                    if (p.DataType == null) p.DataType = typeof(object);
                }
                return list;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Node Input Error",
                    $"GetInputParameters() lỗi ở node '{node.NodeType}':\n{ex.Message}");
                return new List<NodeParameter>();
            }
        }

        private static List<NodeParameter> SafeGetOutputs(IWorkflowNode node)
        {
            try
            {
                var list = node.GetOutputParameters() ?? new List<NodeParameter>();
                foreach (var p in list)
                {
                    if (p == null) continue;
                    if (p.Name == null) p.Name = "(unnamed)";
                    if (p.Description == null) p.Description = "";
                    if (p.DataType == null) p.DataType = typeof(object);
                }
                return list;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Node Output Error",
                    $"GetOutputParameters() lỗi ở node '{node.NodeType}':\n{ex.Message}");
                return new List<NodeParameter>();
            }
        }

        // ===== API công khai =====
        public static IWorkflowNode CreateNode(string nodeType)
        {
            if (_nodeTypes.ContainsKey(nodeType))
            {
                try
                {
                    return Activator.CreateInstance(_nodeTypes[nodeType]) as IWorkflowNode;
                }
                catch (Exception ex)
                {
                    throw new ArgumentException($"Tạo node '{nodeType}' thất bại: {ex.Message}", ex);
                }
            }

            throw new ArgumentException($"Unknown node type: {nodeType}");
        }

        public static bool IsNodeTypeValid(string nodeType) => _nodeTypes.ContainsKey(nodeType);

        public static NodeMetadata GetNodeMetadata(string nodeType)
            => _nodeMetadata.ContainsKey(nodeType) ? _nodeMetadata[nodeType] : null;

        public static List<NodeMetadata> GetAllNodeMetadata()
            => _nodeMetadata.Values.ToList();

        public static List<string> GetNodesByCategory(string category)
            => _nodeMetadata.Values
                .Where(n => string.Equals(n.Category, category, StringComparison.OrdinalIgnoreCase))
                .Select(n => n.NodeType)
                .ToList();

        public static List<string> GetAllCategories()
            => _nodeMetadata.Values
                .Select(n => n.Category)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                .ToList();

        public static void Refresh()
        {
            _nodeTypes.Clear();
            _nodeMetadata.Clear();
            LoadNodes();
        }
    }
}
