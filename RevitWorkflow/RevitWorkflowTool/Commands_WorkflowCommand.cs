// SỬA WorkflowCommand.cs để chạy transaction ở command level:
using System;
using System.Windows.Forms;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevitWorkflowTool.Models;
using RevitWorkflowTool.UI;

namespace RevitWorkflowTool.Commands
{
    [Transaction(TransactionMode.Manual)] // Giữ Manual để control transaction manually
    [Regeneration(RegenerationOption.Manual)]
    public class WorkflowCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                var app = commandData.Application;
                var doc = app.ActiveUIDocument.Document;

                if (doc == null)
                {
                    TaskDialog.Show("Error", "No active document found");
                    return Result.Failed;
                }

                // Get singleton instance
                var form = WorkflowRunnerForm.GetInstance(doc);

                if (form.Visible)
                {
                    form.ToggleVisibility();
                }
                else
                {
                    form.ShowModeless();
                }

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                TaskDialog.Show("Error", $"Command failed: {ex.Message}");
                return Result.Failed;
            }
        }
    }

    // THÊM class mới để execute workflow với proper transaction context
    [Transaction(TransactionMode.Manual)]
    public class WorkflowExecuteCommand : IExternalCommand
    {
        public static WorkflowDefinition PendingWorkflow { get; set; }
        public static Document PendingDocument { get; set; }

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                if (PendingWorkflow == null || PendingDocument == null)
                    return Result.Cancelled;

                var executor = new RevitWorkflowTool.Engine.WorkflowExecutor();
                var result = executor.Execute(PendingWorkflow, PendingDocument);

                // Clear pending
                PendingWorkflow = null;
                PendingDocument = null;

                if (result.Success)
                {
                    var msg = $"✅ Workflow completed!\nProcessed: {result.ProcessedCount} steps\nTime: {result.ExecutionTime}ms";
                    TaskDialog.Show("Success", msg);
                }
                else
                {
                    var msg = $"❌ Workflow failed!\nError: {result.ErrorMessage}\nTime: {result.ExecutionTime}ms";
                    TaskDialog.Show("Failed", msg);
                }

                return result.Success ? Result.Succeeded : Result.Failed;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                TaskDialog.Show("Error", $"Execution failed: {ex.Message}");
                return Result.Failed;
            }
        }
    }
}