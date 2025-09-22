using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using RevitWorkflowTool.Models;

namespace RevitWorkflowTool.UI
{
    internal static class TextBoxCueBanner
    {
        private const uint ECM_FIRST = 0x1500;
        private const uint EM_SETCUEBANNER = ECM_FIRST + 1;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, string lParam);

        public static void SetCueBanner(this TextBox tb, string text)
        {
            if (tb == null) return;
            SendMessage(tb.Handle, EM_SETCUEBANNER, (IntPtr)1, text ?? "");
        }
    }

    public sealed class NodeBrowserForm : Form
    {
        private readonly IList<NodeMetadata> _allNodes;

        private TextBox _tbSearch;
        private TreeView _tree;
        private Panel _bottom;
        private Button _btnClose;

        public NodeMetadata SelectedNode { get; private set; }

        public NodeBrowserForm(IEnumerable<NodeMetadata> nodes)
        {
            _allNodes = nodes?.ToList() ?? new List<NodeMetadata>();
            InitializeComponent();
            LoadNodes("");
        }

        private void InitializeComponent()
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Available Nodes / Danh sách Node";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(820, 640);
            MinimumSize = new Size(640, 480);

            _tbSearch = new TextBox { Dock = DockStyle.Top, Margin = new Padding(8) };
            _tbSearch.SetCueBanner("Search / Tìm kiếm...");
            _tbSearch.TextChanged += (s, e) => LoadNodes(_tbSearch.Text);

            _tree = new TreeView
            {
                Dock = DockStyle.Fill,
                HideSelection = false,
                ShowNodeToolTips = true,
                BorderStyle = BorderStyle.FixedSingle
            };
            _tree.NodeMouseDoubleClick += (s, e) =>
            {
                if (e.Node?.Tag is NodeMetadata meta)
                {
                    SelectedNode = meta;
                    DialogResult = DialogResult.OK;
                    Close();
                }
            };

            // === Add: khung chi tiết node ===
            var details = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Dock = DockStyle.Right,
                Width = 320,
                Font = new System.Drawing.Font("Consolas", 9)
            };
            Controls.Add(details);

            // bắt sự kiện để render metadata
            _tree.AfterSelect += (s, e) =>
            {
                if (e.Node?.Tag is NodeMetadata meta)
                {
                    string RenderParam(NodeParameter p) => $"- {p.Name}: {p.DataType?.Name} {(p.IsRequired ? "[*]" : "")} // {p.Description}";
                    var ins = meta.InputParameters ?? new List<NodeParameter>();
                    var outs = meta.OutputParameters ?? new List<NodeParameter>();
                    details.Text =
                        $"NodeType: {meta.NodeType}\r\n" +
                        $"Tên hiển thị: {meta.DisplayName}\r\n" +
                        $"Mô tả: {meta.Description}\r\n" +
                        $"Danh mục: {meta.Category}\r\n" +
                        $"RequiresTransaction: {meta.RequiresTransaction}\r\n\r\n" +
                        $"[INPUTS]\r\n{string.Join("\r\n", ins.Select(RenderParam))}\r\n\r\n" +
                        $"[OUTPUTS]\r\n{string.Join("\r\n", outs.Select(RenderParam))}";
                }
                else details.Text = "";
            };

            _bottom = new Panel { Dock = DockStyle.Bottom, Height = 52 };

            _btnClose = new Button
            {
                Text = "Close / Đóng",
                Size = new Size(110, 30),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                DialogResult = DialogResult.Cancel
            };
            _bottom.Controls.Add(_btnClose);
            _bottom.SizeChanged += (s, e) =>
            {
                _btnClose.Location = new Point(_bottom.ClientSize.Width - _btnClose.Width - 12,
                                               (_bottom.ClientSize.Height - _btnClose.Height) / 2);
            };

            Controls.Add(_tree);
            Controls.Add(_bottom);
            Controls.Add(_tbSearch);
        }

        private void LoadNodes(string keyword)
        {
            string kw = keyword?.Trim() ?? "";
            var filtered = _allNodes
                .Select(n => new { Node = n, Cat = string.IsNullOrWhiteSpace(n.Category) ? "Uncategorized" : n.Category })
                .Where(x =>
                    string.IsNullOrEmpty(kw) ||
                    (x.Node.DisplayName ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    (x.Node.Description ?? "").IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    x.Cat.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();

            var groups = filtered.GroupBy(x => x.Cat)
                                 .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase);

            _tree.BeginUpdate();
            _tree.Nodes.Clear();

            foreach (var g in groups)
            {
                var catNode = new TreeNode(g.Key);
                foreach (var x in g.Select(v => v.Node).OrderBy(n => n.DisplayName, StringComparer.OrdinalIgnoreCase))
                {
                    var child = new TreeNode(x.DisplayName ?? "(no name)")
                    {
                        Tag = x,
                        ToolTipText = x.Description ?? ""
                    };
                    catNode.Nodes.Add(child);
                }
                catNode.Expand();
                _tree.Nodes.Add(catNode);
            }

            _tree.EndUpdate();
        }
    }
}
