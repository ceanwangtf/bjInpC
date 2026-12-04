/*
bjInpCviewer

All rights reserved. Not for commercial use. 
compiling with csc.exe

Source file at https://github.com/ceanwangtf/bjInpC/blob/main/bjInpC.cs
Sample frd file at https://github.com/ceanwangtf/bjInpC/blob/main/ccxC3D10BoxAnalysisStatic.frd
It has 4 result data: DISP, STRE, TOST and ERRO.

includes:
    public MainForm()
    private void BuildDynamicToolStripUI(bjFrdMesh loadedMesh)
    private void DynamicBlockButton_Click(object sender, EventArgs e)
    
    private Bitmap CreateInpFolderIcon()
    private Bitmap CreateFolderIcon()
    private Bitmap CreateFrdFolderIcon()
    private void BtnOpenStl_Click(object sender, EventArgs e)
    private void BtnOpenFrd_Click(object sender, EventArgs e)

    private Bitmap CreateViewIcon(string view)
    private void LoadStlFile(string filePath)
    private void OpenMenuItem_Click(object sender, EventArgs e)
    
    private void SetStandardView(string view)
    private void UpdateToolbarSelection()
    

*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

public class MainForm : Form
{
    //All rights resevied. Not for commercial use. 
    //compiling with csc.exe

    private bjOpenGLViewport glViewport;
    private ToolStripStatusLabel statusLabel;
    private ToolStrip toolStrip;
    private ToolStrip toolStrip1;
    private bjFrdMesh currentFrdMesh;
    private string loadedModelName = "Default Stepped L-Bracket";
    private bool isStlMesh = false;

    // Camera Euler angles (radians) and zoom
    //private double rotX = -0.6154797; // -35.264 deg (True Isometric pitch)
    //private double rotY = -0.7853981; // -45.0 deg (True Isometric yaw)
    //private double zoom = 75.0;

    // Mouse orbit state
    //private bool isDragging = false;
    //private Point lastMousePos;
    private string activeView = "Iso";

    // 3D Solid Model: L-Bracket with chamfered corner (14 vertices, 9 planar faces)
    private Vec3[] vertices;
    private int[][] faces;
    private Color[] faceBaseColors;
    
    public MainForm()
    {
        this.Text = "CalculiX Inp Mesh Viewer V0.2";
        this.Width = 960;
        this.Height = 680;

        //-----------------------------------------------------------------------------------------
        // MenuStrip
        //-----------------------------------------------------------------------------------------
        MenuStrip menuStrip = new MenuStrip();

        // File Menu
        ToolStripMenuItem fileMenu = new ToolStripMenuItem("&File");
        ToolStripMenuItem openMenuItem = new ToolStripMenuItem("&Import CalculiX Mesh (.inp)...");
        openMenuItem.ShortcutKeys = Keys.Control | Keys.O;
        openMenuItem.Click += OpenMenuItem_Click;

        ToolStripMenuItem exitMenuItem = new ToolStripMenuItem("E&xit");
        exitMenuItem.Click += (s, e) => this.Close();

        fileMenu.DropDownItems.Add(openMenuItem);
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add(exitMenuItem);

        // View Menu
        ToolStripMenuItem viewMenu = new ToolStripMenuItem("&View");
        
        ToolStripMenuItem toggleNodesItem = new ToolStripMenuItem("Show &Nodes");
        toggleNodesItem.CheckOnClick = true;
        toggleNodesItem.Checked = false;
        toggleNodesItem.CheckedChanged += (s, e) =>
        {
            glViewport.ShowNodes = toggleNodesItem.Checked;
            glViewport.Invalidate();
        };
        viewMenu.DropDownItems.Add(toggleNodesItem);
        
        ToolStripMenuItem toggleNodeLabelsItem = new ToolStripMenuItem("Show &Node Labels");
        toggleNodeLabelsItem.CheckOnClick = true;
        toggleNodeLabelsItem.Checked = false;
        toggleNodeLabelsItem.CheckedChanged += (s, e) =>
        {
            glViewport.ShowNodeNumbers = toggleNodeLabelsItem.Checked;
            glViewport.Invalidate();
        };
        viewMenu.DropDownItems.Add(toggleNodeLabelsItem);

        menuStrip.Items.Add(fileMenu);
        menuStrip.Items.Add(viewMenu);
        this.MainMenuStrip = menuStrip;
        //-----------------------------------------------------------------------------------------
        //toolStrip
        //-----------------------------------------------------------------------------------------
        toolStrip = new ToolStrip();
        toolStrip.ImageScalingSize = new Size(24, 24);

        // Import STL button
        ToolStripButton btnOpen = new ToolStripButton("Import STL", CreateFolderIcon());
        btnOpen.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        btnOpen.TextImageRelation = TextImageRelation.ImageAboveText;
        btnOpen.Click += BtnOpenStl_Click;
        toolStrip.Items.Add(btnOpen);

        // Import Inp button
        ToolStripButton btnInp = new ToolStripButton("Import Inp", CreateInpFolderIcon());
        btnInp.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        btnInp.TextImageRelation = TextImageRelation.ImageAboveText;
        btnInp.Click += BtnOpenInp_Click;
        toolStrip.Items.Add(btnInp);

        // Import Frd button
        ToolStripButton btnFrd = new ToolStripButton("Import Frd", CreateFrdFolderIcon());
        btnFrd.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
        btnFrd.TextImageRelation = TextImageRelation.ImageAboveText;
        btnFrd.Click += BtnOpenFrd_Click;
        toolStrip.Items.Add(btnFrd);

        toolStrip.Items.Add(new ToolStripSeparator());

        string[] views = { "Front", "Back", "Top", "Bottom", "Left", "Right", "Iso" };

        foreach (string view in views)
        {
            if (view == "Iso")
            {
                toolStrip.Items.Add(new ToolStripSeparator());
            }

            ToolStripButton btn = new ToolStripButton(view, CreateViewIcon(view));
            btn.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
            btn.TextImageRelation = TextImageRelation.ImageAboveText;
            btn.Tag = view;
            string currentView = view;
            btn.Click += (sender, e) => SetStandardView(currentView);
            toolStrip.Items.Add(btn);
        }

        toolStrip.Items.Add(new ToolStripSeparator());

        ToolStripButton btnExit = new ToolStripButton("Exit");
        btnExit.Click += (sender, e) => this.Close();
        toolStrip.Items.Add(btnExit);
        //-----------------------------------------------------------------------------------------
        //toolStrip1
        //-----------------------------------------------------------------------------------------
        // 2. Instantiate and mount the ToolStrip container structure
        toolStrip1 = new ToolStrip();
        toolStrip1.Dock = DockStyle.Top;
        this.Controls.Add(toolStrip1);
        //-----------------------------------------------------------------------------------------
        // Status Bar
        //-----------------------------------------------------------------------------------------
        StatusStrip statusStrip = new StatusStrip();
        statusLabel = new ToolStripStatusLabel("File -> Import CalculiX Mesh (.inp)... | Left-Drag: Orbit | Scroll: Zoom");
        statusStrip.Items.Add(statusLabel);
        //-----------------------------------------------------------------------------------------
        // 3. Instantiate and mount your custom OpenGL viewport render engine
        // OpenGL Viewport (ONLY instantiate once!)
        //-----------------------------------------------------------------------------------------
        glViewport = new bjOpenGLViewport
        {
            Dock = DockStyle.Fill,
            ShowNodes = false,
            //ShowNodeNumbers = true,
            ActiveComponentIndex=0
        };

        //-----------------------------------------------------------------------------------------
        this.Controls.Add(glViewport);
        this.Controls.Add(statusStrip);
        this.Controls.Add(toolStrip);
        this.Controls.Add(menuStrip);
    }
    
    private void BuildDynamicToolStripUI(bjFrdMesh loadedMesh)
    {
        // 1. Clear out old dynamic result buttons/separators (preserves standard file open buttons)
        for (int i = toolStrip1.Items.Count - 1; i >= 0; i--)
        {
            if (toolStrip1.Items[i].Tag is string)
            {
                toolStrip1.Items.RemoveAt(i);
            }
        }

        if (loadedMesh == null || loadedMesh.NodalResults == null) return;

        ToolStripButton defaultButton = null;
        var keysList = new System.Collections.Generic.List<string>(loadedMesh.NodalResults.Keys);

        // 2. Loop through every discovered result block (e.g., DISP, STRE, TOST, ERRO)
        for (int k = 0; k < keysList.Count; k++)
        {
            string blockName = keysList[k];

            // Add a separator bar between blocks (after the first block)
            if (k > 0 && toolStrip1.Items.Count > 0)
            {
                ToolStripSeparator sep = new ToolStripSeparator();
                sep.Tag = "Separator";
                toolStrip1.Items.Add(sep);
            }

                    
            int compCount = 1;
            int parsedCount = 0;
            if (loadedMesh.ResultComponentCounts != null &&
                loadedMesh.ResultComponentCounts.TryGetValue(blockName, out parsedCount) &&
                parsedCount > 0)
            {
                compCount = parsedCount;
            }
            else
            {
                Dictionary<int, float[]> nodeMap;
                if (loadedMesh.NodalResults.TryGetValue(blockName, out nodeMap) && nodeMap != null)
                {
                    // Fallback: infer component count from the first non-null node array
                    foreach (float[] arr in nodeMap.Values)
                    {
                        if (arr != null && arr.Length > 0)
                        {
                            compCount = arr.Length;
                            break;
                        }
                    }
                }
            }        

            if (compCount == 1)
            {
                // Single-component block (e.g., TOST, ERRO): use the block name
                ToolStripButton blockButton = new ToolStripButton();
                blockButton.Text = blockName;
                blockButton.Tag = blockName + ":0";
                blockButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
                blockButton.Click += DynamicBlockButton_Click;
                toolStrip1.Items.Add(blockButton);

                if (defaultButton == null && blockName == "DISP")
                {
                    defaultButton = blockButton;
                }
            }
            else
            {
                // Multi-component block (e.g., DISP, STRE): use ResultComponentNames
                List<string> compNames = null;
                if (loadedMesh.ResultComponentNames != null)
                {
                    loadedMesh.ResultComponentNames.TryGetValue(blockName, out compNames);
                }

                for (int i = 0; i < compCount; i++)
                {
                    string label = (compNames != null && i < compNames.Count && !string.IsNullOrWhiteSpace(compNames[i]))
                        ? compNames[i]
                        : (blockName + "[" + i + "]");

                    ToolStripButton compButton = new ToolStripButton();
                    compButton.Text = label;
                    compButton.Tag = blockName + ":" + i;
                    compButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
                    compButton.Click += DynamicBlockButton_Click;
                    toolStrip1.Items.Add(compButton);

                    if (defaultButton == null && blockName == "DISP" && i == 0)
                    {
                        defaultButton = compButton;
                    }
                }
            }
        }

        // 3. Highlight default button ("DISP" if present, otherwise first dynamic button)
        if (defaultButton != null)
        {
            defaultButton.ForeColor = Color.Blue;
            defaultButton.BackColor = Color.LightGray;
            if (defaultButton.Font != null)
            {
                defaultButton.Font = new Font(defaultButton.Font, FontStyle.Bold);
            }
        }
        else
        {
            foreach (ToolStripItem item in toolStrip1.Items)
            {
                ToolStripButton firstBtn = item as ToolStripButton;
                if (firstBtn != null && firstBtn.Tag is string)
                {
                    firstBtn.ForeColor = Color.Blue;
                    firstBtn.BackColor = Color.LightGray;
                    if (firstBtn.Font != null)
                    {
                        firstBtn.Font = new Font(firstBtn.Font, FontStyle.Bold);
                    }
                    break;
                }
            }
        }
    }
    
    private void DynamicBlockButton_Click(object sender, EventArgs e)
    {
        ToolStripButton clickedButton = sender as ToolStripButton;
        if (clickedButton == null) return;

        string tagStr = clickedButton.Tag as string;
        if (string.IsNullOrEmpty(tagStr) || !tagStr.Contains(":")) return;

        string[] tagParts = tagStr.Split(':');
        string targetBlockName = tagParts[0];
        int componentIndex = int.Parse(tagParts[1]);

        if (currentFrdMesh == null || currentFrdMesh.NodalResults == null) return;

        if (currentFrdMesh.NodalResults.ContainsKey(targetBlockName))
        {
            Console.WriteLine(clickedButton.Text + " selected.");
            Dictionary<int, float[]> dataset = currentFrdMesh.NodalResults[targetBlockName];
            
            // Compute scalar limits
            double minVal = double.MaxValue;
            double maxVal = double.MinValue;

            foreach (var entry in dataset.Values)
            {
                if (entry != null && entry.Length > componentIndex)
                {
                    double val = 0.0;
                    if (targetBlockName == "DISP" && entry.Length >= 3)
                    {
                        val = Math.Sqrt((entry[0] * entry[0]) + (entry[1] * entry[1]) + (entry[2] * entry[2]));
                    }
                    else
                    {
                        val = entry[componentIndex];
                    }
                    
                    if (val < minVal) minVal = val;
                    if (val > maxVal) maxVal = val;
                }
            }

            if (minVal == double.MaxValue) { minVal = 0.0; maxVal = 0.0; }

            // Update viewport state
            glViewport.NodeDisplacements = dataset;
            glViewport.ShowDeformed = (targetBlockName == "DISP");
            glViewport.ActiveComponentIndex = componentIndex; 
            glViewport.SetDataLimits(minVal, maxVal);
            glViewport.Invalidate();

            // --- ADDED: Highlight the Active Button Text ---
            foreach (ToolStripItem item in toolStrip1.Items)
            {
                ToolStripButton btn = item as ToolStripButton;
                if (btn != null && btn.Tag is string)
                {
                    // Reset non-selected dynamic buttons back to standard default styles
                    btn.ForeColor = SystemColors.ControlText; 
                    btn.BackColor = Color.Transparent;
                    if (btn.Font != null)
                    {
                        btn.Font = new Font(btn.Font, FontStyle.Regular);
                    }
                }
            }

            // Apply distinct highlight style directly to the active clicked button
            clickedButton.ForeColor = Color.Blue; // Highlight text color
            clickedButton.BackColor = Color.LightGray; // Subtle backing to make text pop
            if (clickedButton.Font != null)
            {
                clickedButton.Font = new Font(clickedButton.Font, FontStyle.Bold); // Bold font weight
            }
            // -----------------------------------------------
        }
    }
        
    private void BtnOpenStl_Click(object sender, EventArgs e)
    {
        using (OpenFileDialog ofd = new OpenFileDialog())
        {
            ofd.Title = "Import 3D STL Model";
            ofd.Filter = "STL Files (*.stl)|*.stl|All Files (*.*)|*.*";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    LoadStlFile(ofd.FileName);
                    loadedModelName = Path.GetFileName(ofd.FileName);
                    isStlMesh = true;
                    SetStandardView("Iso");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to load STL file:" + ex.Message, "STL Import Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }

    private void BtnOpenInp_Click(object sender, EventArgs e)
    {
        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Title = "Import CalculiX Input File";
            dlg.Filter = "CalculiX / Abaqus Input (*.inp)|*.inp|All files (*.*)|*.*";

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    bjFemMesh mesh = bjFemMesh.LoadFromInp(dlg.FileName);
                    Console.WriteLine("Nodes  : {0}", mesh.Nodes.Count);
                    Console.WriteLine("Elems  : {0}", mesh.Elements.Count);
                    Console.WriteLine("Edges  : {0}", mesh.Edges.Count);
                    Console.WriteLine("Center : ({0}, {1}, {2})", mesh.CenterX, mesh.CenterY, mesh.CenterZ);
                    Console.WriteLine("Scale  : {0}", mesh.Scale);
                    
                    glViewport.SetMesh(mesh);
                    statusLabel.Text = string.Format("Loaded: {0} | Nodes: {1} | Elements: {2} | Edges: {3}",
                        Path.GetFileName(dlg.FileName), mesh.Nodes.Count, mesh.Elements.Count, mesh.Edges.Count);
                        
                    glViewport.SetDataLimits(0.0, 0.0);
                    
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to load .inp file:\n" + ex.Message,
                        "Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    
    }
    
    private void BtnOpenFrd_Click(object sender, EventArgs e)
    {
        using (OpenFileDialog ofd = new OpenFileDialog())
        {
            ofd.Title = "Import Frd result";
            ofd.Filter = "Frd Files (*.frd)|*.frd|All Files (*.*)|*.*";

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    currentFrdMesh = bjFrdMesh.Load(ofd.FileName);
                    
                    glViewport.SetFrdMesh(currentFrdMesh);

                    SetStandardView("Iso");
                    
                    // C. Reconstruct tool bar button toggles dynamically
                    //now
                    BuildDynamicToolStripUI(currentFrdMesh);

                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to load Frd file:" + ex.Message, "Frd Import Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }

    private void LoadStlFile(string filePath)
    {
        byte[] fileBytes = File.ReadAllBytes(filePath);
        if (fileBytes.Length < 84)
            throw new InvalidDataException("File is too small to be a valid STL.");

        List<Vec3> loadedVerts = new List<Vec3>();
        List<int[]> loadedFaces = new List<int[]>();

        // Detect Binary vs ASCII STL:
        // Binary STL has 80-byte header + 4-byte uint32 triangle count + 50 bytes per triangle
        uint triCount = BitConverter.ToUInt32(fileBytes, 80);
        long expectedBinarySize = 84L + (long)triCount * 50L;

        if (expectedBinarySize == fileBytes.Length && triCount > 0)
        {
            // Parse Binary STL
            using (MemoryStream ms = new MemoryStream(fileBytes))
            using (BinaryReader br = new BinaryReader(ms))
            {
                br.ReadBytes(80); // skip header
                uint count = br.ReadUInt32();

                for (uint i = 0; i < count; i++)
                {
                    // Skip facet normal (3 floats), we compute normals from winding
                    br.ReadSingle(); br.ReadSingle(); br.ReadSingle();

                    int baseIdx = loadedVerts.Count;
                    for (int v = 0; v < 3; v++)
                    {
                        float x = br.ReadSingle();
                        float y = br.ReadSingle();
                        float z = br.ReadSingle();
                        // Map CAD Z-up to Viewer Y-up (X -> X, Z -> Y, -Y -> Z)
                        loadedVerts.Add(new Vec3(x, z, -y));
                    }
                    br.ReadUInt16(); // attribute byte count

                    loadedFaces.Add(new int[] { baseIdx, baseIdx + 1, baseIdx + 2 });
                }
            }
        }
        else
        {
            // Parse ASCII STL
            string text = Encoding.ASCII.GetString(fileBytes);
            //string[] lines = text.Split(new[] { '                ', '                ' }, StringSplitOptions.RemoveEmptyEntries);
            string[] lines = text.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            List<Vec3> triVerts = new List<Vec3>(3);

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("vertex ", StringComparison.OrdinalIgnoreCase))
                {
                    string[] parts = line.Split(new[] { ' ', '	' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 4)
                    {
                        double x = double.Parse(parts[1], CultureInfo.InvariantCulture);
                        double y = double.Parse(parts[2], CultureInfo.InvariantCulture);
                        double z = double.Parse(parts[3], CultureInfo.InvariantCulture);
                        // Map CAD Z-up to Viewer Y-up
                        triVerts.Add(new Vec3(x, z, -y));

                        if (triVerts.Count == 3)
                        {
                            int baseIdx = loadedVerts.Count;
                            loadedVerts.Add(triVerts[0]);
                            loadedVerts.Add(triVerts[1]);
                            loadedVerts.Add(triVerts[2]);
                            loadedFaces.Add(new int[] { baseIdx, baseIdx + 1, baseIdx + 2 });
                            triVerts.Clear();
                        }
                    }
                }
            }
        }

        if (loadedFaces.Count == 0)
            throw new InvalidDataException("No triangles found in STL file.");

        // Normalize model: center at origin (0,0,0) and scale to fit unit radius ~1.8
        Vec3 min = loadedVerts[0];
        Vec3 max = loadedVerts[0];
        for (int i = 1; i < loadedVerts.Count; i++)
        {
            Vec3 p = loadedVerts[i];
            if (p.X < min.X) min.X = p.X;
            if (p.Y < min.Y) min.Y = p.Y;
            if (p.Z < min.Z) min.Z = p.Z;
            if (p.X > max.X) max.X = p.X;
            if (p.Y > max.Y) max.Y = p.Y;
            if (p.Z > max.Z) max.Z = p.Z;
        }

        Vec3 center = new Vec3((min.X + max.X) * 0.5, (min.Y + max.Y) * 0.5, (min.Z + max.Z) * 0.5);
        double maxExtent = Math.Max(max.X - min.X, Math.Max(max.Y - min.Y, max.Z - min.Z));
        double scale = maxExtent > 1e-9 ? (3.2 / maxExtent) : 1.0;

        vertices = new Vec3[loadedVerts.Count];
        for (int i = 0; i < loadedVerts.Count; i++)
        {
            vertices[i] = (loadedVerts[i] - center) * scale;
        }

        faces = loadedFaces.ToArray();
        faceBaseColors = new Color[faces.Length];
        Color stlSurfaceColor = Color.FromArgb(95, 175, 245);
        for (int i = 0; i < faces.Length; i++)
        {
            faceBaseColors[i] = stlSurfaceColor;
        }
        
        // Place this at the very bottom of your original LoadStlFile function
        glViewport.SetStlGeometry(vertices, faces, faceBaseColors); // (Assuming your viewport exposes an equivalent array setter method)
        glViewport.SetDataLimits(0.0, 0.0); 
        glViewport.Invalidate();

        //zoom = 95.0;
    }
    
    private Bitmap CreateFolderIcon()
    {
        Bitmap bmp = new Bitmap(24, 24);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            //g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            PointF[] backTab = { new PointF(2, 6), new PointF(9, 6), new PointF(11, 8), new PointF(21, 8), new PointF(21, 19), new PointF(2, 19) };
            PointF[] frontFlap = { new PointF(2, 10), new PointF(22, 10), new PointF(20, 19), new PointF(2, 19) };

            using (Brush backBrush = new SolidBrush(Color.FromArgb(215, 165, 45)))
            using (Brush frontBrush = new SolidBrush(Color.FromArgb(245, 200, 75)))
            using (Pen borderPen = new Pen(Color.FromArgb(90, 70, 20), 1.2f))
            {
                g.FillPolygon(backBrush, backTab);
                g.DrawPolygon(borderPen, backTab);
                g.FillPolygon(frontBrush, frontFlap);
                g.DrawPolygon(borderPen, frontFlap);
            }
        }
        return bmp;
    }

    private Bitmap CreateFrdFolderIcon()
    {
        Bitmap bmp = new Bitmap(24, 24);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            //g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            PointF[] backTab = { new PointF(2, 6), new PointF(9, 6), new PointF(11, 8), new PointF(21, 8), new PointF(21, 19), new PointF(2, 19) };
            PointF[] frontFlap = { new PointF(2, 10), new PointF(22, 10), new PointF(20, 19), new PointF(2, 19) };

            using (Brush backBrush = new SolidBrush(Color.FromArgb(215, 165, 45)))
            using (Brush frontBrush = new SolidBrush(Color.FromArgb(245, 200, 75)))
            using (Pen borderPen = new Pen(Color.FromArgb(90, 70, 20), 1.2f))
            {
                g.FillPolygon(backBrush, backTab);
                g.DrawPolygon(borderPen, backTab);
                g.FillPolygon(frontBrush, frontFlap);
                g.DrawPolygon(borderPen, frontFlap);
            }
        }
        return bmp;
    }
    
    private Bitmap CreateInpFolderIcon()
    {
        Bitmap bmp = new Bitmap(24, 24);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            //g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            PointF[] backTab = { new PointF(2, 6), new PointF(9, 6), new PointF(11, 8), new PointF(21, 8), new PointF(21, 19), new PointF(2, 19) };
            PointF[] frontFlap = { new PointF(2, 10), new PointF(22, 10), new PointF(20, 19), new PointF(2, 19) };

            using (Brush backBrush = new SolidBrush(Color.FromArgb(215, 165, 45)))
            using (Brush frontBrush = new SolidBrush(Color.FromArgb(245, 200, 75)))
            using (Pen borderPen = new Pen(Color.FromArgb(90, 70, 20), 1.2f))
            {
                g.FillPolygon(backBrush, backTab);
                g.DrawPolygon(borderPen, backTab);
                g.FillPolygon(frontBrush, frontFlap);
                g.DrawPolygon(borderPen, frontFlap);
            }
        }
        return bmp;
    }
    
    private Bitmap CreateViewIcon(string view)
    {
        Bitmap bmp = new Bitmap(24, 24);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            //g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            PointF top = new PointF(12, 2);
            PointF topLeft = new PointF(3, 7);
            PointF topRight = new PointF(21, 7);
            PointF center = new PointF(12, 12);
            PointF botLeft = new PointF(3, 17);
            PointF botRight = new PointF(21, 17);
            PointF bottom = new PointF(12, 22);

            PointF[] topFace = { top, topRight, center, topLeft };
            PointF[] leftFace = { topLeft, center, bottom, botLeft };
            PointF[] rightFace = { center, topRight, botRight, bottom };

            Brush baseBrush = new SolidBrush(Color.FromArgb(235, 240, 245));
            Brush highlightBrush = new SolidBrush(Color.FromArgb(0, 120, 215));
            Pen visiblePen = new Pen(Color.FromArgb(50, 50, 50), 1.3f);
            Pen hiddenPen = new Pen(Color.FromArgb(0, 120, 215), 1.6f);
            //hiddenPen.DashStyle = DashStyle.Dash;

            g.FillPolygon(baseBrush, topFace);
            g.FillPolygon(baseBrush, leftFace);
            g.FillPolygon(baseBrush, rightFace);

            if (view == "Iso")
            {
                using (Brush isoTop = new SolidBrush(Color.FromArgb(100, 180, 245)))
                using (Brush isoLeft = new SolidBrush(Color.FromArgb(0, 120, 215)))
                using (Brush isoRight = new SolidBrush(Color.FromArgb(0, 85, 160)))
                {
                    g.FillPolygon(isoTop, topFace);
                    g.FillPolygon(isoLeft, leftFace);
                    g.FillPolygon(isoRight, rightFace);
                }
            }
            else if (view == "Top") g.FillPolygon(highlightBrush, topFace);
            else if (view == "Front") g.FillPolygon(highlightBrush, leftFace);
            else if (view == "Right") g.FillPolygon(highlightBrush, rightFace);

            g.DrawPolygon(visiblePen, topFace);
            g.DrawPolygon(visiblePen, leftFace);
            g.DrawPolygon(visiblePen, rightFace);

            if (view == "Bottom")
            {
                PointF[] bottomFace = { botLeft, bottom, botRight, center };
                g.DrawPolygon(hiddenPen, bottomFace);
            }
            else if (view == "Back")
            {
                PointF[] backRightFace = { top, topRight, botRight, center };
                g.DrawPolygon(hiddenPen, backRightFace);
            }
            else if (view == "Left")
            {
                PointF[] backLeftFace = { top, center, bottom, botLeft };
                g.DrawPolygon(hiddenPen, backLeftFace);
            }
        }
        return bmp;
    }
        
    private void OpenMenuItem_Click(object sender, EventArgs e)
    {
        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Title = "Import CalculiX Input File";
            dlg.Filter = "CalculiX / Abaqus Input (*.inp)|*.inp|All files (*.*)|*.*";

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    bjFemMesh mesh = bjFemMesh.LoadFromInp(dlg.FileName);
                    Console.WriteLine("Nodes  : {0}", mesh.Nodes.Count);
                    Console.WriteLine("Elems  : {0}", mesh.Elements.Count);
                    Console.WriteLine("Edges  : {0}", mesh.Edges.Count);
                    Console.WriteLine("Center : ({0}, {1}, {2})", mesh.CenterX, mesh.CenterY, mesh.CenterZ);
                    Console.WriteLine("Scale  : {0}", mesh.Scale);
                    
                    glViewport.SetMesh(mesh);
                    statusLabel.Text = string.Format("Loaded: {0} | Nodes: {1} | Elements: {2} | Edges: {3}",
                        Path.GetFileName(dlg.FileName), mesh.Nodes.Count, mesh.Elements.Count, mesh.Edges.Count);
                        
                    glViewport.SetDataLimits(0.0, 0.0);
                    
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to load .inp file:\n" + ex.Message,
                        "Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
    
    private void SetStandardView(string view)
    {
        activeView = view;
        switch (view)
        {
            case "Front":  glViewport.SetView(0.0, 0.0); break;
            case "Back":   glViewport.SetView(0.0, Math.PI); break;
            case "Right":  glViewport.SetView(0.0, -Math.PI / 2.0); break;
            case "Left":   glViewport.SetView(0.0, Math.PI / 2.0); break;
            case "Top":    glViewport.SetView(Math.PI / 2.0, 0.0); break;
            case "Bottom": glViewport.SetView(-Math.PI / 2.0, 0.0); break; // Fixed from -Math.PI
            case "Iso":    glViewport.SetView(0.6154797, -Math.PI / 4.0); break;
        }
        UpdateToolbarSelection();
        glViewport.Invalidate();
    }
        
    private void UpdateToolbarSelection()
    {
        foreach (ToolStripItem item in toolStrip.Items)
        {
            ToolStripButton btn = item as ToolStripButton;
            if (btn != null && btn.Tag != null)
            {
                btn.Checked = (btn.Tag.ToString() == activeView);
            }
        }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}


