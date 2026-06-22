using OriginalCircuit.Altium;
using OriginalCircuit.Altium.Serialization.Readers;

namespace AltiumSharpViewer;

public partial class Form1 : Form
{
    private MenuStrip menuStrip;
    private TreeView treeView;
    private TextBox detailsTextBox;
    private SplitContainer splitContainer;

    public Form1()
    {
        InitializeComponent();
        InitializeCustomComponents();
    }

    private void InitializeCustomComponents()
    {
        // Setup form
        this.Text = "AltiumSharp Viewer";
        this.Size = new Size(1024, 768);

        // Create menu
        menuStrip = new MenuStrip();
        var fileMenu = new ToolStripMenuItem("&File");
        var openMenuItem = new ToolStripMenuItem("&Open...", null, OpenFile_Click);
        openMenuItem.ShortcutKeys = Keys.Control | Keys.O;
        var exitMenuItem = new ToolStripMenuItem("E&xit", null, (s, e) => Application.Exit());
        
        fileMenu.DropDownItems.Add(openMenuItem);
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add(exitMenuItem);
        
        menuStrip.Items.Add(fileMenu);
        this.MainMenuStrip = menuStrip;
        this.Controls.Add(menuStrip);

        // Create split container
        splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 400
        };

        // Create tree view for file structure
        treeView = new TreeView
        {
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 9F)
        };
        treeView.AfterSelect += TreeView_AfterSelect;

        // Create text box for details
        detailsTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Both,
            Font = new Font("Consolas", 9F),
            ReadOnly = true
        };

        splitContainer.Panel1.Controls.Add(treeView);
        splitContainer.Panel2.Controls.Add(detailsTextBox);
        
        this.Controls.Add(splitContainer);
    }

    private void OpenFile_Click(object? sender, EventArgs e)
    {
        using var openFileDialog = new OpenFileDialog
        {
            Filter = "Altium Files (*.PcbLib;*.SchLib;*.PcbDoc;*.SchDoc)|*.PcbLib;*.SchLib;*.PcbDoc;*.SchDoc|All Files (*.*)|*.*",
            Title = "Open Altium File"
        };

        if (openFileDialog.ShowDialog() == DialogResult.OK)
        {
            LoadAltiumFile(openFileDialog.FileName);
        }
    }

    private void LoadAltiumFile(string filePath)
    {
        try
        {
            treeView.Nodes.Clear();
            detailsTextBox.Clear();

            var fileInfo = new FileInfo(filePath);
            var rootNode = new TreeNode(fileInfo.Name)
            {
                Tag = filePath
            };
            treeView.Nodes.Add(rootNode);

            var extension = fileInfo.Extension.ToUpperInvariant();

            switch (extension)
            {
                case ".PCBLIB":
                    LoadPcbLib(filePath, rootNode);
                    break;
                case ".SCHLIB":
                    LoadSchLib(filePath, rootNode);
                    break;
                case ".PCBDOC":
                    LoadPcbDoc(filePath, rootNode);
                    break;
                case ".SCHDOC":
                    LoadSchDoc(filePath, rootNode);
                    break;
                default:
                    MessageBox.Show($"Unsupported file type: {extension}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
            }

            rootNode.Expand();
            detailsTextBox.Text = $"File loaded: {filePath}\r\n" +
                                 $"Size: {fileInfo.Length:N0} bytes\r\n" +
                                 $"Modified: {fileInfo.LastWriteTime}\r\n";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadPcbLib(string filePath, TreeNode rootNode)
    {
        using var stream = File.OpenRead(filePath);
        var lib = new PcbLibReader().Read(stream);

        rootNode.Text += $" ({lib.Components.Count} footprints)";

        foreach (var comp in lib.Components)
        {
            var component = (OriginalCircuit.Altium.Models.Pcb.PcbComponent)comp;
            var compNode = new TreeNode($"{component.Name} - {component.Pattern ?? "(no pattern)"}")
            {
                Tag = component
            };
            rootNode.Nodes.Add(compNode);

            var primitiveCount = component.Pads.Count + component.Tracks.Count + component.Arcs.Count + component.Texts.Count + component.Regions.Count;
            compNode.Nodes.Add(new TreeNode($"Primitives: {primitiveCount}"));
            compNode.Nodes.Add(new TreeNode($"Description: {component.Description ?? "(none)"}"));
        }
    }

    private void LoadSchLib(string filePath, TreeNode rootNode)
    {
        using var stream = File.OpenRead(filePath);
        var lib = new SchLibReader().Read(stream);

        rootNode.Text += $" ({lib.Components.Count} components)";

        foreach (var comp in lib.Components)
        {
            var component = (OriginalCircuit.Altium.Models.Sch.SchComponent)comp;
            var compNode = new TreeNode($"{component.LibReference ?? component.Name}")
            {
                Tag = component
            };
            rootNode.Nodes.Add(compNode);

            compNode.Nodes.Add(new TreeNode($"Pins: {component.Pins.Count}"));
            compNode.Nodes.Add(new TreeNode($"Description: {component.Description ?? "(none)"}"));
            compNode.Nodes.Add(new TreeNode($"Comment: {component.Comment ?? "(none)"}"));
        }
    }

    private void LoadPcbDoc(string filePath, TreeNode rootNode)
    {
        using var stream = File.OpenRead(filePath);
        var doc = new PcbDocReader().Read(stream);

        rootNode.Text += $" (PCB Document)";

        var boardNode = new TreeNode($"Board");
        rootNode.Nodes.Add(boardNode);

        boardNode.Nodes.Add(new TreeNode($"Components: {doc.Components.Count}"));
        boardNode.Nodes.Add(new TreeNode($"Tracks: {doc.Tracks.Count}"));
        boardNode.Nodes.Add(new TreeNode($"Arcs: {doc.Arcs.Count}"));
        boardNode.Nodes.Add(new TreeNode($"Pads: {doc.Pads.Count}"));
        boardNode.Nodes.Add(new TreeNode($"Vias: {doc.Vias.Count}"));
    }

    private void LoadSchDoc(string filePath, TreeNode rootNode)
    {
        using var stream = File.OpenRead(filePath);
        var doc = new SchDocReader().Read(stream);

        rootNode.Text += $" (Schematic Document)";

        var sheetNode = new TreeNode($"Sheet");
        rootNode.Nodes.Add(sheetNode);

        sheetNode.Nodes.Add(new TreeNode($"Components: {doc.Components.Count}"));
        sheetNode.Nodes.Add(new TreeNode($"Wires: {doc.Wires.Count}"));
        sheetNode.Nodes.Add(new TreeNode($"Ports: {doc.Ports.Count}"));
        sheetNode.Nodes.Add(new TreeNode($"Labels: {doc.Labels.Count}"));
    }

    private void TreeView_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (e.Node?.Tag != null)
        {
            var tag = e.Node.Tag;
            var details = new System.Text.StringBuilder();

            details.AppendLine($"Node: {e.Node.Text}");
            details.AppendLine($"Type: {tag.GetType().Name}");
            details.AppendLine();

            // Display object properties
            var properties = tag.GetType().GetProperties();
            foreach (var prop in properties.Take(20)) // Limit to first 20 properties
            {
                try
                {
                    var value = prop.GetValue(tag);
                    details.AppendLine($"{prop.Name}: {value}");
                }
                catch
                {
                    // Skip properties that can't be read
                }
            }

            detailsTextBox.Text = details.ToString();
        }
    }
}

