using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Autodesk.Revit.DB;
using RevitWorkflowTool.Models;

namespace RevitWorkflowTool.Engine
{
    public class WorkflowExecutor
    {
        private Dictionary<string, object> _nodeResults;
        private string _logPathCurrentRun; // đường dẫn log của lượt chạy hiện tại

        public WorkflowExecutor()
        {
            _nodeResults = new Dictionary<string, object>();
        }

        // ===== Helper ghi log ra file (không để logging làm crash workflow) =====
        private static void LogToFile(string path, string text)
        {
            try
            {
                System.IO.File.AppendAllText(path, $"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
            }
            catch { /* ignore */ }
        }

        public WorkflowResult Execute(WorkflowDefinition workflow, Document doc)
        {
            var stopwatch = Stopwatch.StartNew();
            _nodeResults.Clear();

            try
            {
                ValidateWorkflow(workflow);

                // set log path cho cả lượt chạy (lấy từ ExecutionInfo.Notes)
                _logPathCurrentRun = workflow?.ExecutionInfo?.Notes;

                int processedCount = 0;
                bool anyTxnNode = workflow.Nodes.Any(n =>
                {
                    var meta = NodeRegistry.GetNodeMetadata(n.Type);
                    return meta != null && meta.RequiresTransaction;
                });

                string groupName = $"Workflow: {workflow?.WorkflowInfo?.Name ?? "Unnamed"}";

                // ===== Trường hợp KHÔNG có node sửa mô hình: chạy thẳng, không bọc group =====
                if (!anyTxnNode)
                {
                    for (int i = 0; i < workflow.Nodes.Count; i++)
                    {
                        var node = workflow.Nodes[i];
                        try
                        {
                            ExecuteNode(node, doc);
                            processedCount++;
                        }
                        catch (Exception ex)
                        {
                            stopwatch.Stop();

                            var resultFail = new WorkflowResult
                            {
                                Success = false,
                                ProcessedCount = processedCount,
                                ExecutionTime = stopwatch.ElapsedMilliseconds,
                                ErrorMessage = $"❌ Lỗi tại bước {i + 1} - Node: {node.Label ?? node.Type}\nChi tiết: {ex.Message}"
                            };

                            if (!string.IsNullOrEmpty(_logPathCurrentRun))
                            {
                                LogToFile(_logPathCurrentRun,
                                    $"=== Workflow FAIL === Name={workflow.WorkflowInfo?.Name}, " +
                                    $"Steps={workflow.Nodes.Count}, Processed={resultFail.ProcessedCount}, " +
                                    $"Time={resultFail.ExecutionTime}ms, Error={resultFail.ErrorMessage}");
                            }

                            return resultFail;
                        }
                    }

                    stopwatch.Stop();

                    var resultOk = new WorkflowResult
                    {
                        Success = true,
                        Message = $"✅ Workflow completed. Steps: {workflow.Nodes.Count}, Processed: {processedCount}.",
                        ProcessedCount = processedCount,
                        ExecutionTime = stopwatch.ElapsedMilliseconds
                    };

                    if (!string.IsNullOrEmpty(_logPathCurrentRun))
                    {
                        LogToFile(_logPathCurrentRun,
                            $"=== Workflow SUCCESS === Name={workflow.WorkflowInfo?.Name}, " +
                            $"Steps={workflow.Nodes.Count}, Processed={resultOk.ProcessedCount}, Time={resultOk.ExecutionTime}ms");
                    }

                    return resultOk;
                }

                // ===== Có node sửa mô hình → bọc TransactionGroup để “gom một cục” =====
                using (var tg = new TransactionGroup(doc, groupName))
                {
                    tg.Start();

                    try
                    {
                        for (int i = 0; i < workflow.Nodes.Count; i++)
                        {
                            var node = workflow.Nodes[i];
                            try
                            {
                                ExecuteNode(node, doc);
                                processedCount++;
                            }
                            catch (Exception exNode)
                            {
                                tg.RollBack();
                                stopwatch.Stop();

                                var resultFail = new WorkflowResult
                                {
                                    Success = false,
                                    ProcessedCount = processedCount,
                                    ExecutionTime = stopwatch.ElapsedMilliseconds,
                                    ErrorMessage = $"❌ Lỗi tại bước {i + 1} - Node: {node.Label ?? node.Type}\nChi tiết: {exNode.Message}"
                                };

                                if (!string.IsNullOrEmpty(_logPathCurrentRun))
                                {
                                    LogToFile(_logPathCurrentRun,
                                        $"=== Workflow FAIL === Name={workflow.WorkflowInfo?.Name}, " +
                                        $"Steps={workflow.Nodes.Count}, Processed={resultFail.ProcessedCount}, " +
                                        $"Time={resultFail.ExecutionTime}ms, Error={resultFail.ErrorMessage}");
                                }

                                return resultFail;
                            }
                        }

                        tg.Assimilate(); // gộp các transaction con thành 1 Undo item
                        stopwatch.Stop();

                        var resultOk = new WorkflowResult
                        {
                            Success = true,
                            Message = $"✅ Workflow completed (single undo). Steps: {workflow.Nodes.Count}, Processed: {processedCount}.",
                            ProcessedCount = processedCount,
                            ExecutionTime = stopwatch.ElapsedMilliseconds
                        };

                        if (!string.IsNullOrEmpty(_logPathCurrentRun))
                        {
                            LogToFile(_logPathCurrentRun,
                                $"=== Workflow SUCCESS === Name={workflow.WorkflowInfo?.Name}, " +
                                $"Steps={workflow.Nodes.Count}, Processed={resultOk.ProcessedCount}, Time={resultOk.ExecutionTime}ms");
                        }

                        return resultOk;
                    }
                    catch (Exception ex)
                    {
                        try { tg.RollBack(); } catch { /* ignore */ }
                        stopwatch.Stop();

                        var resultFail = new WorkflowResult
                        {
                            Success = false,
                            ErrorMessage = $"❌ Workflow failed (rolled back group): {ex.Message}",
                            ProcessedCount = processedCount,
                            ExecutionTime = stopwatch.ElapsedMilliseconds
                        };

                        if (!string.IsNullOrEmpty(_logPathCurrentRun))
                        {
                            LogToFile(_logPathCurrentRun,
                                $"=== Workflow FAIL === Name={workflow.WorkflowInfo?.Name}, " +
                                $"Steps={workflow.Nodes.Count}, Processed={resultFail.ProcessedCount}, " +
                                $"Time={resultFail.ExecutionTime}ms, Error={resultFail.ErrorMessage}");
                        }

                        return resultFail;
                    }
                }
            }
            catch (Exception ex)
            {
                stopwatch.Stop();

                var resultFail = new WorkflowResult
                {
                    Success = false,
                    ErrorMessage = $"❌ Workflow failed: {ex.Message}",
                    ProcessedCount = 0,
                    ExecutionTime = stopwatch.ElapsedMilliseconds
                };

                if (!string.IsNullOrEmpty(_logPathCurrentRun))
                {
                    LogToFile(_logPathCurrentRun,
                        $"=== Workflow FAIL === Name={workflow.WorkflowInfo?.Name}, " +
                        $"Steps={workflow?.Nodes?.Count ?? 0}, Processed={resultFail.ProcessedCount}, " +
                        $"Time={resultFail.ExecutionTime}ms, Error={resultFail.ErrorMessage}");
                }

                return resultFail;
            }
        }

        private void ExecuteNode(WorkflowNode node, Document doc)
        {
            try
            {
                var metadata = NodeRegistry.GetNodeMetadata(node.Type);
                if (metadata == null)
                    throw new ArgumentException($"Unknown node type: {node.Type}");

                var inputs = PrepareInputs(node);
                inputs = CoerceInputsAccordingToMetadata(node, inputs, doc);

                Debug.WriteLine($"=== Executing Node: {node.Id} ({node.Type}) ===");
                foreach (var input in inputs)
                {
                    var valueInfo = input.Value?.GetType().Name ?? "null";
                    if (input.Value is System.Collections.IList list)
                        valueInfo += $" with {list.Count} items";
                    Debug.WriteLine($"  Input [{input.Key}]: {valueInfo}");
                }

                var nodeInstance = NodeRegistry.CreateNode(node.Type);
                var result = nodeInstance.Execute(inputs, doc);

                var resultInfo = result?.GetType().Name ?? "null";
                if (result is System.Collections.IList resultList)
                    resultInfo += $" with {resultList.Count} items";
                Debug.WriteLine($"  Result: {resultInfo}");

                // ghi log per-node nếu có path
                var logPath = _logPathCurrentRun;
                if (node.Parameters != null && node.Parameters.ContainsKey("__logPath"))
                    logPath = node.Parameters["__logPath"]?.ToString();

                if (!string.IsNullOrEmpty(logPath))
                {
                    LogToFile(logPath, $"[Node {node.Id}] {node.Type} executed. Result={resultInfo}");
                }

                _nodeResults[node.Id] = result;

                Debug.WriteLine($"=== Node {node.Id} completed ===\n");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! Node {node.Id} FAILED: {ex.Message} !!!");
                throw new Exception($"Node '{node.Id}' ({node.Type}) failed: {ex.Message}", ex);
            }
        }

        private Dictionary<string, object> PrepareInputs(WorkflowNode node)
        {
            var inputs = new Dictionary<string, object>();

            foreach (var param in node.Parameters)
            {
                var value = param.Value;

                if (value is string str && str.StartsWith("@"))
                {
                    value = ResolveNodeReference(str);
                }

                inputs[param.Key] = value;
            }

            return inputs;
        }

        // Ép kiểu theo NodeMetadata để lỗi lòi ra sớm, rõ ràng
        private Dictionary<string, object> CoerceInputsAccordingToMetadata(WorkflowNode node, Dictionary<string, object> inputs, Document doc)
        {
            var meta = NodeRegistry.GetNodeMetadata(node.Type);
            if (meta == null || meta.InputParameters == null) return inputs;

            var coerced = new Dictionary<string, object>(inputs);
            foreach (var p in meta.InputParameters)
            {
                if (!coerced.ContainsKey(p.Name)) continue; // để node tự xử nếu thiếu
                var v = coerced[p.Name];

                try
                {
                    var t = p.DataType;

                    if (t == typeof(string)) coerced[p.Name] = v?.ToString();
                    else if (t == typeof(bool)) coerced[p.Name] = Convert.ToBoolean(v);
                    else if (t == typeof(int)) coerced[p.Name] = Convert.ToInt32(v);
                    else if (t == typeof(double)) coerced[p.Name] = Convert.ToDouble(v);
                    else if (typeof(System.Collections.IList).IsAssignableFrom(t))
                    {
                        if (v is System.Collections.IList) { /* ok */ }
                        else coerced[p.Name] = new List<object> { v };
                    }
                    else if (t == typeof(ElementId))
                    {
                        if (v is ElementId) { /* ok */ }
                        else coerced[p.Name] = new ElementId(Convert.ToInt32(v));
                    }
                    else if (t == typeof(Element))
                    {
                        if (v is Element) { /* ok */ }
                        else if (v is ElementId eid) coerced[p.Name] = doc.GetElement(eid);
                        else if (int.TryParse(v?.ToString() ?? "", out var idInt)) coerced[p.Name] = doc.GetElement(new ElementId(idInt));
                    }
                    // ... bổ sung thêm kiểu khác nếu cần
                }
                catch (Exception ex)
                {
                    throw new Exception($"Sai kiểu tham số '{p.Name}' của node '{node.Id}' ({node.Type}). Giá trị: '{v}'. Lỗi: {ex.Message}");
                }
            }
            return coerced;
        }

        private object ResolveNodeReference(string reference)
        {
            var parts = reference.Substring(1).Split('.');
            var nodeId = parts[0];

            if (!_nodeResults.ContainsKey(nodeId))
                throw new ArgumentException($"Node result not found: {nodeId}");

            var nodeResult = _nodeResults[nodeId];

            if (parts.Length == 1)
                return nodeResult;

            var outputName = parts[1];
            var extractedValue = ExtractOutput(nodeResult, outputName);

            if (extractedValue == null)
            {
                var availableOutputs = GetAvailableOutputs(nodeResult);
                var availableList = string.Join(", ", availableOutputs);
                throw new ArgumentException($"Output '{outputName}' not found in node '{nodeId}'. Available: [{availableList}]");
            }

            return extractedValue;
        }

        private void ValidateWorkflow(WorkflowDefinition workflow)
        {
            if (workflow == null)
                throw new ArgumentNullException("Workflow is null");

            if (workflow.Nodes == null || workflow.Nodes.Count == 0)
                throw new ArgumentException("Workflow has no nodes");

            foreach (var node in workflow.Nodes)
            {
                if (!NodeRegistry.IsNodeTypeValid(node.Type))
                    throw new ArgumentException($"Unknown node type: {node.Type}");
            }
        }

        public Dictionary<string, object> GetNodeResults()
        {
            return new Dictionary<string, object>(_nodeResults);
        }

        private object ExtractOutput(object nodeResult, string outputName)
        {
            if (nodeResult == null) return null;

            try
            {
                if (nodeResult is List<Element> elementList)
                {
                    if (outputName.Equals("elements", StringComparison.OrdinalIgnoreCase)) return elementList;
                    if (outputName.Equals("count", StringComparison.OrdinalIgnoreCase)) return elementList.Count;
                }

                if (nodeResult is Element singleElement)
                {
                    if (outputName.Equals("element", StringComparison.OrdinalIgnoreCase)) return singleElement;
                    if (outputName.Equals("id", StringComparison.OrdinalIgnoreCase)) return singleElement.Id;
                    if (outputName.Equals("name", StringComparison.OrdinalIgnoreCase)) return singleElement.Name;
                }

                if (nodeResult.GetType().IsPrimitive || nodeResult is string)
                {
                    var typeName = nodeResult.GetType().Name.ToLower();
                    if (outputName.ToLower().Contains(typeName) ||
                        outputName.Equals("value", StringComparison.OrdinalIgnoreCase) ||
                        outputName.Equals("result", StringComparison.OrdinalIgnoreCase))
                    {
                        return nodeResult;
                    }
                }

                if (nodeResult is System.Collections.IList list)
                {
                    if (outputName.Equals("list", StringComparison.OrdinalIgnoreCase)) return nodeResult;
                    if (outputName.Equals("count", StringComparison.OrdinalIgnoreCase)) return list.Count;
                    if (outputName.Equals("first", StringComparison.OrdinalIgnoreCase) && list.Count > 0) return list[0];
                    if (outputName.Equals("last", StringComparison.OrdinalIgnoreCase) && list.Count > 0) return list[list.Count - 1];
                }

                if (nodeResult is Dictionary<string, object> dict)
                {
                    if (dict.ContainsKey(outputName)) return dict[outputName];
                    var key = dict.Keys.FirstOrDefault(k => k.Equals(outputName, StringComparison.OrdinalIgnoreCase));
                    if (key != null) return dict[key];
                }

                var type = nodeResult.GetType();
                var prop = type.GetProperty(outputName,
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase);
                if (prop != null && prop.CanRead) return prop.GetValue(nodeResult);

                var field = type.GetField(outputName,
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase);
                if (field != null) return field.GetValue(nodeResult);

                if (outputName.Equals(type.Name, StringComparison.OrdinalIgnoreCase) ||
                    outputName.Equals("result", StringComparison.OrdinalIgnoreCase))
                {
                    return nodeResult;
                }

                return null;
            }
            catch { return null; }
        }

        private List<string> GetAvailableOutputs(object obj)
        {
            if (obj == null) return new List<string>();

            var outputs = new List<string>();
            var type = obj.GetType();

            foreach (var prop in type.GetProperties())
            {
                if (prop.CanRead && prop.GetIndexParameters().Length == 0)
                    outputs.Add(prop.Name);
            }

            foreach (var field in type.GetFields())
                outputs.Add(field.Name);

            if (obj is System.Collections.IList)
                outputs.AddRange(new[] { "count", "first", "last" });

            if (obj is Element)
                outputs.AddRange(new[] { "id", "name", "category" });

            return outputs.Distinct().ToList();
        }
    }
}
