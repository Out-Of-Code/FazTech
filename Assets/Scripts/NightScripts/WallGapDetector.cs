using System.Collections.Generic;
using UnityEngine;

public class WallGapDetector : MonoBehaviour
{
    private readonly List<BoxCollider> WallColliders = new();

    public void SetRooms(IEnumerable<GameObject> rooms)
    {
        WallColliders.Clear();

        foreach (GameObject room in rooms)
        {
            Transform walls = room.transform.Find("Walls");

            if (walls == null)
            {
                Debug.LogWarning($"Room {room.name} has no Walls parent!");
                continue;
            }

            WallColliders.AddRange(
                walls.GetComponentsInChildren<BoxCollider>(true)
            );
        }

        Debug.Log($"WallGapDetector: Found {WallColliders.Count} wall colliders.");
    }

    private void OnDrawGizmosSelected()
    {
        Matrix4x4 PreviousMatrix = Gizmos.matrix;
        Color PreviousColor = Gizmos.color;

        Gizmos.color = Color.cyan;

        foreach (BoxCollider wall in WallColliders)
        {
            if (wall == null)
                continue;

            Gizmos.matrix = wall.transform.localToWorldMatrix;

            Gizmos.DrawWireCube(wall.center, wall.size);
        }

        Gizmos.matrix = PreviousMatrix;
        Gizmos.color = PreviousColor;
    }
}
