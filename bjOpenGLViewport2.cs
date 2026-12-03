/*
All rights reserved. Not for commercial use. 
compiling with csc.exe

Source file at https://github.com/ceanwangtf/bjInpC/blob/main/bjOpenGLViewport2.cs

Includes:
    protected override void OnPaint(PaintEventArgs e)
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
        glTranslated(panX, panY, -zoomDistance);
        glRotated(rotX, 1.0, 0.0, 0.0);
        glRotated(rotY, 0.0, 1.0, 0.0);

        // Draw the fixed 2D colorbar overlay right over top of the 3D environment
        if (dataMaxVal != dataMinVal)
        {
            DrawColorbar(Width, Height);
        }

        DrawCoordinateAxes();

        // --- ADDED: Draw Shaded STL Triangles if an STL model is active ---
        if (isRenderingStl && stlVertices != null && stlFaces != null)
        {
            // Enable polygon offsets so wireframe outlines don't suffer from z-fighting artifact layers
            glEnable(GL_POLYGON_OFFSET_FILL);
            glPolygonOffset(1.0f, 1.0f);

            glBegin(GL_TRIANGLES);
            for (int i = 0; i < stlFaces.Length; i++)
            {
                int[] face = stlFaces[i];
                if (face == null || face.Length < 3) continue;

                // Apply surface styling from your color array configurations
                Color c = (stlFaceColors != null && i < stlFaceColors.Length) ? stlFaceColors[i] : Color.LightBlue;
                //glColor3ub(c.R, c.G, c.B);
                glColor3f((float)c.R/255f, (float)c.G/255f, (float)c.B/255f);

                // Render the 3 vertex coordinates making up this specific triangular face
                Vec3 v0 = stlVertices[face[0]];
                Vec3 v1 = stlVertices[face[1]];
                Vec3 v2 = stlVertices[face[2]];

                glVertex3d(v0.X, v0.Y, v0.Z);
                glVertex3d(v1.X, v1.Y, v1.Z);
                glVertex3d(v2.X, v2.Y, v2.Z);
            }
            glEnd();
            glDisable(GL_POLYGON_OFFSET_FILL);
        }
        
        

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
                double sinY = Math.Sin(rotY * Math.PI / 180.0); 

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
                        double projX = rx2 + panX;
                        double projY = ry2 - panY;
                        int pixelX = (int)(halfW + (projX * fovFactor) / (-finalZ));
                        int pixelY = (int)(halfH + (projY * fovFactor) / (-finalZ));
                        if (pixelX > 0 && pixelX < w && pixelY > 0 && pixelY < h)
                        {
                            RenderText(nodeId.ToString(), pixelX + 4, h - pixelY + 4);
                        }
                        //int pixelX = (int)(halfW + (rx2 * fovFactor) / (-finalZ));
                        //int pixelY = (int)(halfH + (ry2 * fovFactor) / (-finalZ));

                        //if (pixelX > 0 && pixelX < w && pixelY > 0 && pixelY < h)
                        //{
                        //    RenderText(nodeId.ToString(), pixelX + 4, h - pixelY + 4);
                        //}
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
    
}