using System.Collections.Generic;
using UnityEngine;

// Builds a house from a text floor plan.
//   #  wall
//   .  floor (inside a room)
//   D  doorway (floor + gap under a lintel)
//   W  window (wall with a gap in the middle)
//   L  floor with a hanging point light
//   _  nothing (outside)
// The top row of the text is the north side of the house.
public class HouseBuilder : MonoBehaviour
{
    [TextArea(16, 40)]
    public string layout = @"
####W############W#######
#.........#.............#
#.........#.............#
#....L....#......L......#
W.........D.............W
#.........#.............#
#.........#.............#
#####D###########D#######
#.........#.....#.......#
#.........#.....#.......#
W.........#.....#.......W
#.........D.....D.......#
#....L....#..L..#...L...#
#.........#.....#.......#
####W########D######W####
";

    [Header("Size")]
    public float cellSize = 1.5f;
    public float wallHeight = 3f;
    public float doorHeight = 2.2f;
    public float sillHeight = 1f;
    public float windowHeight = 1f;

    [Header("Options")]
    public bool addCeiling = false;
    public float lightIntensity = 2f;
    public float lightRange = 8f;

    [Header("Materials (optional)")]
    public Material wallMaterial;
    public Material floorMaterial;

    [ContextMenu("Build House")]
    public void Build()
    {
        // Remove anything built previously
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);

        // Read the layout, skipping blank lines
        List<string> rows = new List<string>();
        foreach (string line in layout.Replace("\r", "").Split('\n'))
            if (line.Trim().Length > 0) rows.Add(line.TrimEnd());

        int nRows = rows.Count;
        int nCols = 0;
        foreach (string r in rows) nCols = Mathf.Max(nCols, r.Length);

        // Offsets so the house is centered on this object
        float x0 = -(nCols - 1) * cellSize / 2f;
        float z0 = -(nRows - 1) * cellSize / 2f;

        for (int r = 0; r < nRows; r++)
        {
            for (int c = 0; c < nCols; c++)
            {
                char ch = c < rows[r].Length ? rows[r][c] : '_';
                Vector3 center = new Vector3(c * cellSize + x0, 0f, (nRows - 1 - r) * cellSize + z0);

                switch (ch)
                {
                    case '#':
                        Box("Wall", center, 0f, wallHeight, wallMaterial);
                        break;

                    case 'D':
                        Floor(center);
                        Box("Door Lintel", center, doorHeight, wallHeight, wallMaterial);
                        break;

                    case 'W':
                        Box("Window Sill", center, 0f, sillHeight, wallMaterial);
                        Box("Window Top", center, sillHeight + windowHeight, wallHeight, wallMaterial);
                        break;

                    case '.':
                        Floor(center);
                        if (addCeiling) Ceiling(center);
                        break;

                    case 'L':
                        Floor(center);
                        if (addCeiling) Ceiling(center);
                        AddLight(center);
                        break;
                }
            }
        }
    }

    void Floor(Vector3 center)
    {
        Box("Floor", center, -0.2f, 0f, floorMaterial);
    }

    void Ceiling(Vector3 center)
    {
        Box("Ceiling", center, wallHeight, wallHeight + 0.2f, wallMaterial);
    }

    void AddLight(Vector3 center)
    {
        GameObject go = new GameObject("Room Light");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(center.x, wallHeight - 0.5f, center.z);
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.intensity = lightIntensity;
        l.range = lightRange;
    }

    // A cube that fills one grid cell between heights y0 and y1
    void Box(string pieceName, Vector3 center, float y0, float y1, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = pieceName;
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(center.x, (y0 + y1) / 2f, center.z);
        go.transform.localScale = new Vector3(cellSize, y1 - y0, cellSize);
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
    }
}