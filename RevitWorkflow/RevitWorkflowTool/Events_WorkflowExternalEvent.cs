using System;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitWorkflowTool.Engine;
using RevitWorkflowTool.Models;

namespace RevitWorkflowTool.Events
{
    /// <summary>
    /// External Event Handler để execute workflow từ modeless form
    /// </summary>
    public class WorkflowExternalEventHandler : IExternalEventHandler
    {
        public WorkflowDefinition WorkflowToExecute { get; set; }
        public WorkflowResult LastResult { get; set; }
        public Action<WorkflowResult> OnCompleted { get; set; }

        public void Execute(UIApplication app)
        {
            try
            {
                if (WorkflowToExecute == null)
                {
                    LastResult = new WorkflowResult
                    {
                        Success = false,
                        ErrorMessage = "No workflow to execute"
                    };
                    return;
                }

                var doc = app.ActiveUIDocument?.Document;
                if (doc == null)
                {
                    LastResult = new WorkflowResult
                    {
                        Success = false,
                        ErrorMessage = "No active document"
                    };
                    return;
                }

                // Execute workflow trong proper Revit context
                var executor = new WorkflowExecutor();
                LastResult = executor.Execute(WorkflowToExecute, doc);

                // Clear workflow sau khi execute
                WorkflowToExecute = null;
            }
            catch (Exception ex)
            {
                LastResult = new WorkflowResult { Success = false, ErrorMessage = ex.Message, ExecutionTime = 0 };
            }
            finally
            {
                var res = LastResult;
                WorkflowToExecute = null;
                LastResult = null;
                try { OnCompleted?.Invoke(res); } catch { }
                OnCompleted = null;
            }
        }

        public string GetName()
        {
            return "Workflow External Event Handler";
        }
    }

    /// <summary>
    /// Singleton manager cho External Event
    /// </summary>
    public static class WorkflowExternalEventManager
    {
        private static WorkflowExternalEventHandler _handler;
        private static ExternalEvent _externalEvent;
        private static bool _isInitialized = false;

        public static void Initialize()
        {
            if (!_isInitialized)
            {
                _handler = new WorkflowExternalEventHandler();
                _externalEvent = ExternalEvent.Create(_handler);
                _isInitialized = true;
            }
        }

        public static void ExecuteWorkflow(WorkflowDefinition workflow, Action<WorkflowResult> onCompleted = null)
        {
            if (!_isInitialized) Initialize();

            _handler.WorkflowToExecute = workflow;
            _handler.OnCompleted = onCompleted; // dùng callback, không cần Timer

            var request = _externalEvent.Raise();
            if (request != ExternalEventRequest.Accepted && onCompleted != null)
                onCompleted(new WorkflowResult { Success = false, ErrorMessage = $"External event request failed: {request}" });
        }

        public static void Dispose()
        {
            if (_externalEvent != null)
            {
                _externalEvent.Dispose();
                _externalEvent = null;
            }
            _handler = null;
            _isInitialized = false;
        }
    }
}