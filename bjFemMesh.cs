/*
All rights reserved. Not for commercial use. 
compiling with csc.exe

Source file at https://github.com/ceanwangtf/bjInpC/blob/main/bjFemMesh.cs

Includes:
    public bjFemMesh()

    public static bjFemMesh LoadFromInp(string filePath)

    public void ComputeBoundsAndEdges()
    private void AddEdge(HashSet<long> set, int a, int b)

    public void ComputeSurfaceTriangles()
    private static string ExtractParameter(string headerLine, string paramName)

    private static double ParseDouble(string text)

*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

//All rights reserved. Not for commercial use. 
//compiling with csc.exe
public struct Vec3
{
    
    public double X, Y, Z;
    public Vec3(double x, double y, double z) { X = x; Y = y; Z = z; }

    public static Vec3 operator +(Vec3 a, Vec3 b) { return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
    public static Vec3 operator -(Vec3 a, Vec3 b) { return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
    public static Vec3 operator *(Vec3 a, double s) { return new Vec3(a.X * s, a.Y * s, a.Z * s); }

    public static Vec3 Cross(Vec3 a, Vec3 b)
    {
        return new Vec3(
            a.Y * b.Z - a.Z * b.Y,
            a.Z * b.X - a.X * b.Z,
            a.X * b.Y - a.Y * b.X
        );
    }

    public static double Dot(Vec3 a, Vec3 b)
    {
        return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    }

    public Vec3 Normalize()
    {
        double len = Math.Sqrt(X * X + Y * Y + Z * Z);
        return len > 1e-9 ? new Vec3(X / len, Y / len, Z / len) : new Vec3(0, 0, 0);
    }
}

//All rights reserved. Not for commercial use. 
//compiling with csc.exe

public class bjFemNode
{
    public int Id { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
}

//All rights reserved. Not for commercial use. 
//compiling with csc.exe
public class bjFemElement
{
    public int Id { get; set; }
    public string ElementType { get; set; }
    public List<int> NodeIds { get; set; }
    public bjFemElement()
    {
        NodeIds = new List<int>();
    }
}

public class bjFemMesh
{
    public Dictionary<int, bjFemNode> Nodes { get; private set;}
    public List<bjFemElement> Elements { get; private set; } 

    // Normalized bounding center and scale for camera framing
    public double CenterX { get; private set; }
    public double CenterY { get; private set; }
    public double CenterZ { get; private set; }
    public double Scale { get; private set; }
    
    // Deduplicated wireframe edges as pairs of node IDs
    public List<Tuple<int, int>> Edges { get; private set;  } 
    public List<int[]> SurfaceTriangles { get; private set; }

    public bjFemMesh()
    {
        Nodes = new Dictionary<int, bjFemNode>();
        Elements = new List<bjFemElement>();
        Scale = 1.0;
        Edges = new List<Tuple<int, int>>();
        SurfaceTriangles = new List<int[]>();        
    }

    public static bjFemMesh LoadFromInp(string filePath)
    {
        var mesh = new bjFemMesh();
        string currentSection = "";
        string currentElementType = "";
        bjFemElement pendingElement = null;

        foreach (string rawLine in File.ReadLines(filePath))
        {
            string line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith("**"))
                continue;

            if (line.StartsWith("*"))
            {
                pendingElement = null;
                string upperLine = line.ToUpperInvariant();

                if (upperLine.StartsWith("*NODE"))
                {
                    currentSection = "NODE";
                }
                else if (upperLine.StartsWith("*ELEMENT"))
                {
                    currentSection = "ELEMENT";
                    currentElementType = ExtractParameter(line, "TYPE");
                }
                else
                {
                    currentSection = "";
                }
                continue;
            }

            if (currentSection == "NODE")
            {
                string[] parts = line.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                int nodeId;
                if (parts.Length >= 4 && int.TryParse(parts[0].Trim(), out nodeId))
                {
                    mesh.Nodes[nodeId] = new bjFemNode
                    {
                        Id = nodeId,
                        X = ParseDouble(parts[1]),
                        Y = ParseDouble(parts[2]),
                        Z = ParseDouble(parts[3])
                    };
                }
            }
            else if (currentSection == "ELEMENT")
            {
                bool endsWithComma = line.EndsWith(",");
                string[] parts = line.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0)
                    continue;

                int elemId;    
                if (pendingElement != null)
                {
                    int nid;
                    for (int i = 0; i < parts.Length; i++)
                    {
                        if (int.TryParse(parts[i].Trim(), out nid))
                            pendingElement.NodeIds.Add(nid);
                    }
                    if (!endsWithComma)
                        pendingElement = null;
                }
                else if (int.TryParse(parts[0].Trim(), out elemId))
                {
                    var elem = new bjFemElement
                    {
                        Id = elemId,
                        ElementType = currentElementType
                    };

                    int nid;
                    for (int i = 1; i < parts.Length; i++)
                    {
                        if (int.TryParse(parts[i].Trim(), out nid))
                            elem.NodeIds.Add(nid);
                    }

                    mesh.Elements.Add(elem);
                    if (endsWithComma)
                        pendingElement = elem;
                }
            }
        }

        mesh.ComputeBoundsAndEdges();
        mesh.ComputeSurfaceTriangles();
        return mesh;
    }

    public void ComputeBoundsAndEdges()
    {
        if (Nodes.Count == 0)
            return;

        double minX = double.MaxValue, maxX = double.MinValue;
        double minY = double.MaxValue, maxY = double.MinValue;
        double minZ = double.MaxValue, maxZ = double.MinValue;

        foreach (var n in Nodes.Values)
        {
            if (n.X < minX) minX = n.X;
            if (n.X > maxX) maxX = n.X;
            if (n.Y < minY) minY = n.Y;
            if (n.Y > maxY) maxY = n.Y;
            if (n.Z < minZ) minZ = n.Z;
            if (n.Z > maxZ) maxZ = n.Z;
        }

        CenterX = 0.5 * (minX + maxX);
        CenterY = 0.5 * (minY + maxY);
        CenterZ = 0.5 * (minZ + maxZ);

        double dx = maxX - minX;
        double dy = maxY - minY;
        double dz = maxZ - minZ;
        double maxExtent = Math.Max(dx, Math.Max(dy, dz));
        Scale = maxExtent > 1e-12 ? 2.0 / maxExtent : 1.0;

        // Build unique wireframe edge list based on standard CalculiX/Abaqus element topology
        var uniqueEdges = new HashSet<long>();
        foreach (var el in Elements)
        {
            string t = (el.ElementType ?? "").ToUpperInvariant();
            var n = el.NodeIds;

            if ((t.StartsWith("C3D8") || t.StartsWith("C3D20")) && n.Count >= 8)
            {
                // Hexahedron corner edges (nodes 0..7)
                int[,] hexEdges = {
                    {0,1}, {1,2}, {2,3}, {3,0},
                    {4,5}, {5,6}, {6,7}, {7,4},
                    {0,4}, {1,5}, {2,6}, {3,7}
                };
                for (int i = 0; i < 12; i++)
                    AddEdge(uniqueEdges, n[hexEdges[i, 0]], n[hexEdges[i, 1]]);
            }
            else if ((t.StartsWith("C3D4") || t.StartsWith("C3D10")) && n.Count >= 4)
            {
                // Tetrahedron corner edges (nodes 0..3)
                int[,] tetEdges = {
                    {0,1}, {1,2}, {2,0},
                    {0,3}, {1,3}, {2,3}
                };
                for (int i = 0; i < 6; i++)
                    AddEdge(uniqueEdges, n[tetEdges[i, 0]], n[tetEdges[i, 1]]);
            }
            else if ((t.StartsWith("C3D6") || t.StartsWith("C3D15")) && n.Count >= 6)
            {
                // Wedge / Prism corner edges (nodes 0..5)
                int[,] wedgeEdges = {
                    {0,1}, {1,2}, {2,0},
                    {3,4}, {4,5}, {5,3},
                    {0,3}, {1,4}, {2,5}
                };
                for (int i = 0; i < 9; i++)
                    AddEdge(uniqueEdges, n[wedgeEdges[i, 0]], n[wedgeEdges[i, 1]]);
            }
            
            else if ((t.StartsWith("S4") || t.StartsWith("S8") || t.StartsWith("CPS4") || t.StartsWith("CPE4")) && n.Count >= 4)
            {
                // Quad shell/2D corner edges
                AddEdge(uniqueEdges, n[0], n[1]);
                AddEdge(uniqueEdges, n[1], n[2]);
                AddEdge(uniqueEdges, n[2], n[3]);
                AddEdge(uniqueEdges, n[3], n[0]);
            }
            else if ((t.StartsWith("S3") || t.StartsWith("S6") || t.StartsWith("CPS3") || t.StartsWith("CPE3")) && n.Count >= 3)
            {
                // Triangle shell/2D corner edges
                AddEdge(uniqueEdges, n[0], n[1]);
                AddEdge(uniqueEdges, n[1], n[2]);
                AddEdge(uniqueEdges, n[2], n[0]);
            }
            else if (n.Count >= 2)
            {
                // Fallback polygon/beam loop
                for (int i = 0; i < n.Count; i++)
                    AddEdge(uniqueEdges, n[i], n[(i + 1) % n.Count]);
            }
        }
    }

    private void AddEdge(HashSet<long> set, int a, int b)
    {
        if (a == b || !Nodes.ContainsKey(a) || !Nodes.ContainsKey(b))
            return;

        int lo = Math.Min(a, b);
        int hi = Math.Max(a, b);
        long key = ((long)lo << 32) | (uint)hi;
        if (set.Add(key))
            Edges.Add(Tuple.Create(lo, hi));
    }

    public void ComputeSurfaceTriangles()
    {
        SurfaceTriangles.Clear();
        var faceCounts = new Dictionary<string, int>();
        var faceNodes = new Dictionary<string, int[]>();

        Action<int[]> addFace = (nodes) =>
        {
            int[] sorted = (int[])nodes.Clone();
            Array.Sort(sorted);
            string key = string.Join("_", sorted);

            if (faceCounts.ContainsKey(key))
                faceCounts[key]++;
            else
            {
                faceCounts[key] = 1;
                faceNodes[key] = nodes;
            }
        };

        foreach (var el in Elements)
        {
            string t = (el.ElementType ?? "").ToUpperInvariant();
            var n = el.NodeIds;

            // --- FIXED: Validated CalculiX / Abaqus canonical face topologies ---
            if ((t.StartsWith("C3D8") || t.StartsWith("C3D20")) && n.Count >= 8)
            {
                // --- EXACT CONTINUOUS COUNTER-CLOCKWISE HEXAHEDRAL LOOP MAPPINGS ---
                addFace(new[] { n[0], n[3], n[2], n[1] }); // Face 1 (Bottom Shell)
                addFace(new[] { n[4], n[5], n[6], n[7] }); // Face 2 (Top Shell)
                addFace(new[] { n[0], n[1], n[5], n[4] }); // Face 3 (Front Surface Panel)
                addFace(new[] { n[1], n[2], n[6], n[5] }); // Face 4 (Right Surface Panel)
                addFace(new[] { n[2], n[3], n[7], n[6] }); // Face 5 (Back Surface Panel)
                addFace(new[] { n[3], n[0], n[4], n[7] }); // Face 6 (Left Surface Panel)
            }
            else if ((t.StartsWith("C3D4") || t.StartsWith("C3D10")) && n.Count >= 4)
            {
                addFace(new[] { n[0], n[1], n[2] });
                addFace(new[] { n[0], n[2], n[3] });
                addFace(new[] { n[1], n[3], n[2] });
                addFace(new[] { n[0], n[3], n[1] });
            }
            else if ((t.StartsWith("C3D6") || t.StartsWith("C3D15")) && n.Count >= 6)
            {
                // --- EXACT CONFORMAL WEDG/PRISM FACE SEQUENCES FOR CALCULIX ---
                addFace(new[] { n[0], n[2], n[1] });         // Face 1: Triangular Base 1 (1-3-2)
                addFace(new[] { n[3], n[4], n[5] });         // Face 2: Triangular Base 2 (4-5-6)
                addFace(new[] { n[0], n[1], n[4], n[3] });   // Face 3: Quad Side 1      (1-2-5-4)
                addFace(new[] { n[1], n[2], n[5], n[4] });   // Face 4: Quad Side 2      (2-3-6-5)
                addFace(new[] { n[2], n[0], n[3], n[5] });   // Face 5: Quad Side 3      (3-1-4-6)
            }
            else if ((t.StartsWith("S4") || t.StartsWith("S8") || t.StartsWith("CPS4") || t.StartsWith("CPE4")) && n.Count >= 4)
            {
                SurfaceTriangles.Add(new[] { n[0], n[1], n[2] });
                SurfaceTriangles.Add(new[] { n[0], n[2], n[3] });
            }
            else if ((t.StartsWith("S3") || t.StartsWith("S6") || t.StartsWith("CPS3") || t.StartsWith("CPE3")) && n.Count >= 3)
            {
                SurfaceTriangles.Add(new[] { n[0], n[1], n[2] });
            }
        }

        // Keep only exterior boundary faces (count == 1) so internal faces are culled
        // Keep only exterior boundary faces (count == 1) so internal faces are culled
        foreach (var kvp in faceCounts)
        {
            if (kvp.Value == 1)
            {
                int[] f = faceNodes[kvp.Key];
                if (f.Length == 3)
                {
                    SurfaceTriangles.Add(f);
                }
                else if (f.Length == 4)
                {
                    // Clean quad splitting structure that ensures planar surface generation
                    SurfaceTriangles.Add(new[] { f[0], f[1], f[2] });
                    SurfaceTriangles.Add(new[] { f[0], f[2], f[3] });
                }
            }
        }
    }
    
    private static string ExtractParameter(string headerLine, string paramName)
    {
        foreach (string token in headerLine.Split(','))
        {
            string trimmed = token.Trim();
            int eqIndex = trimmed.IndexOf('=');
            if (eqIndex > 0)
            {
                string key = trimmed.Substring(0, eqIndex).Trim();
                if (string.Equals(key, paramName, StringComparison.OrdinalIgnoreCase))
                    return trimmed.Substring(eqIndex + 1).Trim();
            }
        }
        return "UNKNOWN";
    }

    private static double ParseDouble(string text)
    {
        string normalized = text.Trim().Replace('D', 'E').Replace('d', 'e');
        double val;
        double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out val);
        return val;
    }
}

