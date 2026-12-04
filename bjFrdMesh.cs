/*
All rights reserved. Not for commercial use. 
compiling with csc.exe

Source file at https://github.com/ceanwangtf/bjInpC/blob/main/bjFrdMesh.cs

Includes:

    public ICollection<string> GetDiscoveredResultBlocks()
    public IEnumerable<string> GetAvailableResultBlocks()
    public float[] GetNodalResult(string blockName, int nodeId)
    public static bjFrdMesh Load(string path)
    private static void FlushElement(bjFrdMesh mesh, int elemType, List<int> n)
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

public class bjFrdMesh
{
    public Dictionary<int, float[]> Nodes = new Dictionary<int, float[]>();
    public List<bjFemElement> Elements = new List<bjFemElement>();
    public List<int[]> Edges = new List<int[]>();
    public float[] Center = new float[3];
    public float Radius = 1.0f;
    // 1. Declare the private backing field and initialize it directly
    private Dictionary<string, Dictionary<int, float[]>> _nodalResults = new Dictionary<string, Dictionary<int, float[]>>();
    private Dictionary<string, int> _resultComponentCounts = new Dictionary<string, int>();
    public Dictionary<string, int> ResultComponentCounts { get { return _resultComponentCounts; } }
    
    private Dictionary<string, List<string>> _resultComponentNames = new Dictionary<string, List<string>>();
    public Dictionary<string, List<string>> ResultComponentNames { get { return _resultComponentNames; } }    

    // 2. Expose it via a public read-only property
    public Dictionary<string, Dictionary<int, float[]>> NodalResults
    {
        get { return _nodalResults; }
    }

    public ICollection<string> GetDiscoveredResultBlocks()
    {
        return _nodalResults.Keys;
    }

    public IEnumerable<string> GetAvailableResultBlocks()
    {
        return _nodalResults.Keys;
    }

    public float[] GetNodalResult(string blockName, int nodeId)
    {
        Dictionary<int, float[]> block;
        if (_nodalResults.TryGetValue(blockName.ToUpperInvariant(), out block))
        {
            float[] res;
            if (block.TryGetValue(nodeId, out res))
                return res;
        }
        return null;
    }
    
    public static bjFrdMesh Load(string path)
    {
        var mesh = new bjFrdMesh();
        string[] lines = File.ReadAllLines(path);
        int mode = 0;
        int currentElemType = 0;
        var currentNodes = new List<int>();
        string currentBlockName = ""; // Track active nodal results block name
        int currentComponentCount = 0;        

        int activeResultNodeId = -1;
        List<float> accumulatedValues = new List<float>();

        float[] min = { float.MaxValue, float.MaxValue, float.MaxValue };
        float[] max = { float.MinValue, float.MinValue, float.MinValue };

        foreach (string line in lines)
        {
            if (line.Length < 3) continue;
            
            string header = line.Substring(0, Math.Min(6, line.Length)).Trim();
            
            if (header == "2C" || header.StartsWith("2C") ||
                header == "3C" || header.StartsWith("3C") ||
                header == "100C" || header.StartsWith("100C"))
            {
                if (mode == 3 && currentNodes.Count > 0)
                {
                    FlushElement(mesh, currentElemType, currentNodes);
                    currentNodes.Clear();
                }
            }
            // 1. Intercept state markers and mode switch definitions
            if (header == "2C" || header.StartsWith("2C")) { mode = 2; continue; }
            
            if (header == "3C" || header.StartsWith("3C")) { mode = 3; continue; }
            
            if (header == "100C" || header.StartsWith("100C"))
            {
                mode = 100;
                
                // Default placeholder until the ' -4' line provides the real name
                currentBlockName = "UNKNOWN"; 
                
                if (line.Length >= 11)
                {
                    currentBlockName = line.Substring(6, Math.Min(6, line.Length - 6)).Trim().ToUpperInvariant();
                }
                else
                {
                    currentBlockName = line.Substring(4).Trim().ToUpperInvariant();
                }
                
                if (!mesh._nodalResults.ContainsKey(currentBlockName))
                {
                    mesh._nodalResults[currentBlockName] = new Dictionary<int, float[]>();
                }
                
                //Console.WriteLine("mode = 100");
                continue;
            }

            // catch ' -4' and rename the dataset
            // Inside the "-4" header block
            if (header == "-4" || header.StartsWith("-4"))
            {
                if (line.Length >= 9)
                {
                    string realName = line.Substring(5, Math.Min(8, line.Length - 5)).Trim().ToUpperInvariant();

                    // Parse component count (e.g., "6" in "-4  STRESS      6    1")
                    // In standard .frd format, component count sits around columns 14-18 (index 13, width 5),
                    // or right after the dataset name token.
                    int compCount = 0;
                    if (line.Length > 13)
                    {
                        string compStr = line.Substring(13, Math.Min(5, line.Length - 13)).Trim();
                        int.TryParse(compStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out compCount);
                    }

                    if (compCount <= 0)
                    {
                        // Fallback token parse if spacing differs
                        string[] tokens = line.Substring(4).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                        if (tokens.Length >= 2)
                        {
                            int.TryParse(tokens[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out compCount);
                        }
                    }

                    if (!string.IsNullOrEmpty(realName))
                    {
                        if (currentBlockName != realName)
                        {
                            if (mesh._nodalResults.ContainsKey(currentBlockName))
                            {
                                var data = mesh._nodalResults[currentBlockName];
                                mesh._nodalResults.Remove(currentBlockName);
                                mesh._nodalResults[realName] = data;
                            }
                            else if (!mesh._nodalResults.ContainsKey(realName))
                            {
                                mesh._nodalResults[realName] = new Dictionary<int, float[]>();
                            }

                            currentBlockName = realName;
                            Console.WriteLine("Updated currentBlockName to: " + currentBlockName);
                        }

                        if (compCount > 0)
                        {
                            currentComponentCount = compCount;
                            mesh._resultComponentCounts[realName] = compCount;
                        }
                    }
                }
                continue;
            }            
            
            if (header == "-5" || header.StartsWith("-5"))
            {
                if (!string.IsNullOrEmpty(currentBlockName) && line.Length > 5)
                {
                    string compName = line.Substring(5, Math.Min(8, line.Length - 5)).Trim().ToUpperInvariant();
                    if (!string.IsNullOrEmpty(compName))
                    {
                        if (!mesh._resultComponentNames.ContainsKey(currentBlockName))
                        {
                            mesh._resultComponentNames[currentBlockName] = new List<string>();
                        }
                        mesh._resultComponentNames[currentBlockName].Add(compName);
                    }
                }
                continue;
            }
            
            if (header == "-3")
            {
                if (mode == 3)
                {
                    FlushElement(mesh, currentElemType, currentNodes);
                    currentNodes.Clear();
                }
                mode = 0;
                continue;
            }

            // 2. Process active block mode payloads
            else if (mode == 2 && header == "-1")
            {
                try
                {
                    // -1      1028-5.00000E-08 1.08333E+00 6.25000E-02
                    // 1. Isolate the token segments cleanly based on rigid .frd column allocations
                    // Format layout: Node ID (cols 3-12), X (cols 13-24), Y (cols 25-36), Z (cols 37-48)
                    string idStr = line.Substring(3, Math.Min(10, line.Length - 3)).Trim();
                    if (idStr=="1667") {Console.WriteLine(idStr);}
                    
                    int id;
                    if (int.TryParse(idStr, out id))
                    {
                        if (idStr=="1667") {Console.WriteLine("id = {0}",id);}
                        string xStr = line.Substring(13, Math.Min(12, line.Length - 13)).Trim();
                        string yStr = (line.Length > 25) ? line.Substring(25, Math.Min(12, line.Length - 25)).Trim() : "0.0";
                        string zStr = (line.Length > 37) ? line.Substring(37, Math.Min(12, line.Length - 37)).Trim() : "0.0";
                        if (idStr=="1667") 
                        {
                            Console.WriteLine(xStr);
                            Console.WriteLine(yStr);
                            Console.WriteLine(zStr);
                        }

                        // 2. Parse values securely utilizing absolute InvariantCulture formatting profiles
                        float x = float.Parse(xStr, NumberStyles.Float, CultureInfo.InvariantCulture);
                        float y = float.Parse(yStr, NumberStyles.Float, CultureInfo.InvariantCulture);
                        float z = float.Parse(zStr, NumberStyles.Float, CultureInfo.InvariantCulture);

                        mesh.Nodes[id] = new float[] { x, y, z };

                        if (x < min[0]) min[0] = x; if (x > max[0]) max[0] = x;
                        if (y < min[1]) min[1] = y; if (y > max[1]) max[1] = y;
                        if (z < min[2]) min[2] = z; if (z > max[2]) max[2] = z;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error parsing fixed-width node row assignment: " + ex.Message);
                }
            }
            
            else if (mode == 3)
            {
                if (header == "-1")
                {
                    FlushElement(mesh, currentElemType, currentNodes);
                    currentNodes.Clear();

                    // Format: -1 <elemId> <elemType> <group> <material>
                    string[] parts = line.Substring(3).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2)
                    {
                        int.TryParse(parts[1], out currentElemType);
                    }
                }
                else if (header == "-2")
                {
                    // Format: -2 <n1> <n2> ...
                    string[] parts = line.Substring(3).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string tok in parts)
                    {
                        int nid;
                        if (int.TryParse(tok, out nid))
                            currentNodes.Add(nid);
                    }
                }
            }
            else if (mode == 100)
            {
                // Clean up glued minus signs in result floating point notations
                string payload = line
                    .Replace("E-", "E_").Replace("e-", "e_")
                    .Replace("-", " -")
                    .Replace("E_", "E-").Replace("e_", "e-");

                string[] parts = payload.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0) continue;

                // CalculiX uses "-1" or "-2" to signify a data line under block 100
                if (parts[0] == "-1" || parts[0] == "-2")
                {
                    //Console.WriteLine("-1 or -2 line");
                    // Flush previous node results buffer if one was active
                    if (activeResultNodeId != -1 && accumulatedValues.Count > 0)
                    {
                        mesh._nodalResults[currentBlockName][activeResultNodeId] = accumulatedValues.ToArray();
                    }

                    // Initialize state for the new node block
                    accumulatedValues.Clear();
                    
                    if (parts.Length >= 2 && int.TryParse(parts[1], out activeResultNodeId))
                    {
                        float v;
                        for (int i = 2; i < parts.Length; i++)
                        {
                            if (float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                            {
                                //Console.WriteLine("v = {0}", v);
                                accumulatedValues.Add(v);
                            }
                        }
                    }
                }
                else
                {
                    // This is a wrapped continuation line! Append float values to the current active node
                    if (activeResultNodeId != -1)
                    {
                        //Console.WriteLine("activeResultNodeId = {activeResultNodeId}");
                        float v;
                        for (int i = 0; i < parts.Length; i++)
                        {
                            if (float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                            {
                                //Console.WriteLine("v = {0}", v);
                                accumulatedValues.Add(v);
                            }
                        }
                    }
                }
            }
        }
        
        if (mode == 3 && currentNodes.Count > 0)
        {
            FlushElement(mesh, currentElemType, currentNodes);
            currentNodes.Clear();
        }

        if (mesh.Nodes.Count > 0)
        {
            for (int i = 0; i < 3; i++)
                mesh.Center[i] = (min[i] + max[i]) * 0.5f;

            float dx = max[0] - min[0];
            float dy = max[1] - min[1];
            float dz = max[2] - min[2];
            float len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            mesh.Radius = Math.Max(len * 0.5f, 0.001f);
        }
        return mesh;
    }
        
    private static void FlushElement(bjFrdMesh mesh, int elemType, List<int> n)
    {
        if (n.Count == 0) return;

        if (n.Count > 0)
        {
            var el = new bjFemElement { ElementType = elemType.ToString() };
            el.NodeIds.AddRange(n);
            mesh.Elements.Add(el);
        }

        if ((elemType == 1 || elemType == 4) && n.Count >= 8)
        {
            int[,] hexEdges = { {0,1},{1,2},{2,3},{3,0}, {4,5},{5,6},{6,7},{7,4}, {0,4},{1,5},{2,6},{3,7} };
            for (int i = 0; i < 12; i++)
                mesh.Edges.Add(new[] { n[hexEdges[i, 0]], n[hexEdges[i, 1]] });
        }
        else if ((elemType == 3 || elemType == 6) && n.Count >= 4)
        {
            int[,] tetEdges = { {0,1},{1,2},{2,0}, {0,3},{1,3},{2,3} };
            for (int i = 0; i < 6; i++)
                mesh.Edges.Add(new[] { n[tetEdges[i, 0]], n[tetEdges[i, 1]] });
        }
        else
        {
            for (int i = 0; i < n.Count; i++)
                mesh.Edges.Add(new[] { n[i], n[(i + 1) % n.Count] });
        }
    }
}

