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

public partial class bjOpenGLViewport : Control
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
}

