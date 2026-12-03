/*
All rights reserved. Not for commercial use. 
compiling with csc.exe

Source file at https://github.com/ceanwangtf/bjInpC/blob/main/bjOpenGLViewport1.cs

Includes:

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

public partial class bjOpenGLViewport : Control
{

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
        //this.rotX = newRotX;
        //this.rotY = newRotY;
        //this.Invalidate();
        // Convert radians from SetStandardView to degrees for glRotated(rotX/rotY, ...)
        rotX = newRotX * 180.0 / Math.PI;
        rotY = newRotX * 180.0 / Math.PI;
        panX = 0.0f;
        panY = 0.0f;
        Invalidate();        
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

    public void SetStlGeometry(Vec3[] vertices, int[][] faces, Color[] colors)
    {
        this.stlVertices = vertices;
        this.stlFaces = faces;
        this.stlFaceColors = colors;
        
        // Clear out any active FEM finite element model meshes to avoid mixing views
        this.currentMesh = null; 
        this.isRenderingStl = (vertices != null && faces != null);
        
        // Force viewport to completely clear and redraw the new STL data
        this.Invalidate();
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
    else if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Middle)
    {
        isPanning = true;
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
    else if (isPanning)
    {
        // Scale pan sensitivity relative to current zoomDistance
        float panSpeed = (float)(zoomDistance * 0.002);
        panX += (e.X - lastMousePos.X) * panSpeed;
        panY -= (e.Y - lastMousePos.Y) * panSpeed; // Invert Y because screen Y goes down, OpenGL Y goes up
        lastMousePos = e.Location;
        Invalidate();
    }
}

protected override void OnMouseUp(MouseEventArgs e)
{
    base.OnMouseUp(e);
    if (e.Button == MouseButtons.Left)
        isDragging = false;
    else if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Middle)
        isPanning = false;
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

