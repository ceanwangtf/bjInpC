/*
All rights reserved. Not for commercial use. 
compiling with csc.exe
Includes:
    public bjOpenGLViewport()

    public void SetView(double newRotX, double newRotY)
    public void SetMesh(bjFemMesh mesh)
    public void SetFrdMesh(bjFrdMesh frd)

    private string MapFrdTypeToInpType(int frdType)
    public void SetDataLimits(double minVal, double maxVal)
    private void ComputeResultBounds()
    private double GetNodeMagnitude(int nodeId)

    protected override void OnHandleCreated(EventArgs e)
    protected override void OnHandleDestroyed(EventArgs e)
    protected override void OnResize(EventArgs e)
    protected override void OnMouseDown(MouseEventArgs e)
    protected override void OnMouseMove(MouseEventArgs e)
    protected override void OnMouseUp(MouseEventArgs e)
    protected override void OnMouseWheel(MouseEventArgs e)

    protected override void OnPaint(PaintEventArgs e)
    private void GetRainbowColor(float value, out float r, out float g, out float b)
    private void RenderText(string text, int x, int y)
    private void DrawColorbar(int width, int height)
    private void ApplyColorMap(double value)
    private void DrawCoordinateAxes()
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

public class bjOpenGLViewport : Control
{
    //All rights reserved. Not for commercial use. 
    //compiling with csc.exe

    // Native Windows OpenGL P/Invoke declarations (zero external DLL dependencies)
    //
    // user32.dll
    //---------------------------------------------------------------------------------------
    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("gdi32.dll")]
    private static extern int ChoosePixelFormat(IntPtr hdc, [In] ref PIXELFORMATDESCRIPTOR ppfd);

    [DllImport("gdi32.dll")]
    private static extern bool SetPixelFormat(IntPtr hdc, int iPixelFormat, [In] ref PIXELFORMATDESCRIPTOR ppfd);

    [DllImport("gdi32.dll")]
    private static extern bool SwapBuffers(IntPtr hdc);

    //opengl32.dll
    //---------------------------------------------------------------------------------------
    [DllImport("opengl32.dll")]
    private static extern void glPushAttrib(uint mask);

    [DllImport("opengl32.dll")]
    private static extern void glPopAttrib();
    
    [DllImport("opengl32.dll")]
    private static extern void glRasterPos2i(int x, int y);

    [DllImport("opengl32.dll")]
    private static extern void glListBase(uint baseList);

    // FIX: Change the third parameter to a byte array so csc.exe marshals ASCII bytes correctly
    [DllImport("opengl32.dll")]
    private static extern void glCallLists(int n, uint type, byte[] lists);

    [DllImport("opengl32.dll")]
    private static extern void glColor3f(float r, float g, float b);
    
    [DllImport("opengl32.dll")]
    private static extern bool wglUseFontBitmaps(IntPtr hdc, uint first, uint count, uint listBase);


    [DllImport("opengl32.dll")]
    private static extern void glPushMatrix();

    [DllImport("opengl32.dll")]
    private static extern void glPopMatrix();

    [DllImport("opengl32.dll")]
    private static extern void glOrtho(double left, double right, double bottom, double top, double zNear, double zFar);

    [DllImport("opengl32.dll")]
    private static extern void glVertex3f(float x, float y, float z);

    [DllImport("opengl32.dll")]
    private static extern void glVertex2i(int x, int y);

    [DllImport("opengl32.dll")]
    private static extern IntPtr wglCreateContext(IntPtr hdc);

    [DllImport("opengl32.dll")]
    private static extern bool wglDeleteContext(IntPtr hglrc);

    [DllImport("opengl32.dll")]
    private static extern bool wglMakeCurrent(IntPtr hdc, IntPtr hglrc);

    [DllImport("opengl32.dll")]
    private static extern void glViewport(int x, int y, int width, int height);

    [DllImport("opengl32.dll")]
    private static extern void glClearColor(float red, float green, float blue, float alpha);

    [DllImport("opengl32.dll")]
    private static extern void glClear(uint mask);

    [DllImport("opengl32.dll")]
    private static extern void glEnable(uint cap);

    [DllImport("opengl32.dll")]
    private static extern void glMatrixMode(uint mode);

    [DllImport("opengl32.dll")]
    private static extern void glLoadIdentity();

    [DllImport("opengl32.dll")]
    private static extern void glFrustum(double left, double right, double bottom, double top, double zNear, double zFar);

    [DllImport("opengl32.dll")]
    private static extern void glTranslated(double x, double y, double z);

    [DllImport("opengl32.dll")]
    private static extern void glRotated(double angle, double x, double y, double z);

    [DllImport("opengl32.dll")]
    private static extern void glBegin(uint mode);

    [DllImport("opengl32.dll")]
    private static extern void glEnd();

    [DllImport("opengl32.dll")]
    private static extern void glVertex3d(double x, double y, double z);

    [DllImport("opengl32.dll")]
    private static extern void glLineWidth(float width);

    [DllImport("opengl32.dll")]
    private static extern void glPointSize(float size);
    
    [DllImport("opengl32.dll")]
    private static extern void glDisable(uint cap);

    [DllImport("opengl32.dll")]
    private static extern void glPolygonOffset(float factor, float units);

    [DllImport("opengl32.dll")]
    private static extern void glNormal3d(double nx, double ny, double nz);

    [DllImport("opengl32.dll")]
    private static extern void glGetDoublev(uint pname, double[] paramsArray);

    [DllImport("opengl32.dll")]
    private static extern void glGetIntegerv(uint pname, int[] paramsArray);

    [DllImport("glu32.dll")]
    private static extern int gluProject(
        double objx, double objy, double objz, 
        double[] modelview, double[] projection, int[] viewport, 
        ref double winx, ref double winy, ref double winz
    );
    

    private const uint GL_TRIANGLES = 0x0004;
    private const uint GL_POLYGON_OFFSET_FILL = 0x8037;

    [StructLayout(LayoutKind.Sequential)]
    private struct PIXELFORMATDESCRIPTOR
    {
        public ushort nSize;
        public ushort nVersion;
        public uint dwFlags;
        public byte iPixelType;
        public byte cColorBits;
        public byte cRedBits;
        public byte cRedShift;
        public byte cGreenBits;
        public byte cGreenShift;
        public byte cBlueBits;
        public byte cBlueShift;
        public byte cAlphaBits;
        public byte cAlphaShift;
        public byte cAccumBits;
        public byte cAccumRedBits;
        public byte cAccumGreenBits;
        public byte cAccumBlueBits;
        public byte cAccumAlphaBits;
        public byte cDepthBits;
        public byte cStencilBits;
        public byte cAuxBuffers;
        public byte iLayerType;
        public byte bReserved;
        public uint dwLayerMask;
        public uint dwVisibleMask;
        public uint dwDamageMask;
    }
    
    //colorbar
    //private float currentMinVal = 0.0f;
    //private float currentMaxVal = 0.0f;
    //private bool showColorbar = true;

    private double dataMinVal = 0.0;
    private double dataMaxVal = 0.0;
    private uint fontListBase = 0;
    private bool fontInitialized = false;

    private const uint PFD_DRAW_TO_WINDOW = 0x00000004;
    private const uint PFD_SUPPORT_OPENGL = 0x00000020;
    private const uint PFD_DOUBLEBUFFER = 0x00000001;
    private const byte PFD_TYPE_RGBA = 0;
    private const uint GL_COLOR_BUFFER_BIT = 0x00004000;
    private const uint GL_DEPTH_BUFFER_BIT = 0x00000100;
    private const uint GL_DEPTH_TEST = 0x0B71;
    private const uint GL_MODELVIEW = 0x1700;
    private const uint GL_PROJECTION = 0x1701;
    private const uint GL_LINES = 0x0001;
    private const uint GL_POINTS = 0x0000;

    private IntPtr hdc = IntPtr.Zero;
    private IntPtr hglrc = IntPtr.Zero;

    private bjFemMesh currentMesh;
    private bjFrdMesh bjfrdMesh;
    private double rotX = -0.6154797; // -35.264 deg (True Isometric pitch)
    private double rotY = -0.7853981; // -45.0 deg (True Isometric yaw)
    private double zoomDistance = 3.5;
    private Point lastMousePos;
    private bool isDragging = false;

    public Dictionary<int, float[]> NodeDisplacements { get; set; }
    public float DisplacementScaleFactor { get; set; }
    public bool ShowDeformed { get; set; }

    public bool ShowNodes { get; set; } 
    public bool ShowNodeNumbers { get; set; }

    public int ActiveComponentIndex { get; set; }
    
    //init
    public bjOpenGLViewport()
    {
        this.SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
      
        // Add your legacy-compatible property initializations here:
        this.DisplacementScaleFactor = 1.0f;
        this.ShowDeformed = false;
        this.NodeDisplacements = new Dictionary<int, float[]>();
    }

    private void ApplyColorMap(double value)
    {
        // Clamp the incoming value strictly between 0 and 1
        double v = Math.Max(0.0, Math.Min(1.0, value));
        
        float r = 0.0f, g = 0.0f, b = 0.0f;

        // Jet / Rainbow color ramp mapping logic
        if (v < 0.25) {
            r = 0.0f;
            g = (float)(4.0 * v);
            b = 1.0f;
        } else if (v < 0.5) {
            r = 0.0f;
            g = 1.0f;
            b = (float)(1.0 - 4.0 * (v - 0.25));
        } else if (v < 0.75) {
            r = (float)(4.0 * (v - 0.5));
            g = 1.0f;
            b = 0.0f;
        } else {
            r = 1.0f;
            g = (float)(1.0 - 4.0 * (v - 0.75));
            b = 0.0f;
        }

        glColor3f(r, g, b);
    }

    public void SetView(double newRotX, double newRotY)
    {
        this.rotX = newRotX;
        this.rotY = newRotY;
        this.Invalidate();
    }

    public void SetMesh(bjFemMesh mesh)
    {
        currentMesh = mesh;
        zoomDistance = 3.5;
        Invalidate();
    }
    
    
    public void SetFrdMesh(bjFrdMesh frd)
    {
        if (frd == null) return;
        bjFemMesh fem = new bjFemMesh();

        // 1. Copy Nodes geometry
        foreach (var kvp in frd.Nodes)
        {
            float[] n = kvp.Value;
            if (n != null && n.Length >= 3)
            {
                fem.Nodes[kvp.Key] = new bjFemNode
                {
                    Id = kvp.Key,
                    X = n[0],
                    Y = n[1],
                    Z = n[2]
                };
            }
        }

        // 2. Copy precomputed element wireframe edges
        foreach (int[] edge in frd.Edges)
        {
            if (edge != null && edge.Length >= 2)
            {
                fem.Edges.Add(Tuple.Create(edge[0], edge[1]));
            }
        }

        // 3. Copy elements and map type tags
        foreach (var el in frd.Elements)
        {
            int typeCode;
            int.TryParse(el.ElementType, out typeCode);
            var femEl = new bjFemElement
            {
                Id = el.Id,
                ElementType = MapFrdTypeToInpType(typeCode)
            };
            femEl.NodeIds.AddRange(el.NodeIds);
            fem.Elements.Add(femEl);
        }

        // 4. Extract and assign the newly parsed Nodal Displacements payload
        // Checks standard CalculiX header permutations ('DISP' block name)
        Dictionary<int, float[]> dispBlock;
        if (frd.NodalResults.TryGetValue("DISP", out dispBlock))
        {
            this.NodeDisplacements = dispBlock;
            this.ShowDeformed = true;
            this.DisplacementScaleFactor = 20.0f; // Scale up default to amplify microscopic strains visibly
        }
        else
        {
            this.NodeDisplacements = new Dictionary<int, float[]>();
            this.ShowDeformed = false;
            this.DisplacementScaleFactor = 1.0f;
        }

        // 5. Compute geometry properties and layout boundaries
        fem.ComputeBoundsAndEdges();
        fem.ComputeSurfaceTriangles();
        this.currentMesh = fem;

        // 6. Recalculate color spectrum limits for shading loops
        this.ComputeResultBounds();

        // 7. Force UI graphics repaint execution
        this.Invalidate();
    }

    private string MapFrdTypeToInpType(int frdType)
    {
    
        // Standard CalculiX .frd element type codes
        switch (frdType)
        {
            case 1: return "C3D8";
            case 2: return "C3D6";
            case 3: return "C3D4";
            case 4: return "C3D20";
            case 5: return "C3D15";
            case 6: return "C3D10";
            case 7: return "S3";
            case 8: return "S6";
            case 9: return "S4";
            case 10: return "S8";
            default: return "";
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        hdc = GetDC(this.Handle);

        var pfd = new PIXELFORMATDESCRIPTOR
        {
            nSize = (ushort)Marshal.SizeOf(typeof(PIXELFORMATDESCRIPTOR)),
            nVersion = 1,
            dwFlags = PFD_DRAW_TO_WINDOW | PFD_SUPPORT_OPENGL | PFD_DOUBLEBUFFER,
            iPixelType = PFD_TYPE_RGBA,
            cColorBits = 24,
            cDepthBits = 24
        };

        int pixelFormat = ChoosePixelFormat(hdc, ref pfd);
        SetPixelFormat(hdc, pixelFormat, ref pfd);

        hglrc = wglCreateContext(hdc);
        wglMakeCurrent(hdc, hglrc);
        glEnable(GL_DEPTH_TEST);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (hglrc != IntPtr.Zero)
        {
            wglMakeCurrent(IntPtr.Zero, IntPtr.Zero);
            wglDeleteContext(hglrc);
            hglrc = IntPtr.Zero;
        }
        if (hdc != IntPtr.Zero)
        {
            ReleaseDC(this.Handle, hdc);
            hdc = IntPtr.Zero;
        }
        base.OnHandleDestroyed(e);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            isDragging = true;
            lastMousePos = e.Location;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (isDragging)
        {
            rotY += (e.X - lastMousePos.X) * 0.5f;
            rotX += (e.Y - lastMousePos.Y) * 0.5f;
            lastMousePos = e.Location;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        isDragging = false;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        zoomDistance -= e.Delta * 0.002;
        if (zoomDistance < 0.3) zoomDistance = 0.3;
        if (zoomDistance > 25.0) zoomDistance = 25.0;
        Invalidate();
    }
    
    public void SetDataLimits(double minVal, double maxVal)
    {
        this.dataMinVal = minVal;
        this.dataMaxVal = maxVal;
    }

    // Call this method inside your existing SetFrdMesh method right after processing node results
    private void ComputeResultBounds()
    {
        if (NodeDisplacements == null || NodeDisplacements.Count == 0)
        {
            dataMinVal = 0.0;
            dataMaxVal = 0.0;
            return;
        }

        double minMag = double.MaxValue;
        double maxMag = double.MinValue;

        foreach (var entry in NodeDisplacements.Values)
        {
            if (entry.Length >= 3)
            {
                // Calculate absolute displacement magnitude: sqrt(dx^2 + dy^2 + dz^2)
                double mag = Math.Sqrt(entry[0] * entry[0] + entry[1] * entry[1] + entry[2] * entry[2]);
                if (mag < minMag) minMag = mag;
                if (mag > maxMag) maxMag = mag;
            }
        }

        dataMinVal = minMag == double.MaxValue ? 0.0 : minMag;
        dataMaxVal = maxMag == double.MinValue ? 0.0 : maxMag;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
    
        base.OnPaint(e);
        if (hglrc == IntPtr.Zero || hdc == IntPtr.Zero)
            return;

        wglMakeCurrent(hdc, hglrc);

        int w = Math.Max(1, this.ClientSize.Width);
        int h = Math.Max(1, this.ClientSize.Height);
        glViewport(0, 0, w, h);

        glClearColor(0.11f, 0.13f, 0.16f, 1.0f);
        glClear(GL_COLOR_BUFFER_BIT | GL_DEPTH_BUFFER_BIT);

        // Set up perspective projection
        glMatrixMode(GL_PROJECTION);
        glLoadIdentity();
        double aspect = (double)w / h;
        double zNear = 0.1;
        double zFar = 100.0;
        double fovRad = 45.0 * Math.PI / 180.0;
        double top = zNear * Math.Tan(fovRad * 0.5);
        double right = top * aspect;
        glFrustum(-right, right, -top, top, zNear, zFar);

        // Set up camera transform
        glMatrixMode(GL_MODELVIEW);
        glLoadIdentity();
        glTranslated(0.0, 0.0, -zoomDistance);
        glRotated(rotX, 1.0, 0.0, 0.0);
        glRotated(rotY, 0.0, 1.0, 0.0);

        // Draw the fixed 2D colorbar overlay right over top of the 3D environment
        DrawColorbar(Width, Height);

        DrawCoordinateAxes();

        if (currentMesh != null && currentMesh.Nodes.Count > 0)
        {
        
            //Console.WriteLine("Drawing {0} edges, Scale={1}, Zoom={2}", currentMesh.Edges.Count, currentMesh.Scale, zoomDistance);

            double cx = currentMesh.CenterX;
            double cy = currentMesh.CenterY;
            double cz = currentMesh.CenterZ;
            double s = currentMesh.Scale;
            //-------------------
            // Draw element edges
            //-------------------
            glLineWidth(1.2f);
            glColor3f(0.25f, 0.85f, 0.95f);
            glBegin(GL_LINES);
            foreach (var edge in currentMesh.Edges)
            {
                bjFemNode n1 = currentMesh.Nodes[edge.Item1];
                bjFemNode n2 = currentMesh.Nodes[edge.Item2];
                //Console.WriteLine("Edge {0}->{1}: ({2},{3},{4}) to ({5},{6},{7})",
                //    n1.Id, n2.Id, n1.X, n1.Y, n1.Z, n2.X, n2.Y, n2.Z);
                //Console.WriteLine("Transformed v1: ({0}, {1}, {2})",
                //    (n1.X - cx) * s, (n1.Y - cy) * s, (n1.Z - cz) * s);
                
                glVertex3d((n1.X - cx) * s, (n1.Y - cy) * s, (n1.Z - cz) * s);
                glVertex3d((n2.X - cx) * s, (n2.Y - cy) * s, (n2.Z - cz) * s);
            }
            glEnd();
            //Console.WriteLine("Finished drawing edges");
            //------------------------------
            // Optionally draw node vertices
            //------------------------------
            if (ShowNodes || currentMesh.Edges.Count == 0)
            {
                glPointSize(4.0f);
                glColor3f(1.0f, 0.75f, 0.2f);
                glBegin(GL_POINTS);
                foreach (var n in currentMesh.Nodes.Values)
                {
                    glVertex3d((n.X - cx) * s, (n.Y - cy) * s, (n.Z - cz) * s);
                }
                glEnd();
            }
            //------------------------------
            // Optionally draw node Numbers
            //------------------------------
            if (ShowNodeNumbers && currentMesh != null && currentMesh.Nodes != null) 
            {
                // --- STEP 1: Snapshot active lighting and color states before changing them ---
                // 0x00000100 = GL_LIGHTING_BIT
                // 0x00000008 = GL_CURRENT_BIT (Preserves color states so ApplyColorMap functions later)
                glPushAttrib(0x00000100 | 0x00000008);

                // 2. Isolate matrix states and swap to 2D Orthographic layout over the window canvas
                glMatrixMode(0x1701); // GL_PROJECTION
                glPushMatrix();
                glLoadIdentity();
                glOrtho(0.0, (double)w, 0.0, (double)h, -100.0, 100.0);

                glMatrixMode(0x1700); // GL_MODELVIEW
                glPushMatrix();
                glLoadIdentity();

                // 3. Disable pipelines that alter flat text rendering layers
                glDisable(0x0B71); // Disable GL_DEPTH_TEST so numbers don't clip behind faces
                glDisable(0x0B50); // Disable GL_LIGHTING

                // 4. Cache angle variables exactly matching your glRotated settings above
                // Cache angle variables exactly matching your glRotated settings above
                double cosX = Math.Cos(rotX * Math.PI / 180.0);
                // --- FIXED: Invert sign to match OpenGL's negative matrix projection rotation direction ---
                double sinX = -Math.Sin(rotX * Math.PI / 180.0); 

                double cosY = Math.Cos(rotY * Math.PI / 180.0);
                // --- FIXED: Invert sign to match OpenGL's negative matrix projection rotation direction ---
                double sinY = -Math.Sin(rotY * Math.PI / 180.0); 
                

                double halfW = w / 2.0;
                double halfH = h / 2.0;
                
                // Extracted directly from your glFrustum calculation pipeline parameters
                double fovFactor = halfH / Math.Tan(45.0 * Math.PI / 360.0); 

                // 5. Project each 3D node coordinate to 2D window pixels
                foreach (var kvp in currentMesh.Nodes)
                {
                    int nodeId = kvp.Key;
                    var node = kvp.Value;

                    // --- FIXED: Dynamically capture deformed structural displacement offsets ---
                    double actualX = node.X;
                    double actualY = node.Y;
                    double actualZ = node.Z;

                    // If the view is configured to show deformation fields and displacements are loaded
                    if (ShowDeformed && NodeDisplacements != null && NodeDisplacements.ContainsKey(nodeId))
                    {
                        float[] disp = NodeDisplacements[nodeId];
                        if (disp != null && disp.Length >= 3)
                        {
                            // Apply displacement scaling vectors directly to the spatial coordinates
                            // Replace 'dispScale' with your global multiplier variable if you feature a dynamic deformation scale slider!
                            double dispScale = 1.0; 
                            actualX += disp[0] * dispScale;
                            actualY += disp[1] * dispScale;
                            actualZ += disp[2] * dispScale;
                        }
                    }

                    
                    // 1. Shift and scale relative to model geometric center (exact match to your glVertex3d loops)
                    double nx = (node.X - currentMesh.CenterX) * currentMesh.Scale;
                    double ny = (node.Y - currentMesh.CenterY) * currentMesh.Scale;
                    double nz = (node.Z - currentMesh.CenterZ) * currentMesh.Scale;

                    // --- FIXED: Swap calculation order to match OpenGL's matrix execution pipeline ---

                    // STEP A: Rotate around X-axis (rotX / Red Axis) FIRST
                    double rx1 = nx;
                    double ry1 = ny * cosX - nz * sinX;
                    double rz1 = ny * sinX + nz * cosX;

                    // STEP B: Rotate around Y-axis (rotY / Green Axis) SECOND using the intermediate points
                    double rx2 = rx1 * cosY + rz1 * sinY;
                    double ry2 = ry1;
                    double rz2 = -rx1 * sinY + rz1 * cosY;

                    // Apply camera translation offset (-zoomDistance) matching your glTranslated call
                    double finalZ = rz2 - zoomDistance;
                    

                    if (finalZ < 0.0)
                    {
                        int pixelX = (int)(halfW + (rx2 * fovFactor) / (-finalZ));
                        int pixelY = (int)(halfH + (ry2 * fovFactor) / (-finalZ));

                        if (pixelX > 0 && pixelX < w && pixelY > 0 && pixelY < h)
                        {
                            RenderText(nodeId.ToString(), pixelX + 4, h - pixelY + 4);
                        }
                    }
                }
                
                // 6. Clean up matrix context layers
                glMatrixMode(0x1701);
                glPopMatrix();
                glMatrixMode(0x1700);
                glPopMatrix();

                // --- STEP 7: Pop attributes to completely restore original material shading and colors ---
                glPopAttrib();
                
                // Explicitly safety re-enable depth buffer rendering layer
                glEnable(0x0B71); 
            }
            //------------------------------
            // Draw Shaded 3D Exterior Faces
            //------------------------------
            if (currentMesh.SurfaceTriangles != null && currentMesh.SurfaceTriangles.Count > 0)
            {
                glEnable(GL_POLYGON_OFFSET_FILL);
                glPolygonOffset(1.0f, 1.0f);

                // Compute camera view direction from rotX/rotY for smooth headlight shading
                double rx = rotX * Math.PI / 180.0;
                double ry = rotY * Math.PI / 180.0;
                
                double lx = Math.Sin(ry) * Math.Cos(rx);
                double ly = -Math.Sin(rx);
                double lz = Math.Cos(ry) * Math.Cos(rx);

                glBegin(GL_TRIANGLES);
                foreach (int[] tri in currentMesh.SurfaceTriangles)
                {
                    bjFemNode n0, n1, n2;
                    if (!currentMesh.Nodes.TryGetValue(tri[0], out n0) ||
                        !currentMesh.Nodes.TryGetValue(tri[1], out n1) ||
                        !currentMesh.Nodes.TryGetValue(tri[2], out n2))
                        continue;

                    double x0 = (n0.X - currentMesh.CenterX) * currentMesh.Scale;
                    double y0 = (n0.Y - currentMesh.CenterY) * currentMesh.Scale;
                    double z0 = (n0.Z - currentMesh.CenterZ) * currentMesh.Scale;

                    double x1 = (n1.X - currentMesh.CenterX) * currentMesh.Scale;
                    double y1 = (n1.Y - currentMesh.CenterY) * currentMesh.Scale;
                    double z1 = (n1.Z - currentMesh.CenterZ) * currentMesh.Scale;

                    double x2 = (n2.X - currentMesh.CenterX) * currentMesh.Scale;
                    double y2 = (n2.Y - currentMesh.CenterY) * currentMesh.Scale;
                    double z2 = (n2.Z - currentMesh.CenterZ) * currentMesh.Scale;

                    // Cross product for face normal
                    double ux = x1 - x0, uy = y1 - y0, uz = z1 - z0;
                    double vx = x2 - x0, vy = y2 - y0, vz = z2 - z0;
                    double nx = uy * vz - uz * vy;
                    double ny = uz * vx - ux * vz;
                    double nz = ux * vy - uy * vx;
                    double len = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    if (len > 1e-12) { nx /= len; ny /= len; nz /= len; }

                    // Headlight diffuse shading (works with zero GL_LIGHTING state setup)
                    double dot = Math.Abs(nx * lx + ny * ly + nz * lz);
                    float shade = (float)(0.30 + 0.70 * dot);

                    // Vertex 0 Color and Position
                    double mag0 = GetNodeMagnitude(n0.Id);
                    ApplyColorMap((mag0 - dataMinVal) / (dataMaxVal - dataMinVal));
                    glVertex3d(x0, y0, z0);

                    // Vertex 1 Color and Position
                    double mag1 = GetNodeMagnitude(n1.Id);
                    ApplyColorMap((mag1 - dataMinVal) / (dataMaxVal - dataMinVal));
                    glVertex3d(x1, y1, z1);

                    // Vertex 2 Color and Position
                    double mag2 = GetNodeMagnitude(n2.Id);
                    ApplyColorMap((mag2 - dataMinVal) / (dataMaxVal - dataMinVal));
                    glVertex3d(x2, y2, z2);                    
                }
                glEnd();

                glDisable(GL_POLYGON_OFFSET_FILL);
            }
        }

        SwapBuffers(hdc);
    }
    
    private void GetRainbowColor(float value, out float r, out float g, out float b)
    {
        value = Math.Max(0.0f, Math.Min(1.0f, value)); // Clamp input
        r = Math.Max(0.0f, Math.Min(1.0f, 4.0f * value - 2.0f));
        g = Math.Max(0.0f, Math.Min(1.0f, 2.0f - Math.Abs(4.0f * value - 2.0f)));
        b = Math.Max(0.0f, Math.Min(1.0f, 2.0f - 4.0f * value));
    }

    private void RenderText(string text, int x, int y)
    {
        if (string.IsNullOrEmpty(text)) return;

        // Initialize standard Windows system display lists if not yet set up
        if (!fontInitialized)
        {
            IntPtr cleanHdc = GetDC(this.Handle); // Pull handle dynamically from window
            fontListBase = 1000; 
            wglUseFontBitmaps(cleanHdc, 32, 96, fontListBase); 
            fontInitialized = true;
        }
        if (fontInitialized)
        {
            // Set the active rendering color to pure white
            glColor3f(1.0f, 1.0f, 1.0f);

            glRasterPos2i(x, y); // Position the drawing cursor in screen pixels
            glListBase(fontListBase - 32);

            // --- FIX: Convert string to ASCII byte array to resolve CS1502 and CS1503 ---
            byte[] asciiBytes = System.Text.Encoding.ASCII.GetBytes(text);
            glCallLists(asciiBytes.Length, 0x1401, asciiBytes); 
            // ----------------------------------------------------------------------------
        }
    }
    
    private void DrawColorbar(int width, int height)
    {
        // 1. Temporarily switch OpenGL context matrix layout to 2D Orthographic overlay
        glMatrixMode(0x1701); // GL_PROJECTION
        glPushMatrix();
        glLoadIdentity();
        glOrtho(0.0, (double)width, 0.0, (double)height, -1.0, 1.0);

        glMatrixMode(0x1700); // GL_MODELVIEW
        glPushMatrix();
        glLoadIdentity(); 

        glDisable(0x0B71); // Disable GL_DEPTH_TEST

        // 2. Define dimensions (Right edge anchor)
        int barWidth = 20;
        int barHeight = (int)(height * 0.5);   // 50% of window screen height
        int startX = width - barWidth - 80;    // Increased padding to 80px to accommodate texts comfortably
        int startY = (height - barHeight) / 2; // Vertically centered

        // 3. Render continuous vertical color strips
        glBegin(0x0008); // GL_QUAD_STRIP
        float r, g, b;
        int segments = 32;
        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            GetRainbowColor(t, out r, out g, out b);

            float currentY = (float)startY + (t * barHeight);

            glColor3f(r, g, b);
            glVertex3f((float)startX, currentY, 0.0f);
            glVertex3f((float)(startX + barWidth), currentY, 0.0f);
        }
        glEnd();

        // 4. Draw a solid black boundary ring layout around the bar
        glColor3f(0.0f, 0.0f, 0.0f);
        glLineWidth(1.0f);
        glBegin(0x0002); // GL_LINE_LOOP
        glVertex3f((float)startX, (float)startY, 0.0f);
        glVertex3f((float)(startX + barWidth), (float)startY, 0.0f);
        glVertex3f((float)(startX + barWidth), (float)(startY + barHeight), 0.0f);
        glVertex3f((float)startX, (float)(startY + barHeight), 0.0f);
        glEnd();

        // 5. Output Numeric Data Values dynamically alongside the segments
        // Formatted cleanly in FEA standard engineering scientific notation (e.g., 1.234e-03)
        string minText = dataMinVal.ToString("e3", CultureInfo.InvariantCulture);
        string midText = ((dataMinVal + dataMaxVal) * 0.5).ToString("e3", CultureInfo.InvariantCulture);
        string maxText = dataMaxVal.ToString("e3", CultureInfo.InvariantCulture);

        int textX = startX + barWidth + 8; // Offset numbers 8px to the right of the bar

        RenderText(maxText, textX, startY + barHeight - 5); // Max value at top
        RenderText(midText, textX, startY + (barHeight / 2) - 5); // Mid value at center
        RenderText(minText, textX, startY - 5); // Min value at bottom

        // 6. Restore matrix stack variables seamlessly back to normal
        glEnable(0x0B71); 
        glMatrixMode(0x1701);
        glPopMatrix();
        glMatrixMode(0x1700);
        glPopMatrix();
    }
    
    private double GetNodeMagnitude(int nodeId)
    {
        float[] vec; // Declared explicitly for backwards compatibility 
        if (NodeDisplacements != null && NodeDisplacements.TryGetValue(nodeId, out vec) && vec.Length >= 3)
        {
            return Math.Sqrt(vec[0] * vec[0] + vec[1] * vec[1] + vec[2] * vec[2]);
        }
        return 0.0;
    }

    private void DrawCoordinateAxes()
    {
        glLineWidth(2.0f);
        glBegin(GL_LINES);
        // X axis (Red)
        glColor3f(0.9f, 0.25f, 0.25f);
        glVertex3d(0, 0, 0);
        glVertex3d(0.35, 0, 0);
        // Y axis (Green)
        glColor3f(0.25f, 0.9f, 0.25f);
        glVertex3d(0, 0, 0);
        glVertex3d(0, 0.35, 0);
        // Z axis (Blue)
        glColor3f(0.3f, 0.55f, 1.0f);
        glVertex3d(0, 0, 0);
        glVertex3d(0, 0, 0.35);
        glEnd();
    }
    
}

