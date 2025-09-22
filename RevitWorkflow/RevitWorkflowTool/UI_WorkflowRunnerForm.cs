using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Autodesk.Revit.DB;
using Newtonsoft.Json;
using RevitWorkflowTool.Engine;
using RevitWorkflowTool.Models;
using RevitWorkflowTool.Events;
using Panel = System.Windows.Forms.Panel; // External Event manager

namespace RevitWorkflowTool.UI
{
    public partial class WorkflowRunnerForm : System.Windows.Forms.Form
    {
        private Document _document;
        private WorkflowDefinition _currentWorkflow;
        private WorkflowExecutor _executor;

        private static WorkflowRunnerForm _instance;

        private WorkflowRunnerForm(Document document)
        {
            _document = document;
            _executor = new WorkflowExecutor();
            InitializeComponent();

            ShowInTaskbar = false;
            TopMost = false;

            // Đóng = ẩn để giữ form modeless
            FormClosing += (s, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                }
            };
        }

        public static WorkflowRunnerForm GetInstance(Document document)
        {
            if (_instance == null || _instance.IsDisposed)
            {
                _instance = new WorkflowRunnerForm(document);
            }
            if (_instance._document != document)
            {
                _instance._document = document;
            }

            // Khởi tạo External Event (chạy trong Revit context)
            WorkflowExternalEventManager.Initialize(); // dùng lại logic cũ của mày :contentReference[oaicite:2]{index=2}

            return _instance;
        }

        public void ToggleVisibility()
        {
            if (Visible) Hide(); else ShowModeless();
        }

        public void ShowModeless()
        {
            try
            {
                var revitHandle = GetRevitWindowHandle();
                if (revitHandle != IntPtr.Zero)
                {
                    var revitWindow = new WindowHandle(revitHandle);
                    Show(revitWindow);
                }
                else
                {
                    Show();
                }
                Activate();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error showing form: {ex.Message}", "Error");
            }
        }

        private IntPtr GetRevitWindowHandle()
        {
            try
            {
                var ps = Process.GetProcessesByName("Revit");
                return ps.Length > 0 ? ps[0].MainWindowHandle : IntPtr.Zero;
            }
            catch { return IntPtr.Zero; }
        }

        public class WindowHandle : IWin32Window
        {
            private IntPtr _handle;
            public WindowHandle(IntPtr handle) { _handle = handle; }
            public IntPtr Handle => _handle;
        }

        // ================== UI ==================
        private Button btnLoadJson;
        private Button btnViewNodes;
        private Button btnRun;
        private Label lblWorkflowName;
        private Label lblDescription;
        private Label lblNodeCount;
        private TextBox txtPreview;

        private void InitializeComponent()
        {
            Text = "AI Workflow Runner";
            Size = new System.Drawing.Size(600, 760);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            CreateControls();

            btnRun.Enabled = false;
            btnViewNodes.Enabled = true;
        }

        private void CreateControls()
        {
            var mainPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            Controls.Add(mainPanel);

            var titleLabel = new Label
            {
                Text = "AI Workflow Runner",
                Font = new System.Drawing.Font("Segoe UI", 14, System.Drawing.FontStyle.Bold),
                Size = new System.Drawing.Size(400, 30),
                Location = new System.Drawing.Point(10, 10)
            };
            mainPanel.Controls.Add(titleLabel);

            btnLoadJson = new Button
            {
                Text = "Load Workflow JSON",
                Size = new System.Drawing.Size(200, 35),
                Location = new System.Drawing.Point(10, 50)
            };
            btnLoadJson.Click += BtnLoadJson_Click;
            mainPanel.Controls.Add(btnLoadJson);

            btnViewNodes = new Button
            {
                Text = "View Available Nodes",
                Size = new System.Drawing.Size(200, 35),
                Location = new System.Drawing.Point(220, 50)
            };
            btnViewNodes.Click += BtnViewNodes_Click;
            mainPanel.Controls.Add(btnViewNodes);

            var infoPanel = new GroupBox
            {
                Text = "Workflow Information",
                Size = new System.Drawing.Size(560, 120),
                Location = new System.Drawing.Point(10, 100)
            };
            mainPanel.Controls.Add(infoPanel);

            lblWorkflowName = new Label
            {
                Text = "No workflow loaded",
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold),
                Size = new System.Drawing.Size(540, 25),
                Location = new System.Drawing.Point(10, 25)
            };
            infoPanel.Controls.Add(lblWorkflowName);

            lblDescription = new Label
            {
                Text = "",
                Size = new System.Drawing.Size(540, 40),
                Location = new System.Drawing.Point(10, 50)
            };
            infoPanel.Controls.Add(lblDescription);

            lblNodeCount = new Label
            {
                Text = "",
                Size = new System.Drawing.Size(200, 20),
                Location = new System.Drawing.Point(10, 90)
            };
            infoPanel.Controls.Add(lblNodeCount);

            var previewPanel = new GroupBox
            {
                Text = "Workflow Preview",
                Size = new System.Drawing.Size(560, 420),
                Location = new System.Drawing.Point(10, 230)
            };
            mainPanel.Controls.Add(previewPanel);

            txtPreview = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                ReadOnly = true,
                Size = new System.Drawing.Size(540, 380),
                Location = new System.Drawing.Point(10, 25),
                Font = new System.Drawing.Font("Consolas", 9)
            };
            previewPanel.Controls.Add(txtPreview);

            btnRun = new Button
            {
                Text = "Run Workflow",
                Size = new System.Drawing.Size(150, 40),
                Location = new System.Drawing.Point(420, 670),
                Font = new System.Drawing.Font("Segoe UI", 10, System.Drawing.FontStyle.Bold)
            };
            btnRun.Click += BtnRun_Click;
            mainPanel.Controls.Add(btnRun);

            // Cancel button
            var btnCancel = new Button
            {
                Text = "Cancel",
                Size = new System.Drawing.Size(100, 40),
                Location = new System.Drawing.Point(310, 670),
                UseVisualStyleBackColor = true,
                DialogResult = DialogResult.Cancel
            };
            // thêm handler để hide form khi bấm
            btnCancel.Click += (s, e) => this.Hide();
            mainPanel.Controls.Add(btnCancel);
        }

        // ================== Handlers ==================
        private void BtnLoadJson_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Filter = "Workflow JSON Files (*.json)|*.json|All Files (*.*)|*.*";
                dialog.Title = "Select Workflow JSON File";
                dialog.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    LoadWorkflow(dialog.FileName);
                }
            }
        }

        private void LoadWorkflow(string filePath)
        {
            try
            {
                var json = File.ReadAllText(filePath);
                _currentWorkflow = JsonConvert.DeserializeObject<WorkflowDefinition>(json); // giữ nguyên model hiện tại:contentReference[oaicite:3]{index=3}

                if (_currentWorkflow == null)
                {
                    MessageBox.Show("Invalid JSON file format", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Hiển thị cơ bản (KHÔNG EstimatedTime, RiskLevel)
                lblWorkflowName.Text = _currentWorkflow.WorkflowInfo?.Name ?? "Unnamed Workflow";
                lblDescription.Text = _currentWorkflow.WorkflowInfo?.Description ?? "No description";
                lblNodeCount.Text = $"Nodes: {_currentWorkflow.Nodes?.Count ?? 0}";

                ShowWorkflowPreview();
                btnRun.Enabled = true;

                MessageBox.Show("Workflow loaded successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load workflow:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowWorkflowPreview()
        {
            if (_currentWorkflow?.Nodes == null) return;

            var preview = $"🤖 WORKFLOW: {_currentWorkflow.WorkflowInfo?.Name}\r\n";
            preview += $"📝 DESCRIPTION: {_currentWorkflow.WorkflowInfo?.Description}\r\n";
            preview += "\r\n" + new string('=', 50) + "\r\n";
            preview += "📋 EXECUTION STEPS:\r\n";
            preview += new string('=', 50) + "\r\n\r\n";

            for (int i = 0; i < _currentWorkflow.Nodes.Count; i++)
            {
                var node = _currentWorkflow.Nodes[i];
                preview += $"🔸 STEP {i + 1}: {node.Label ?? node.Type}\r\n";
                preview += $"   📌 Node Type: {node.Type}\r\n";
                preview += $"   🆔 Node ID: {node.Id}\r\n";

                if (node.Parameters?.Count > 0)
                {
                    preview += "   ⚙️  Parameters:\r\n";
                    foreach (var p in node.Parameters)
                    {
                        var v = p.Value?.ToString();
                        preview += v != null && v.StartsWith("@")
                            ? $"      📎 {p.Key}: {v} (tham chiếu node trước)\r\n"
                            : $"      📋 {p.Key}: {v}\r\n";
                    }
                }
                preview += "\r\n" + new string('-', 40) + "\r\n\r\n";
            }

            preview += "✅ Workflow sẵn sàng thực thi!";
            txtPreview.Text = preview;
        }

        private void BtnRun_Click(object sender, EventArgs e)
        {
            if (_currentWorkflow == null) return;

            var message = $"Execute workflow: {_currentWorkflow.WorkflowInfo?.Name}\n\n"
                        + $"This will run {_currentWorkflow.Nodes?.Count} steps.\n\n"
                        + "Do you want to continue?";

            if (MessageBox.Show(message, "Confirm Execution",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            ExecuteWorkflow();
        }

        private void ExecuteWorkflow()
        {
            try
            {
                btnRun.Enabled = false;
                btnLoadJson.Enabled = false;

                // Dùng External Event để execute trong Revit context (giữ nguyên logic cũ):contentReference[oaicite:4]{index=4}
                WorkflowExternalEventManager.ExecuteWorkflow(_currentWorkflow, result =>
                {
                    btnRun.Enabled = true;
                    btnLoadJson.Enabled = true;

                    if (result.Success)
                    {
                        MessageBox.Show(
                            $"✅ Workflow completed!\nProcessed: {result.ProcessedCount}\nTime: {result.ExecutionTime}ms\n{result.Message}",
                            "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        DialogResult = DialogResult.OK;
                    }
                    else
                    {
                        MessageBox.Show(
                            $"❌ Workflow failed!\n{result.ErrorMessage}\nTime: {result.ExecutionTime}ms",
                            "Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                });
            }
            catch (Exception ex)
            {
                btnRun.Enabled = true;
                btnLoadJson.Enabled = true;
                MessageBox.Show($"Execution error:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnViewNodes_Click(object sender, EventArgs e)
        {
            var nodes = NodeRegistry.GetAllNodeMetadata(); // lấy metadata node từ registry :contentReference[oaicite:0]{index=0}
            using (var nodeForm = new NodeBrowserForm(nodes))
            {
                nodeForm.ShowDialog(this);
            }
        }


    }
}
