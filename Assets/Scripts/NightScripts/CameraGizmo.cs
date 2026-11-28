using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class CameraGizmo : MonoBehaviour
{
    [SerializeField] [Min(2)] private int GridResolution = 16;
    [SerializeField] [Min(0.1f)] private float MaxDistance = 30f;
    [SerializeField] private Color GizmoColor = Color.cyan;
    [SerializeField] private bool DrawGizmos = true;

    private void OnDrawGizmos()
    {
        if (!DrawGizmos)
            return;
        var cameras = GetComponentsInChildren<Camera>(true);

        foreach (var cam in cameras) DrawCameraGizmo(cam);
    }

    private void DrawCameraGizmo(Camera cam)
    {
        Gizmos.color = Color.darkGray;
        Gizmos.DrawSphere(cam.transform.position, 0.18f);
        var resolution = Mathf.Max(2, GridResolution);
        var points = new Vector3[resolution + 1, resolution + 1];
        var hitSomething = new bool[resolution + 1, resolution + 1];

        for (var y = 0; y <= resolution; y++)
        for (var x = 0; x <= resolution; x++)
        {
            var viewportX = (float)x / resolution;
            var viewportY = (float)y / resolution;

            var ray = cam.ViewportPointToRay(
                new Vector3(viewportX, viewportY, 0f)
            );

            if (Physics.Raycast(
                    ray,
                    out var hit,
                    MaxDistance,
                    cam.cullingMask,
                    QueryTriggerInteraction.Ignore))
            {
                points[x, y] = hit.point;
                hitSomething[x, y] = true;
            }
        }

        Gizmos.color = GizmoColor;

        // Draw a wireframe grid across the visible surfaces.
        for (var y = 0; y < resolution; y++)
        for (var x = 0; x < resolution; x++)
        {
            if (!hitSomething[x, y])
                continue;

            // Horizontal edge.
            if (hitSomething[x + 1, y])
                Gizmos.DrawLine(
                    points[x, y],
                    points[x + 1, y]
                );

            // Vertical edge.
            if (hitSomething[x, y + 1])
                Gizmos.DrawLine(
                    points[x, y],
                    points[x, y + 1]
                );
        }

        // Complete the outer edges of the grid.
        for (var i = 0; i < resolution; i++)
        {
            if (hitSomething[i, resolution] &&
                hitSomething[i + 1, resolution])
                Gizmos.DrawLine(
                    points[i, resolution],
                    points[i + 1, resolution]
                );

            if (hitSomething[resolution, i] &&
                hitSomething[resolution, i + 1])
                Gizmos.DrawLine(
                    points[resolution, i],
                    points[resolution, i + 1]
                );
        }

        // Draw the four main corner rays and their outline.
        Vector3[] cornerViewportPoints =
        {
            new(0f, 0f, 0f), // Bottom-left
            new(0f, 1f, 0f), // Top-left
            new(1f, 1f, 0f), // Top-right
            new(1f, 0f, 0f) // Bottom-right
        };

        var corners = new Vector3[4];
        var cornerHits = new bool[4];

        for (var i = 0; i < 4; i++)
        {
            var ray = cam.ViewportPointToRay(cornerViewportPoints[i]);

            if (Physics.Raycast(
                    ray,
                    out var hit,
                    MaxDistance,
                    cam.cullingMask,
                    QueryTriggerInteraction.Ignore))
            {
                corners[i] = hit.point;
                cornerHits[i] = true;
            }
            else
            {
                corners[i] = ray.origin + ray.direction * MaxDistance;
            }

            Gizmos.DrawLine(ray.origin, corners[i]);
        }

        // Connect the four corners into an outline.
        for (var i = 0; i < 4; i++)
        {
            var next = (i + 1) % 4;

            if (cornerHits[i] && cornerHits[next]) Gizmos.DrawLine(corners[i], corners[next]);
        }

#if UNITY_EDITOR
        Handles.color = GizmoColor;
        Handles.Label(
            cam.transform.position + Vector3.up * 0.3f,
            cam.name
        );
#endif
    }
}