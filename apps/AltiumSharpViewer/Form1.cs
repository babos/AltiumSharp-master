using OriginalCircuit.Altium;
using OriginalCircuit.Altium.Serialization.Readers;
using OriginalCircuit.Altium.Rendering.Raster;
using OriginalCircuit.Eda.Rendering;
using OriginalCircuit.Eda.Primitives;

namespace AltiumSharpViewer;

public partial class Form1 : Form
{
    private MenuStrip menuStrip = null!;
    private TreeView treeView = null!;
    private TextBox detailsTextBox = null!;
    private PictureBox pictureBox = null!;
    private Panel imagePanel = null!;
    private SplitContainer mainSplitContainer = null!;
    private SplitContainer rightSplitContainer = null!;
    private ToolStrip imageToolStrip = null!;
    private ToolStripButton zoomInButton = null!;
    private ToolStripButton zoomOutButton = null!;
    private ToolStripButton zoomFitButton = null!;
    private ToolStripButton zoom100Button = null!;
    private ToolStripLabel zoomLabel = null!;
    private RasterRenderer renderer = null!;
    
    private float zoomFactor = 1.0f;
    private Point panOffset = Point.Empty;
    private Point lastMousePos = Point.Empty;
    private bool isPanning = false;
    private Image? currentImage = null;

    public Form1()
    {
        InitializeComponent();
        renderer = new RasterRenderer();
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

        // Create main split container (Left: Tree | Right: Image+Details)
        mainSplitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 300
        };

        // Create tree view for file structure (left panel)
        treeView = new TreeView
        {
            Dock = DockStyle.Fill,
            Font = new Font("Consolas", 9F)
        };
        treeView.AfterSelect += TreeView_AfterSelect;
        mainSplitContainer.Panel1.Controls.Add(treeView);

        // Create right split container (Top: Image | Bottom: Details)
        rightSplitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 500
        };

        // Create image toolbar
        imageToolStrip = new ToolStrip
        {
            Dock = DockStyle.Top,
            GripStyle = ToolStripGripStyle.Hidden
        };

        zoomInButton = new ToolStripButton("Zoom In (+)");
        zoomInButton.Click += (s, e) => ZoomIn();
        imageToolStrip.Items.Add(zoomInButton);

        zoomOutButton = new ToolStripButton("Zoom Out (-)");
        zoomOutButton.Click += (s, e) => ZoomOut();
        imageToolStrip.Items.Add(zoomOutButton);

        zoom100Button = new ToolStripButton("100%");
        zoom100Button.Click += (s, e) => ZoomActual();
        imageToolStrip.Items.Add(zoom100Button);

        zoomFitButton = new ToolStripButton("Fit");
        zoomFitButton.Click += (s, e) => ZoomToFit();
        imageToolStrip.Items.Add(zoomFitButton);

        imageToolStrip.Items.Add(new ToolStripSeparator());

        zoomLabel = new ToolStripLabel("100%");
        imageToolStrip.Items.Add(zoomLabel);

        // Create image panel with scrolling
        imagePanel = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.DarkGray
        };

        // Create picture box for rendering
        pictureBox = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        pictureBox.MouseDown += PictureBox_MouseDown;
        pictureBox.MouseMove += PictureBox_MouseMove;
        pictureBox.MouseUp += PictureBox_MouseUp;
        pictureBox.MouseWheel += PictureBox_MouseWheel;
        imagePanel.Controls.Add(pictureBox);

        rightSplitContainer.Panel1.Controls.Add(imagePanel);
        rightSplitContainer.Panel1.Controls.Add(imageToolStrip);

        // Create text box for details (bottom right panel)
        detailsTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Both,
            Font = new Font("Consolas", 9F),
            ReadOnly = true
        };
        rightSplitContainer.Panel2.Controls.Add(detailsTextBox);

        mainSplitContainer.Panel2.Controls.Add(rightSplitContainer);
        this.Controls.Add(mainSplitContainer);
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

            // Auto-render component if it's a renderable type
            RenderComponent(tag);
        }
    }

    private async void RenderComponent(object component)
    {
        try
        {
            // Clear previous image
            if (currentImage != null)
            {
                var oldImage = currentImage;
                currentImage = null;
                pictureBox.Image = null;
                oldImage.Dispose();
            }

            using var memoryStream = new MemoryStream();
            var options = new RenderOptions
            {
                Width = 800,
                Height = 600,
                BackgroundColor = new EdaColor(255, 255, 255, 255) // White background
            };

            bool rendered = false;

            // Render based on component type
            if (component is OriginalCircuit.Altium.Models.Pcb.PcbComponent pcbComponent)
            {
                await renderer.RenderAsync(pcbComponent, memoryStream, options, CancellationToken.None);
                rendered = true;
            }
            else if (component is OriginalCircuit.Altium.Models.Sch.SchComponent schComponent)
            {
                await renderer.RenderAsync(schComponent, memoryStream, options, CancellationToken.None);
                rendered = true;
            }
            else if (component is OriginalCircuit.Altium.Models.Pcb.PcbDocument pcbDoc)
            {
                await renderer.RenderAsync(pcbDoc, memoryStream, options, null, CancellationToken.None);
                rendered = true;
            }
            else if (component is OriginalCircuit.Altium.Models.Sch.SchDocument schDoc)
            {
                await renderer.RenderAsync(schDoc, memoryStream, options, CancellationToken.None);
                rendered = true;
            }

            if (rendered && memoryStream.Length > 0)
            {
                memoryStream.Position = 0;
                currentImage = Image.FromStream(memoryStream);
                pictureBox.Image = currentImage;
                pictureBox.Size = currentImage.Size;
                ZoomToFit();
            }
        }
        catch (Exception ex)
        {
            detailsTextBox.AppendText($"\r\n\r\nRendering error: {ex.Message}");
        }
    }

    private void ZoomIn()
    {
        zoomFactor *= 1.2f;
        ApplyZoom();
    }

    private void ZoomOut()
    {
        zoomFactor /= 1.2f;
        ApplyZoom();
    }

    private void ZoomActual()
    {
        zoomFactor = 1.0f;
        ApplyZoom();
    }

    private void ZoomToFit()
    {
        if (currentImage == null) return;

        float scaleX = (float)imagePanel.ClientSize.Width / currentImage.Width;
        float scaleY = (float)imagePanel.ClientSize.Height / currentImage.Height;
        zoomFactor = Math.Min(scaleX, scaleY) * 0.95f;
        ApplyZoom();
    }

    private void ApplyZoom()
    {
        if (currentImage == null) return;

        int newWidth = (int)(currentImage.Width * zoomFactor);
        int newHeight = (int)(currentImage.Height * zoomFactor);
        pictureBox.Size = new Size(newWidth, newHeight);
        zoomLabel.Text = $"{(int)(zoomFactor * 100)}%";
    }

    private void PictureBox_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Middle || e.Button == MouseButtons.Right)
        {
            isPanning = true;
            lastMousePos = e.Location;
            pictureBox.Cursor = Cursors.Hand;
        }
    }

    private void PictureBox_MouseMove(object? sender, MouseEventArgs e)
    {
        if (isPanning)
        {
            int dx = e.X - lastMousePos.X;
            int dy = e.Y - lastMousePos.Y;
            
            imagePanel.AutoScrollPosition = new Point(
                -imagePanel.AutoScrollPosition.X - dx,
                -imagePanel.AutoScrollPosition.Y - dy
            );
            
            lastMousePos = e.Location;
        }
    }

    private void PictureBox_MouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Middle || e.Button == MouseButtons.Right)
        {
            isPanning = false;
            pictureBox.Cursor = Cursors.Default;
        }
    }

    private void PictureBox_MouseWheel(object? sender, MouseEventArgs e)
    {
        if (e.Delta > 0)
        {
            ZoomIn();
        }
        else if (e.Delta < 0)
        {
            ZoomOut();
        }
    }
}

