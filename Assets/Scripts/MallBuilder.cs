using System.Collections.Generic;
using UnityEngine;

public enum StairDirection { North, South, East, West }

[System.Serializable]
public class StairDef
{
    [Tooltip("Map column of the bottom-left cell of the staircase")]
    public int column = 14;
    [Tooltip("Map row of the staircase's starting cell (row 0 is the top/north row)")]
    public int row = 7;
    [Tooltip("The direction you walk while going UP")]
    public StairDirection direction = StairDirection.East;
    [Tooltip("How many cells long the staircase is")]
    public int length = 5;
    [Tooltip("How many cells wide the staircase is (extends to the right of the walking direction)")]
    public int width = 2;
}

// Builds a two-floor mall from two text floor plans (same size).
//   #  wall
//   .  floor
//   D  doorway (floor + gap under a lintel)
//   W  window
//   G  glass wall (storefront)
//   L  floor with a hanging point light
//   _  nothing (outside)
// Row 0 (the top line of the text) is the north side.
// Stairs are defined in the "Stairs" list, not in the text. The upper floor
// gets an opening over each staircase automatically.
public class MallBuilder : MonoBehaviour
{
    [TextArea(19, 40)]
    public string groundFloor = @"
#################################
#.......#.......#.......#.......#
#.......#.......#.......#.......#
#...L...#...L...#...L...#...L...#
#.......#.......#.......#.......#
#.......#.......#.......#.......#
#GGDDDGG#GGDDDGG#GGDDDGG#GGDDDGG#
#...............................#
D...............................D
D...............................D
D....L......L.......L......L....D
#...............................#
#GGDDDGG#GGDDDGG#GGDDDGG#GGDDDGG#
#.......#.......#.......#.......#
#.......#.......#.......#.......#
#...L...#...L...#...L...#...L...#
#.......#.......#.......#.......#
#.......#.......#.......#.......#
#################################
";

    [TextArea(19, 40)]
    public string upperFloor = @"
#################################
#.......#.......#.......#.......#
#.......#.......#.......#.......#
#...L...#...L...#...L...#...L...#
#.......#.......#.......#.......#
#.......#.......#.......#.......#
#GGDDDGG#GGDDDGG#GGDDDGG#GGDDDGG#
#...............................#
W...............................W
W...............................W
W....L......L.......L......L....W
#...............................#
#GGDDDGG#GGDDDGG#GGGDGGG#GGDDDGG#
#.......#.......#.......#.......#
#.......#.......#.......#.......#
#...L...#...L...#...L...#...L...#
#.......#.......#.......#.......#
#.......#.......#.......#.......#
#################################
";

    public List<StairDef> stairs = new List<StairDef> { new StairDef() };

    [Header("Size")]
    public float cellSize = 2f;
    public float floorHeight = 7f;
    public float doorHeight = 3.2f;
    public float sillHeight = 1f;
    public float windowHeight = 1.5f;
    public float slabThickness = 0.3f;

    [Header("Stairs and railings")]
    public int stepsPerCell = 5;
    public float railingHeight = 1.1f;
    public float railingThickness = 0.15f;

    [Header("Options")]
    public bool addRoof = true;
    public float lightIntensity = 2f;
    public float lightRange = 14f;

    [Header("Materials (optional)")]
    public Material wallMaterial;
    public Material floorMaterial;
    public Material glassMaterial;

    // Set while building
    private int rows;
    private int cols;
    private float x0;
    private float z0;

    [ContextMenu("Build Mall")]
    public void Build()
    {
        // Remove anything built previously
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);

        string[] ground = Parse(groundFloor);
        string[] upper = Parse(upperFloor);

        rows = Mathf.Max(ground.Length, upper.Length);
        cols = 0;
        foreach (string s in ground) cols = Mathf.Max(cols, s.Length);
        foreach (string s in upper) cols = Mathf.Max(cols, s.Length);

        // Offsets so the mall is centered on this object
        x0 = -(cols - 1) * cellSize / 2f;
        z0 = -(rows - 1) * cellSize / 2f;

        // Work out which upper-floor cells are openings above stairs
        HashSet<Vector2Int> holes = new HashSet<Vector2Int>();
        foreach (StairDef s in stairs)
        {
            GetDirection(s.direction, out int dc, out int dr);
            int pc = -dr, pr = dc;
            for (int k = 0; k < s.length; k++)
                for (int w = 0; w < s.width; w++)
                    holes.Add(new Vector2Int(s.column + dc * k + pc * w, s.row + dr * k + pr * w));
        }

        BuildLevel(ground, 0, holes, upper);
        BuildLevel(upper, 1, holes, upper);

        if (addRoof) BuildRoof(upper);

        foreach (StairDef s in stairs)
        {
            BuildStair(s);
            BuildRailings(s, upper, holes);
        }
    }

    // ---------- Levels ----------

    void BuildLevel(string[] map, int level, HashSet<Vector2Int> holes, string[] upper)
    {
        float baseY = level * floorHeight;
        float topY = baseY + floorHeight;

        // Floors (the upper floor doubles as the ground floor's ceiling).
        // Neighboring floor cells in a row are merged into one long box.
        for (int r = 0; r < rows; r++)
        {
            int c = 0;
            while (c < cols)
            {
                if (!HasFloor(map, c, r, level, holes)) { c++; continue; }
                int start = c;
                while (c < cols && HasFloor(map, c, r, level, holes)) c++;
                Run(start, c - 1, r, baseY - slabThickness, baseY, floorMaterial,
                    level == 0 ? "Floor" : "Upper Floor");
            }
        }

        // Walls, doors, windows, glass, lights
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                char ch = At(map, c, r);
                Vector3 center = CellCenter(c, r);

                // Stop ground-floor walls just below an upper floor slab so the two
                // don't overlap (overlapping surfaces flicker between materials)
                float wallTop = topY;
                if (level == 0 && IsOpen(At(upper, c, r)) && !holes.Contains(new Vector2Int(c, r)))
                    wallTop = topY - slabThickness;

                switch (ch)
                {
                    case '#':
                        Box("Wall", center, baseY, wallTop, wallMaterial);
                        break;
                    case 'G':
                        Box("Glass Wall", center, baseY, wallTop, glassMaterial != null ? glassMaterial : wallMaterial);
                        break;
                    case 'D':
                        Box("Door Lintel", center, baseY + doorHeight, wallTop, wallMaterial);
                        break;
                    case 'W':
                        Box("Window Sill", center, baseY, baseY + sillHeight, wallMaterial);
                        Box("Window Top", center, baseY + sillHeight + windowHeight, wallTop, wallMaterial);
                        break;
                    case 'L':
                        AddLight(center, topY);
                        break;
                }
            }
        }
    }

    void BuildRoof(string[] upper)
    {
        float roofY = 2f * floorHeight;
        for (int r = 0; r < rows; r++)
        {
            int c = 0;
            while (c < cols)
            {
                if (!IsOpen(At(upper, c, r))) { c++; continue; }
                int start = c;
                while (c < cols && IsOpen(At(upper, c, r))) c++;
                Run(start, c - 1, r, roofY, roofY + slabThickness, wallMaterial, "Roof");
            }
        }
    }

    // ---------- Stairs ----------

    void BuildStair(StairDef s)
    {
        GetDirection(s.direction, out int dc, out int dr);
        int pc = -dr, pr = dc;

        // World-space direction (map rows go south, world z goes north)
        Vector3 dirW = new Vector3(dc, 0f, -dr);
        Vector3 perpW = new Vector3(pc, 0f, -pr);

        float runLen = s.length * cellSize;
        float stairWidth = s.width * cellSize;
        int steps = Mathf.Max(1, s.length * stepsPerCell);
        float stepDepth = runLen / steps;
        float rise = floorHeight / steps;

        // Middle of the staircase's bottom edge
        Vector3 origin = CellCenter(s.column, s.row)
                         + perpW * ((s.width - 1) * cellSize / 2f)
                         - dirW * (cellSize / 2f);

        GameObject group = new GameObject("Stairs");
        group.transform.SetParent(transform, false);

        // Visible steps (their colliders are removed; the ramp below does the work)
        Quaternion yaw = Quaternion.LookRotation(dirW);
        for (int i = 0; i < steps; i++)
        {
            float h = (i + 1) * rise;
            Vector3 c = origin + dirW * ((i + 0.5f) * stepDepth);

            GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            step.name = "Step";
            step.transform.SetParent(group.transform, false);
            step.transform.localPosition = new Vector3(c.x, h / 2f, c.z);
            step.transform.localRotation = yaw;
            step.transform.localScale = new Vector3(stairWidth, h, stepDepth);
            if (floorMaterial != null) step.GetComponent<Renderer>().sharedMaterial = floorMaterial;
            DestroyImmediate(step.GetComponent<Collider>());
        }

        // Invisible ramp so the player walks up smoothly instead of snagging on steps
        Vector3 slope = dirW * runLen + Vector3.up * floorHeight;
        Quaternion rot = Quaternion.LookRotation(slope.normalized);
        Vector3 normal = rot * Vector3.up;
        float thickness = 0.3f;
        Vector3 mid = origin + dirW * (runLen / 2f) + Vector3.up * (floorHeight / 2f + rise / 2f);

        GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ramp.name = "Stair Ramp Collider";
        ramp.transform.SetParent(group.transform, false);
        ramp.transform.localPosition = mid - normal * (thickness / 2f);
        ramp.transform.localRotation = rot;
        ramp.transform.localScale = new Vector3(stairWidth, thickness, slope.magnitude);
        DestroyImmediate(ramp.GetComponent<MeshRenderer>());
    }

    // Low railings on the upper floor around the stair opening
    // (everything except the edge where you step off the top of the stairs)
    void BuildRailings(StairDef s, string[] upper, HashSet<Vector2Int> holes)
    {
        GetDirection(s.direction, out int dc, out int dr);
        int pc = -dr, pr = dc;
        int[] ndc = { 1, -1, 0, 0 };
        int[] ndr = { 0, 0, 1, -1 };

        for (int k = 0; k < s.length; k++)
        {
            for (int w = 0; w < s.width; w++)
            {
                int c = s.column + dc * k + pc * w;
                int r = s.row + dr * k + pr * w;

                for (int n = 0; n < 4; n++)
                {
                    int nc = c + ndc[n];
                    int nr = r + ndr[n];

                    if (holes.Contains(new Vector2Int(nc, nr))) continue;
                    // The exit edge at the top of the stairs stays open
                    if (k == s.length - 1 && nc == c + dc && nr == r + dr) continue;
                    if (!IsOpen(At(upper, nc, nr))) continue;

                    Vector3 center = CellCenter(c, r);
                    float offset = cellSize / 2f - railingThickness / 2f;
                    Vector3 pos = center + new Vector3(ndc[n], 0f, -ndr[n]) * offset;
                    pos.y = floorHeight + railingHeight / 2f;

                    Vector3 scale = ndc[n] != 0
                        ? new Vector3(railingThickness, railingHeight, cellSize)
                        : new Vector3(cellSize, railingHeight, railingThickness);

                    GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rail.name = "Railing";
                    rail.transform.SetParent(transform, false);
                    rail.transform.localPosition = pos;
                    rail.transform.localScale = scale;
                    if (wallMaterial != null) rail.GetComponent<Renderer>().sharedMaterial = wallMaterial;
                }
            }
        }
    }

    // ---------- Helpers ----------

    static void GetDirection(StairDirection d, out int dc, out int dr)
    {
        dc = 0; dr = 0;
        switch (d)
        {
            case StairDirection.North: dr = -1; break;
            case StairDirection.South: dr = 1; break;
            case StairDirection.East: dc = 1; break;
            case StairDirection.West: dc = -1; break;
        }
    }

    static string[] Parse(string text)
    {
        List<string> list = new List<string>();
        foreach (string line in text.Replace("\r", "").Split('\n'))
            if (line.Trim().Length > 0) list.Add(line.TrimEnd());
        return list.ToArray();
    }

    static char At(string[] map, int c, int r)
    {
        if (r < 0 || r >= map.Length || c < 0 || c >= map[r].Length) return '_';
        return map[r][c];
    }

    static bool IsOpen(char ch)
    {
        return ch == '.' || ch == 'L' || ch == 'D';
    }

    bool HasFloor(string[] map, int c, int r, int level, HashSet<Vector2Int> holes)
    {
        if (!IsOpen(At(map, c, r))) return false;
        if (level == 1 && holes.Contains(new Vector2Int(c, r))) return false;
        return true;
    }

    Vector3 CellCenter(int c, int r)
    {
        return new Vector3(c * cellSize + x0, 0f, (rows - 1 - r) * cellSize + z0);
    }

    void AddLight(Vector3 center, float ceilingY)
    {
        GameObject go = new GameObject("Light");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(center.x, ceilingY - 0.6f, center.z);
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.intensity = lightIntensity;
        l.range = lightRange;
    }

    // One cube filling a single grid cell between heights y0 and y1
    void Box(string pieceName, Vector3 center, float y0, float y1, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = pieceName;
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(center.x, (y0 + y1) / 2f, center.z);
        go.transform.localScale = new Vector3(cellSize, y1 - y0, cellSize);
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    // One long cube covering columns c0..c1 of row r
    void Run(int c0, int c1, int r, float y0, float y1, Material mat, string pieceName)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = pieceName;
        go.transform.SetParent(transform, false);
        float cx = (c0 + c1) / 2f * cellSize + x0;
        float cz = (rows - 1 - r) * cellSize + z0;
        go.transform.localPosition = new Vector3(cx, (y0 + y1) / 2f, cz);
        go.transform.localScale = new Vector3((c1 - c0 + 1) * cellSize, y1 - y0, cellSize);
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
    }
}