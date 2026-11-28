using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public class WallMapExporter
{
    private const float PixelsPerUnit = 100f;

    [MenuItem("Tools/Export Wall Map")]
    public static void ExportWallMap()
    {
        var walls = GameObject.Find("Walls");

        if (walls == null)
        {
            Debug.LogError("Couldn't find a GameObject named 'Walls'.");
            return;
        }

        var cubes = walls.GetComponentsInChildren<Transform>();

        if (cubes.Length <= 1)
        {
            Debug.LogError("No wall cubes found under Walls.");
            return;
        }

        var minX = float.MaxValue;
        var maxX = float.MinValue;
        var minZ = float.MaxValue;
        var maxZ = float.MinValue;

        // Find the overall bounds of the map.
        foreach (var cube in cubes)
        {
            if (cube == walls)
                continue;

            var pos = cube.position;
            var size = cube.localScale;

            minX = Mathf.Min(minX, pos.x - size.x / 2f);
            maxX = Mathf.Max(maxX, pos.x + size.x / 2f);
            minZ = Mathf.Min(minZ, pos.z - size.z / 2f);
            maxZ = Mathf.Max(maxZ, pos.z + size.z / 2f);
        }

        var width = Mathf.CeilToInt((maxX - minX) * PixelsPerUnit);
        var height = Mathf.CeilToInt((maxZ - minZ) * PixelsPerUnit);

        var svg = new StringBuilder();

        svg.AppendLine(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" " +
            $"width=\"{width}\" height=\"{height}\" " +
            $"viewBox=\"0 0 {width} {height}\">"
        );

        // Draw each wall cube.
        foreach (var cube in cubes)
        {
            if (cube == walls)
                continue;

            var pos = cube.position;
            var size = cube.localScale;

            var x = (pos.x - size.x / 2f - minX) * PixelsPerUnit;
            var y = (maxZ - (pos.z + size.z / 2f)) * PixelsPerUnit;

            var w = size.x * PixelsPerUnit;
            var h = size.z * PixelsPerUnit;

            svg.AppendLine(
                $"<rect x=\"{x}\" y=\"{y}\" " +
                $"width=\"{w}\" height=\"{h}\" fill=\"black\" />"
            );
        }

        svg.AppendLine("</svg>");

        var path = EditorUtility.SaveFilePanel(
            "Export Wall Map",
            Application.dataPath,
            "WallMap.svg",
            "svg"
        );

        if (string.IsNullOrEmpty(path))
            return;

        File.WriteAllText(path, svg.ToString());

        Debug.Log($"Wall map exported to: {path}");
        EditorUtility.RevealInFinder(path);
    }
}