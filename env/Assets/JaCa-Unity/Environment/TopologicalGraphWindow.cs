#if UNITY_EDITOR
using System.Collections.Generic;
using script.avatar;
using script.avatar.ExplorationHelpers;
using UnityEngine;
using UnityEditor;

/// <summary>
/// Editor window (editor only) that shows the TopologicalGraph of the explorer as an interactive 2D diagram
/// while in Play. Open it from the menu VEsNA → Topological Graph Viewer. Nodes and edges are coloured by
/// type, with arrows; the mouse wheel zooms, right/middle drag moves the canvas, a click on a node shows its
/// details (id, type, edges). It repaints every frame in Play, with a legend at the bottom left, statistics
/// at the top and a floor selector.
/// </summary>

public class TopologicalGraphWindow : EditorWindow
{
    // Opens the window
    [MenuItem("VEsNA/Topological Graph Viewer")]
    public static void OpenWindow()
    {
        var win = GetWindow<TopologicalGraphWindow>("Graph Viewer");
        win.minSize = new Vector2(600, 400);
        win.Show();
    }

    // Colours of the nodes
    private static readonly Color ColPoleA    = new Color(1f,   0.85f, 0f,   1f);
    private static readonly Color ColPoleB    = new Color(1f,   0.50f, 0f,   1f);
    private static readonly Color ColRoom     = new Color(0.2f, 0.85f, 0.3f, 1f);
    private static readonly Color ColUnknown  = new Color(0.55f,0.55f, 0.55f,1f);
    private static readonly Color ColCurrent  = new Color(0f,   0.95f, 1f,   1f);
    private static readonly Color ColSelected = new Color(1f,   1f,    1f,   1f);

    // Colours of the edges
    private static readonly Color ColCentral  = new Color(0.9f, 0.9f,  0.9f, 1f);
    private static readonly Color ColDoorFW   = new Color(0.3f, 1f,    0.3f, 1f);
    private static readonly Color ColDoorBW   = new Color(1f,   0.55f, 0.1f, 1f);
    private static readonly Color ColRoomDoor = new Color(0.3f, 0.75f, 1f,   1f);
    private static readonly Color ColExplored = new Color(1f,   0.25f, 0.25f,0.85f);
    private static readonly Color ColSegment  = new Color(0.6f, 0.6f,  0.6f, 1f);

    // Background and UI
    private static readonly Color ColBg       = new Color(0.13f, 0.13f, 0.15f, 1f);
    private static readonly Color ColGrid     = new Color(0.22f, 0.22f, 0.25f, 1f);
    private static readonly Color ColPanel    = new Color(0.08f, 0.08f, 0.10f, 0.92f);

    // Canvas state
    private Vector2 canvasOffset = Vector2.zero;
    private float   zoom         = 1f;
    private const float ZoomMin  = 0.3f;
    private const float ZoomMax  = 3f;

    // Node layout (computed 2D positions)
    private Dictionary<string, Vector2> nodePositions = new Dictionary<string, Vector2>();
    private bool layoutDirty = true;

    // Interaction
    private string selectedNodeId = null;
    private bool   isDraggingCanvas = false;
    private Vector2 lastMousePos;

    // Explorer components and last graph drawn
    private ExplorationManager manager;
    private ExplorationData expData;
    private GraphConstruction grapHconstruction;
    private TopologicalGraph   lastGraph;
    private int                lastNodeCount = 0;

    // Node size
    private const float NODE_W = 130f;
    private const float NODE_H = 36f;
    private const float NODE_R = 8f;   // corner radius

    // Unity editor lifecycle: repaints on every editor update.
    private void OnEnable()
    {
        EditorApplication.update += OnEditorUpdate;
        canvasOffset = new Vector2(position.width * 0.5f, position.height * 0.5f);
    }

    // Stops listening to the editor updates.
    private void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
    }

    // Repaints the window.
    private void OnEditorUpdate()
    {
        // Repaints during Play
        if (Application.isPlaying)
            Repaint();
    }

    // Main GUI: background, layout, input, edges, nodes, panels.
    private void OnGUI()
    {
        // Finds the explorer
        if (manager == null)
            manager = FindFirstObjectByType<ExplorationManager>();

        if (expData == null)
            expData = FindFirstObjectByType<ExplorationData>();
        
        if(grapHconstruction == null)
            grapHconstruction = FindFirstObjectByType<GraphConstruction>();
        
        var graph = GetGraph();

        // Background
        EditorGUI.DrawRect(new Rect(0, 0, position.width, position.height), ColBg);

        if (graph == null)
        {
            DrawNoGraph();
            return;
        }

        // Recomputes the layout if the graph changed
        int nodeCount = CountNodes(graph);
        if (layoutDirty || nodeCount != lastNodeCount)
        {
            ComputeLayout(graph);
            lastNodeCount = nodeCount;
            layoutDirty   = false;
        }

        // Input
        HandleInput(graph);

        // Drawing
        DrawGrid();
        DrawEdges(graph);
        DrawNodes(graph);
        DrawHUD(graph);
        DrawLegend();
        DrawDetailPanel(graph);
        DrawControls();
    }

    // Layout: projects the 3D Unity positions to 2D.
    private void ComputeLayout(TopologicalGraph graph)
    {
        nodePositions.Clear();

        // Groups the nodes by type for a tidy layout
        var poleAs   = new List<GraphNode>();
        var poleBs   = new List<GraphNode>();
        var rooms    = new List<GraphNode>();
        var others   = new List<GraphNode>();

        foreach (var node in graph.AllNodes())
        {
            if (node == null) continue;
            switch (node.type)
            {
                case NodeType.CorridorPoleA: poleAs.Add(node);  break;
                case NodeType.CorridorPoleB: poleBs.Add(node);  break;
                case NodeType.Room:
                default:                     others.Add(node);  break;
            }
        }

        // Uses the real X/Z positions of Unity, scaled, for the 2D layout,
        // so the real spatial topology is kept
        float minX = float.MaxValue, maxX = float.MinValue;
        float minZ = float.MaxValue, maxZ = float.MinValue;

        foreach (var node in graph.AllNodes())
        {
            if (node == null) continue;
            if (node.position.x < minX) minX = node.position.x;
            if (node.position.x > maxX) maxX = node.position.x;
            if (node.position.z < minZ) minZ = node.position.z;
            if (node.position.z > maxZ) maxZ = node.position.z;
        }

        float rangeX = Mathf.Max(maxX - minX, 1f);
        float rangeZ = Mathf.Max(maxZ - minZ, 1f);

        float canvasW = position.width  * 1.4f;
        float canvasH = position.height * 1.4f;
        float scale   = Mathf.Min(canvasW / rangeX, canvasH / rangeZ) * 0.8f;
        scale = Mathf.Clamp(scale, 150f, 500f);

        float centerX = (minX + maxX) * 0.5f;
        float centerZ = (minZ + maxZ) * 0.5f;

       foreach (var node in graph.AllNodes())
        {
            if (node == null) continue;
            float x =  (node.position.x - centerX) * scale;
            float y = -(node.position.z - centerZ) * scale; // Z → Y 
            
            nodePositions[node.id] = new Vector2(x, y);
        }
    }

    // Input: zoom, canvas drag and node selection.
    private void HandleInput(TopologicalGraph graph)
    {
        var e = Event.current;

        // Zoom with the wheel
        if (e.type == EventType.ScrollWheel)
        {
            float delta = -e.delta.y * 0.05f;
            zoom = Mathf.Clamp(zoom + delta, ZoomMin, ZoomMax);
            e.Use();
            Repaint();
        }

        // Canvas drag with the middle or right button
        if (e.type == EventType.MouseDown &&
            (e.button == 2 || e.button == 1))
        {
            isDraggingCanvas = true;
            lastMousePos     = e.mousePosition;
            e.Use();
        }
        if (e.type == EventType.MouseUp &&
            (e.button == 2 || e.button == 1))
        {
            isDraggingCanvas = false;
            e.Use();
        }
        if (e.type == EventType.MouseDrag && isDraggingCanvas)
        {
            canvasOffset += e.mousePosition - lastMousePos;
            lastMousePos  = e.mousePosition;
            e.Use();
            Repaint();
        }

        // Click on a node (selection)
        if (e.type == EventType.MouseDown && e.button == 0)
        {
            selectedNodeId = null;
            foreach (var node in graph.AllNodes())
            {
                if (node == null) continue;
                Rect r = GetNodeRect(node.id);
                if (r.Contains(e.mousePosition))
                {
                    selectedNodeId = node.id;
                    e.Use();
                    break;
                }
            }
            Repaint();
        }
    }

    // Point where the line from center to other leaves the node rectangle.
    private static Vector2 ClipToBorder(Vector2 center, Vector2 other, float hw, float hh)
    {
        Vector2 dir = (other - center);
        if (dir.magnitude < 0.001f) return center;
        dir.Normalize();
        float tx = dir.x != 0 ? hw / Mathf.Abs(dir.x) : float.MaxValue;
        float ty = dir.y != 0 ? hh / Mathf.Abs(dir.y) : float.MaxValue;
        return center + dir * Mathf.Min(tx, ty);
    }

    // Background grid.
    private void DrawGrid()
    {
        float gridSize = 60f * zoom;
        float offX     = canvasOffset.x % gridSize;
        float offY     = canvasOffset.y % gridSize;

        Handles.color = ColGrid;
        for (float x = offX; x < position.width;  x += gridSize)
            Handles.DrawLine(new Vector3(x, 0), new Vector3(x, position.height));
        for (float y = offY; y < position.height; y += gridSize)
            Handles.DrawLine(new Vector3(0, y), new Vector3(position.width, y));
    }

    // Edges, coloured by type (red when explored), with arrows and small labels.
    private void DrawEdges(TopologicalGraph graph)
    {
        string currentId = GetCurrentNodeId();

        foreach (var node in graph.AllNodes())
        {
            if (node == null) continue;
            if (!nodePositions.ContainsKey(node.id)) continue;

            foreach (var edge in node.edges)
            {
                if (edge == null) continue;

                Vector2 fromCenter = ToScreen(nodePositions[node.id]);
                Vector2 toCenter;
                if (!string.IsNullOrEmpty(edge.toNodeId) &&
                    nodePositions.ContainsKey(edge.toNodeId))
                    toCenter = ToScreen(nodePositions[edge.toNodeId]);
                else if (nodePositions.ContainsKey(edge.id))
                    toCenter = ToScreen(nodePositions[edge.id]);
                else
                    continue;

                float hw = NODE_W * Mathf.Clamp(zoom, 0.5f, 1.5f) * 0.5f;
                float hh = NODE_H * Mathf.Clamp(zoom, 0.5f, 1.5f) * 0.5f;
                Vector2 fromScreen = ClipToBorder(fromCenter, toCenter, hw, hh);
                Vector2 toScreen   = ClipToBorder(toCenter, fromCenter, hw, hh);

                Color c = edge.state == EdgeState.Explored
                    ? ColExplored
                    : EdgeColor(edge.edgeType);

                // Thickness by type
                float thickness = edge.state == EdgeState.Explored ? 2f : 3f;
                if (edge.edgeType == EdgeType.Central) thickness = 4f;

                // Bezier curve for double edges (FW and BW on the same corridor),
                // with a side offset so they do not overlap
                Vector2 dir    = (toScreen - fromScreen).normalized;
                Vector2 perp   = new Vector2(-dir.y, dir.x);
                float   curveOff = GetCurveOffset(edge.edgeType);

                Vector2 p1 = fromScreen + perp * curveOff;
                Vector2 p2 = toScreen   + perp * curveOff;

                // --- START OF CURVED EDGES FIX ---
                float dist = Vector2.Distance(p1, p2);
                
                Vector2 controlP1 = p1 + dir * (dist * 0.25f) + perp * 30f;
                Vector2 controlP2 = p2 - dir * (dist * 0.25f) + perp * 30f;

                Handles.color = c;
                Handles.DrawBezier(
                    p1, p2,
                    controlP1, 
                    controlP2, 
                    c, null, thickness);
                // --- END OF CURVED EDGES FIX ---

                // Non-directional edges

                // Edge label (optional, small)
                if (zoom > 0.7f)
                {
                    Vector2 mid = Vector2.Lerp(p1, p2, 0.5f) + perp * 12f;
                    string  lbl = BuildEdgeLabel(edge);
                    if (!string.IsNullOrEmpty(lbl))
                    {
                        GUI.color = c;
                        GUI.Label(new Rect(mid.x - 90, mid.y - 10, 180, 20),
                            lbl, MiniStyle());
                        GUI.color = Color.white;
                    }
                }
            }
        }
    }

    // Side offset of the curve of an edge, by type (FW and BW apart).
    private float GetCurveOffset(EdgeType t)
    {
        return t switch
        {
            EdgeType.DoorFW  =>  14f,
            EdgeType.DoorBW  => -14f,
            _                =>   0f
        };
    }

    // Arrow head along the edge.
    private void DrawArrow(Vector2 from, Vector2 to, Color c, float curveOff)
    {
        Vector2 dir = (to - from).normalized;
        if (dir.magnitude < 0.01f) return;

        // Arrow at 65% of the path
        Vector2 arrowPos = Vector2.Lerp(from, to, 0.65f);

        float   arrowSize = 10f * zoom;
        Vector2 left  = Quaternion.Euler(0, 0,  140) * dir * arrowSize;
        Vector2 right = Quaternion.Euler(0, 0, -140) * dir * arrowSize;

        Handles.color = c;
        Handles.DrawLine(arrowPos, arrowPos + left,  2f);
        Handles.DrawLine(arrowPos, arrowPos + right, 2f);
    }

    // Short label of an edge (type, order and door).
    private string BuildEdgeLabel(GraphEdge edge)
{
    string stateTag = edge.state == EdgeState.Explored ? "[E]" : "[D]";
    string doorTag  = string.IsNullOrEmpty(edge.doorName) ? "" 
                      : $" {TruncateLabel(edge.doorName, 12)}";
    string side     = string.IsNullOrEmpty(edge.side) ? "" : $" {edge.side}";

    switch (edge.edgeType)
    {
        case EdgeType.Central:
            return $"{stateTag} central {edge.distFromA:F1}m";

        case EdgeType.DoorFW:
        {
            int fw = edge.orderFW > 0 ? edge.orderFW : 1;
            return $"{stateTag} fw{fw}{side}{doorTag}";
        }
        case EdgeType.DoorBW:
        {
            int bw = edge.orderBW > 0 ? edge.orderBW : 1;
            return $"{stateTag} bw{bw}{side}{doorTag}";
        }
        case EdgeType.Door:
            return $"{stateTag} {doorTag}";

        case EdgeType.Segment:
            return $"{stateTag} seg{doorTag}";

        default:
            return stateTag;
    }
}
    // Nodes: shadow, fill, selection/current border, type marker and label.
    private void DrawNodes(TopologicalGraph graph)
    {
        string currentId = GetCurrentNodeId();

        foreach (var node in graph.AllNodes())
        {
            if (node == null) continue;
            if (!nodePositions.ContainsKey(node.id)) continue;

            Rect   r         = GetNodeRect(node.id);
            bool   isCurrent = node.id == currentId;
            bool   isSelected= node.id == selectedNodeId;
            Color  fillColor = isCurrent  ? ColCurrent  :
                               isSelected ? ColSelected  :
                               NodeColor(node.type);

            // Shadow
            EditorGUI.DrawRect(new Rect(r.x + 3, r.y + 3, r.width, r.height),
                               new Color(0, 0, 0, 0.4f));

            // Node fill
            EditorGUI.DrawRect(r, fillColor);

            // Selection / current border
            if (isCurrent || isSelected)
            {
                Color borderCol = isCurrent ? Color.cyan : Color.white;
                DrawBorder(r, borderCol, isCurrent ? 3f : 2f);
            }

            // Type marker (small coloured square on the left)
            EditorGUI.DrawRect(new Rect(r.x + 4, r.y + 8, 6, r.height - 16),
                               TypeAccentColor(node.type));

            // ID label (truncated if too long)
            string label = TruncateLabel(node.id, 16);
            if (node.fullyExplored) label += " ✓";

            GUIStyle style = new GUIStyle(EditorStyles.label)
            {
                fontSize  = 11,
                fontStyle = isCurrent ? FontStyle.Bold : FontStyle.Normal,
                normal    = { textColor = isCurrent || isSelected
                                ? Color.black
                                : new Color(0.05f, 0.05f, 0.05f) },
                alignment = TextAnchor.MiddleCenter,
                clipping  = TextClipping.Clip
            };

            GUI.Label(new Rect(r.x + 12, r.y, r.width - 14, r.height), label, style);
        }
    }

    // Rectangle border.
    private void DrawBorder(Rect r, Color c, float thickness)
    {
        Handles.color = c;
        Handles.DrawSolidRectangleWithOutline(r, Color.clear, c);
    }

    // Statistics HUD.
    private void DrawHUD(TopologicalGraph graph)
    {
        string currentId = GetCurrentNodeId();
        int nodes = 0, explored = 0, discovered = 0;

        foreach (var node in graph.AllNodes())
        {
            if (node == null) continue;
            nodes++;
            foreach (var e in node.edges)
            {
                if (e == null) continue;
                if (e.state == EdgeState.Explored)   explored++;
                if (e.state == EdgeState.Discovered) discovered++;
            }
        }

        float w = 320f, h = 72f;
        EditorGUI.DrawRect(new Rect(10, 10, w, h), ColPanel);
        DrawBorder(new Rect(10, 10, w, h), new Color(0.3f,0.3f,0.4f), 1f);

        GUIStyle s = HUDStyle();
        GUI.Label(new Rect(18, 14, w, 18), "TOPOLOGICAL GRAPH VIEWER", BoldHUDStyle());
        GUI.Label(new Rect(18, 32, 160, 16), $"Nodi:  {nodes}   Explored: {explored}   Discovered: {discovered}", s);
        GUI.Label(new Rect(18, 50, 300, 16),
            $"Nodo corrente: {(string.IsNullOrEmpty(currentId) ? "—" : currentId)}", s);
        GUI.Label(new Rect(18, 68, 300, 14),
            $"Grafo completo: {(graph.IsFullyExplored() ? "✓ SI" : "no")}   Zoom: {zoom:F2}x", s);
    }

    // Legend.
    private void DrawLegend()
    {
        float x = 10f;
        float y = position.height - 175f;
        float w = 185f, h = 168f;

        EditorGUI.DrawRect(new Rect(x, y, w, h), ColPanel);
        DrawBorder(new Rect(x, y, w, h), new Color(0.3f,0.3f,0.4f), 1f);

        float cx = x + 10f;
        float cy = y + 8f;

        GUIStyle s  = LegendStyle();
        GUIStyle hd = BoldHUDStyle();
        GUI.Label(new Rect(cx, cy, 170, 16), "LEGENDA", hd); cy += 18f;

        // Nodi
        GUI.Label(new Rect(cx, cy, 170, 13), "── Nodi ──", s); cy += 14f;
        DrawLegendEntry(ref cx, ref cy, s, ColPoleA,   "Polo A corridoio");
        DrawLegendEntry(ref cx, ref cy, s, ColPoleB,   "Polo B corridoio");
        DrawLegendEntry(ref cx, ref cy, s, ColRoom,    "Stanza");
        DrawLegendEntry(ref cx, ref cy, s, ColCurrent, "Posizione corrente");
        cy += 4f;

        // Archi
        GUI.Label(new Rect(cx, cy, 170, 13), "── Archi ──", s); cy += 14f;
        DrawLegendLine(ref cx, ref cy, s, ColCentral,  "Centrale A→B");
        DrawLegendLine(ref cx, ref cy, s, ColDoorFW,   "Porta FW (da A)");
        DrawLegendLine(ref cx, ref cy, s, ColDoorBW,   "Porta BW (da B)");
        DrawLegendLine(ref cx, ref cy, s, ColRoomDoor, "Porta stanza");
        DrawLegendLine(ref cx, ref cy, s, ColExplored, "Explored");
    }

    // Legend entry with a colour square.
    private void DrawLegendEntry(ref float cx, ref float cy,
                                  GUIStyle s, Color col, string label)
    {
        EditorGUI.DrawRect(new Rect(cx, cy + 2, 12, 10), col);
        GUI.Label(new Rect(cx + 16, cy, 160, 14), label, s);
        cy += 14f;
    }

    // Legend entry with a colour line.
    private void DrawLegendLine(ref float cx, ref float cy,
                                 GUIStyle s, Color col, string label)
    {
        Handles.color = col;
        Handles.DrawLine(new Vector3(cx, cy + 7), new Vector3(cx + 12, cy + 7), 3f);
        GUI.Label(new Rect(cx + 16, cy, 160, 14), label, s);
        cy += 14f;
    }

    // Details of the selected node.
    private void DrawDetailPanel(TopologicalGraph graph)
    {
        if (string.IsNullOrEmpty(selectedNodeId)) return;
        var node = graph.GetNode(selectedNodeId);
        if (node == null) return;

        float pw = 230f;
        float ph = Mathf.Min(280f, 60f + node.edges.Count * 18f);
        float px = position.width  - pw - 10f;
        float py = 10f;

        EditorGUI.DrawRect(new Rect(px, py, pw, ph), ColPanel);
        DrawBorder(new Rect(px, py, pw, ph), ColSelected, 1.5f);

        float lx = px + 10f;
        float ly = py + 8f;
        GUIStyle s  = LegendStyle();
        GUIStyle hd = BoldHUDStyle();

        GUI.Label(new Rect(lx, ly, pw - 12, 16), "NODO SELEZIONATO", hd); ly += 18f;
        GUI.Label(new Rect(lx, ly, pw - 12, 14), $"ID:   {node.id}", s);   ly += 14f;
        GUI.Label(new Rect(lx, ly, pw - 12, 14), $"Tipo: {node.type}", s); ly += 14f;
        GUI.Label(new Rect(lx, ly, pw - 12, 14),
            $"Pos:  ({node.position.x:F1}, {node.position.z:F1})", s); ly += 14f;
        GUI.Label(new Rect(lx, ly, pw - 12, 14),
            $"Completato: {(node.fullyExplored ? "✓ sì" : "no")}", s); ly += 18f;

        GUI.Label(new Rect(lx, ly, pw - 12, 14), $"Archi ({node.edges.Count}):", hd); ly += 16f;

        foreach (var edge in node.edges)
        {
            if (edge == null) continue;
            Color ec = edge.state == EdgeState.Explored ? ColExplored : EdgeColor(edge.edgeType);
            GUI.color = ec;
            string stateIcon = edge.state == EdgeState.Explored ? "✓" : "○";
            string lbl = $"  {stateIcon} {TruncateLabel(edge.id, 22)}";
            GUI.Label(new Rect(lx, ly, pw - 12, 14), lbl, s);
            GUI.color = Color.white;
            ly += 14f;

            if (ly > py + ph - 10f) break;
        }
    }

    // Controls (buttons at the bottom right) and floor selector.
    private void DrawControls()
{
    float bw = 110f, bh = 24f;
    float bx = position.width  - bw - 10f;
    float by = position.height - bh - 10f;

    if (GUI.Button(new Rect(bx, by, bw, bh), "Reset Vista"))
    {
        canvasOffset = new Vector2(position.width * 0.5f, position.height * 0.5f);
        zoom         = 1f;
        layoutDirty  = true;
    }

    if (GUI.Button(new Rect(bx - bw - 8f, by, bw, bh), "Ricalcola Layout"))
        layoutDirty = true;

    // Dropdown of the available floors
    if (manager != null && Application.isPlaying && expData.AllFloorGraphs.Count > 0)
    {
        var floorKeys = new List<int>(expData.AllFloorGraphs.Keys);
        floorKeys.Sort();

        // Builds the labels: "Floor 0", "Floor 1", ...
        var labels = new string[floorKeys.Count + 1];
        labels[0] = "Auto (corrente)";
        for (int i = 0; i < floorKeys.Count; i++)
            labels[i + 1] = $"Piano {floorKeys[i]}";

        // Finds the current index in the dropdown
        int currentIdx = selectedFloor == -1 ? 0 : floorKeys.IndexOf(selectedFloor) + 1;
        if (currentIdx < 0) currentIdx = 0;

        float ddW = 140f;
        int newIdx = EditorGUI.Popup(
            new Rect(bx - bw - 8f - ddW - 8f, by, ddW, bh),
            currentIdx, labels);

        if (newIdx != currentIdx)
        {
            selectedFloor = newIdx == 0 ? -1 : floorKeys[newIdx - 1];
            layoutDirty = true;
        }
    }
}

    // Message shown when there is no graph.
    private void DrawNoGraph()
    {
        GUIStyle s = new GUIStyle(EditorStyles.label)
        {
            fontSize  = 14,
            alignment = TextAnchor.MiddleCenter,
            normal    = { textColor = new Color(0.6f, 0.6f, 0.6f) }
        };

        string msg = Application.isPlaying
            ? "ExplorationManager non trovato nella scena."
            : "Premi Play per visualizzare il grafo.";

        GUI.Label(new Rect(0, 0, position.width, position.height), msg, s);
    }

    // Helpers: coordinates.
    private Vector2 ToScreen(Vector2 graphPos)
    {
        return graphPos * zoom + canvasOffset;
    }

    // Screen rectangle of a node (empty if it has no layout position).
    private Rect GetNodeRect(string nodeId)
    {
        if (!nodePositions.ContainsKey(nodeId))
            return Rect.zero;
        Vector2 center = ToScreen(nodePositions[nodeId]);
        float w = NODE_W * Mathf.Clamp(zoom, 0.5f, 1.5f);
        float h = NODE_H * Mathf.Clamp(zoom, 0.5f, 1.5f);
        return new Rect(center.x - w * 0.5f, center.y - h * 0.5f, w, h);
    }

    // Helpers: graph of the selected floor.
    private int selectedFloor = -1; // -1 = auto (current floor)

    // Graph of the selected floor, or of the current floor.
    private TopologicalGraph GetGraph()
    {
        if (manager == null || !Application.isPlaying) return null;
        
        // If -1, or the selected floor no longer exists, uses the current floor
        if (selectedFloor == -1 || !expData.AllFloorGraphs.ContainsKey(selectedFloor))
            return expData.floorGraphs.TryGetValue(expData.currentFloor, out var graph) ? graph : null;
        
        expData.AllFloorGraphs.TryGetValue(selectedFloor, out var g);
        return g;
    }

        // Current node of the explorer.
        private string GetCurrentNodeId()
    {
        if (manager == null) return null;
        return expData.currentNodeId;
    }

    // Number of nodes of the graph.
    private int CountNodes(TopologicalGraph g)
    {
        int n = 0;
        foreach (var _ in g.AllNodes()) n++;
        return n;
    }

    // Helpers: colours and styles.
    private static Color NodeColor(NodeType t) => t switch
    {
        NodeType.CorridorPoleA => ColPoleA,
        NodeType.CorridorPoleB => ColPoleB,
        NodeType.Room          => ColRoom,
        _                      => ColUnknown
    };

    // Colour of the type marker of a node.
    private static Color TypeAccentColor(NodeType t) => t switch
    {
        NodeType.CorridorPoleA => new Color(0.8f, 0.5f, 0f),
        NodeType.CorridorPoleB => new Color(0.7f, 0.3f, 0f),
        NodeType.Room          => new Color(0.1f, 0.6f, 0.1f),
        _                      => new Color(0.3f, 0.3f, 0.3f)
    };

    // Colour of an edge by type.
    private static Color EdgeColor(EdgeType t) => t switch
    {
        EdgeType.Central  => ColCentral,
        EdgeType.DoorFW   => ColDoorFW,
        EdgeType.DoorBW   => ColDoorBW,
        EdgeType.Door => ColRoomDoor,
        EdgeType.Segment  => ColSegment,
        _                 => ColUnknown
    };

    // Label cut to max characters.
    private static string TruncateLabel(string s, int max) =>
        s.Length <= max ? s : s.Substring(0, max - 1) + "…";

    private static GUIStyle HUDStyle() => new GUIStyle(EditorStyles.label)
    {
        fontSize = 11,
        normal   = { textColor = new Color(0.75f, 0.75f, 0.8f) }
    };

    private static GUIStyle BoldHUDStyle() => new GUIStyle(EditorStyles.label)
    {
        fontSize  = 11,
        fontStyle = FontStyle.Bold,
        normal    = { textColor = new Color(0.9f, 0.9f, 1f) }
    };

    private static GUIStyle LegendStyle() => new GUIStyle(EditorStyles.label)
    {
        fontSize = 10,
        normal   = { textColor = new Color(0.75f, 0.75f, 0.78f) }
    };

    private static GUIStyle MiniStyle() => new GUIStyle(EditorStyles.label)
    {
        fontSize  = 9,
        fontStyle = FontStyle.Bold,
        normal    = { textColor = Color.white }
    };
}
#endif