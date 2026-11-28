using System.Collections.Generic;
using UnityEngine;

public class WallGapDetector : MonoBehaviour
{
    [SerializeField, Min(0f)] private float MaxFaceSeparation = 2f;

    [Header("Doorway Gap Filler")] [SerializeField]
    private GameObject FillerWallPrefab;

    [SerializeField] private float NodeHeightOffset = 9.5f;

    [SerializeField, Min(0.1f)] private float MaxDoorHalfWidth = 10f;

    [SerializeField, Min(0.1f)] private float FillerWallHeight = 3f;

    [SerializeField, Min(0.01f)] private float FillerWallThickness = 0.3f;
    
    [SerializeField]
    private float ForwardOffset = 0f;

    [SerializeField]
    private float RightOffset = 0f;

    [SerializeField]
    private float UpOffset = 0f;


    private class RoomWalls
    {
        public GameObject Room;
        public List<BoxCollider> Colliders = new();
    }

    private class RoomPair
    {
        public GameObject RoomA;
        public GameObject RoomB;

        public List<BoxCollider> CandidateWallsA = new();
        public List<BoxCollider> CandidateWallsB = new();
    }

    private struct WallFace
    {
        public Vector3 Center;
        public Vector3 Normal;
        public Vector3 AxisU;
        public Vector3 AxisV;
        public Vector3[] Corners;
    }

    private readonly List<RoomWalls> AllRoomWalls = new();
    private readonly List<RoomPair> ConnectedRoomPairs = new();
    private readonly Dictionary<RoomNode, GameObject> NodeOwners = new();
    private readonly List<GameObject> SpawnedFillers = new();

    public void SetRooms(IEnumerable<GameObject> rooms)
    {
        AllRoomWalls.Clear();
        ConnectedRoomPairs.Clear();
        NodeOwners.Clear();
        ClearSpawnedFillers();

        Physics.SyncTransforms();

        foreach (GameObject room in rooms)
        {
            Transform walls = room.transform.Find("Walls");

            if (walls == null)
            {
                Debug.LogWarning($"Room {room.name} has no Walls parent!");
                continue;
            }

            RoomWalls roomWalls = new RoomWalls
            {
                Room = room
            };

            roomWalls.Colliders.AddRange(
                walls.GetComponentsInChildren<BoxCollider>(true)
            );

            AllRoomWalls.Add(roomWalls);

            foreach (RoomNode node in room.GetComponentsInChildren<RoomNode>(true))
            {
                NodeOwners[node] = room;
            }
        }

        foreach (KeyValuePair<RoomNode, GameObject> entry in NodeOwners)
        {
            RoomNode node = entry.Key;
            GameObject roomA = entry.Value;

            if (node.ConnectedNode == null)
                continue;

            if (!NodeOwners.TryGetValue(node.ConnectedNode, out GameObject roomB))
                continue;

            if (roomA == roomB)
                continue;

            if (roomA.GetInstanceID() > roomB.GetInstanceID())
                continue;

            RoomPair pair = new RoomPair
            {
                RoomA = roomA,
                RoomB = roomB
            };

            ConnectedRoomPairs.Add(pair);
            FindCandidateWalls(pair);

            RoomWalls wallsA = AllRoomWalls.Find(x => x.Room == roomA);
            RoomWalls wallsB = AllRoomWalls.Find(x => x.Room == roomB);

            if (wallsA != null && wallsB != null)
            {
                BridgeDoorGap(node, wallsA.Colliders, wallsB.Colliders);
            }
        }

        Debug.Log(
            $"WallGapDetector: Found {AllRoomWalls.Count} rooms, " +
            $"{ConnectedRoomPairs.Count} connected room pairs, " +
            $"spawned {SpawnedFillers.Count} filler walls."
        );
    }

    private void ClearSpawnedFillers()
    {
        for (int i = 0; i < SpawnedFillers.Count; i++)
        {
            if (SpawnedFillers[i] != null)
            {
                Destroy(SpawnedFillers[i]);
            }
        }

        SpawnedFillers.Clear();
    }

    private void BridgeDoorGap(RoomNode nodeA, List<BoxCollider> wallsA, List<BoxCollider> wallsB)
    {
        if (FillerWallPrefab == null)
            return;

        // Use the node midpoint only as a rough search reference for which doorway we are near
        Vector3 approxDoorPos = nodeA.ConnectedNode != null
            ? (nodeA.transform.position + nodeA.ConnectedNode.transform.position) * 0.5f
            : nodeA.transform.position;
        approxDoorPos.y -= NodeHeightOffset;

        // Direction across the doorway width and direction walking through the doorway
        Vector3 acrossDoor = new Vector3(nodeA.transform.up.x, 0f, nodeA.transform.up.z).normalized;
        Vector3 throughDoor = Vector3.Cross(Vector3.up, acrossDoor).normalized;

        // Locate the actual doorway jamb walls on both sides in Room A and Room B
        BoxCollider leftWallA = FindClosestJambWall(approxDoorPos, -acrossDoor, throughDoor, wallsA);
        BoxCollider rightWallA = FindClosestJambWall(approxDoorPos, acrossDoor, throughDoor, wallsA);

        BoxCollider leftWallB = FindClosestJambWall(approxDoorPos, -acrossDoor, throughDoor, wallsB);
        BoxCollider rightWallB = FindClosestJambWall(approxDoorPos, acrossDoor, throughDoor, wallsB);

        Quaternion fillerRot = Quaternion.LookRotation(throughDoor, Vector3.up);

        FillJambGap(approxDoorPos, -acrossDoor, throughDoor, fillerRot, leftWallA, leftWallB);
        FillJambGap(approxDoorPos, acrossDoor, throughDoor, fillerRot, rightWallA, rightWallB);
    }

    private BoxCollider FindClosestJambWall(Vector3 refPos, Vector3 sideDir, Vector3 throughDir,
        List<BoxCollider> walls)
    {
        BoxCollider best = null;
        float bestScore = float.PositiveInfinity;

        foreach (BoxCollider col in walls)
        {
            if (col == null)
                continue;

            Vector3 closest = col.ClosestPoint(refPos);
            Vector3 offset = closest - refPos;
            offset.y = 0f;

            float sideDist = Vector3.Dot(offset, sideDir);
            float throughDist = Mathf.Abs(Vector3.Dot(offset, throughDir));

            // Must be on the correct side of the doorway and close to the doorway plane
            if (sideDist > 0.05f && sideDist < MaxDoorHalfWidth && throughDist < MaxFaceSeparation)
            {
                float score = sideDist + throughDist * 2f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = col;
                }
            }
        }

        return best;
    }

    private void FillJambGap(
        Vector3 refPos,
        Vector3 sideDir,
        Vector3 throughDir,
        Quaternion rot,
        BoxCollider wallA,
        BoxCollider wallB)
    {
        if (wallA == null || wallB == null)
            return;

        Vector3 edgePointA = wallA.ClosestPoint(refPos);
        Vector3 edgePointB = wallB.ClosestPoint(refPos);

        float distA = Vector3.Dot(edgePointA - refPos, sideDir);
        float distB = Vector3.Dot(edgePointB - refPos, sideDir);

        float gapWidth = Mathf.Abs(distA - distB);
        if (gapWidth <= 0.02f)
            return;

        bool aIsWider = distA > distB;
        BoxCollider targetWall = aIsWider ? wallA : wallB;
        Vector3 targetEdge = aIsWider ? edgePointA : edgePointB;

        // Anchor to targetWall's inner edge and step back across half the gap
        Vector3 spawnPos = targetEdge - sideDir * (gapWidth * 0.5f);
        spawnPos.y = refPos.y;

        // Apply your Inspector offsets relative to the doorway orientation
        spawnPos += throughDir * ForwardOffset + sideDir * RightOffset + Vector3.up * UpOffset;

        GameObject filler = Instantiate(FillerWallPrefab, spawnPos, rot, transform);
        filler.transform.localScale = new Vector3(gapWidth, FillerWallHeight, FillerWallThickness);

        MeshRenderer mr = targetWall.GetComponent<MeshRenderer>()
                          ?? targetWall.GetComponentInChildren<MeshRenderer>()
                          ?? targetWall.GetComponentInParent<MeshRenderer>();

        if (mr != null)
        {
            MeshRenderer fillerRenderer = filler.GetComponent<MeshRenderer>()
                                          ?? filler.GetComponentInChildren<MeshRenderer>();

            if (fillerRenderer != null)
                fillerRenderer.sharedMaterial = mr.sharedMaterial;
        }

        SpawnedFillers.Add(filler);
    }




    private WallFace[] GetWallFaces(BoxCollider wall)
    {
        WallFace[] Faces = new WallFace[6];

        Vector3 HalfSize = wall.size * 0.5f;
        Vector3 Center = wall.center;

        Vector3[] Axes =
        {
            Vector3.right,
            Vector3.up,
            Vector3.forward
        };

        int FaceIndex = 0;

        for (int Axis = 0; Axis < 3; Axis++)
        {
            int OtherAxisA = (Axis + 1) % 3;
            int OtherAxisB = (Axis + 2) % 3;

            for (int Sign = -1; Sign <= 1; Sign += 2)
            {
                Vector3 FaceCenter = Center +
                                     Axes[Axis] * HalfSize[Axis] * Sign;

                Vector3 OffsetA = Axes[OtherAxisA] * HalfSize[OtherAxisA];
                Vector3 OffsetB = Axes[OtherAxisB] * HalfSize[OtherAxisB];

                Vector3[] LocalCorners =
                {
                    FaceCenter - OffsetA - OffsetB,
                    FaceCenter + OffsetA - OffsetB,
                    FaceCenter + OffsetA + OffsetB,
                    FaceCenter - OffsetA + OffsetB
                };

                Vector3[] WorldCorners = new Vector3[4];

                for (int i = 0; i < 4; i++)
                    WorldCorners[i] = wall.transform.TransformPoint(LocalCorners[i]);

                Vector3 WorldNormal =
                    wall.transform.TransformDirection(Axes[Axis] * Sign).normalized;

                Faces[FaceIndex++] = new WallFace
                {
                    Center = wall.transform.TransformPoint(FaceCenter),
                    Normal = WorldNormal,
                    AxisU = (WorldCorners[1] - WorldCorners[0]).normalized,
                    AxisV = (WorldCorners[3] - WorldCorners[0]).normalized,
                    Corners = WorldCorners
                };
            }
        }

        return Faces;
    }

    private Vector2 GetProjectionRange(Vector3[] corners, Vector3 axis)
    {
        float Min = float.PositiveInfinity;
        float Max = float.NegativeInfinity;

        foreach (Vector3 corner in corners)
        {
            float Projection = Vector3.Dot(corner, axis);

            Min = Mathf.Min(Min, Projection);
            Max = Mathf.Max(Max, Projection);
        }

        return new Vector2(Min, Max);
    }

    private bool FacesMatch(WallFace FaceA, WallFace FaceB)
    {
        // The two faces must point toward one another.
        if (Vector3.Dot(FaceA.Normal, FaceB.Normal) > -0.95f)
            return false;

        // Their separation must be reasonably small.
        float Separation = Mathf.Abs(
            Vector3.Dot(FaceB.Center - FaceA.Center, FaceA.Normal)
        );

        if (Separation > MaxFaceSeparation)
            return false;

        // Compare the face rectangles in FaceA's coordinate system.
        Vector2 RangeAU = GetProjectionRange(FaceA.Corners, FaceA.AxisU);
        Vector2 RangeBU = GetProjectionRange(FaceB.Corners, FaceA.AxisU);

        Vector2 RangeAV = GetProjectionRange(FaceA.Corners, FaceA.AxisV);
        Vector2 RangeBV = GetProjectionRange(FaceB.Corners, FaceA.AxisV);

        float OverlapU = Mathf.Min(RangeAU.y, RangeBU.y) -
                         Mathf.Max(RangeAU.x, RangeBU.x);

        float OverlapV = Mathf.Min(RangeAV.y, RangeBV.y) -
                         Mathf.Max(RangeAV.x, RangeBV.x);

        return OverlapU > 0.05f && OverlapV > 0.05f;
    }

    private bool WallsMatch(BoxCollider wallA, BoxCollider wallB)
    {
        WallFace[] FacesA = GetWallFaces(wallA);
        WallFace[] FacesB = GetWallFaces(wallB);
        foreach (WallFace FaceA in FacesA)
        {
            foreach (WallFace FaceB in FacesB)
            {
                if (FacesMatch(FaceA, FaceB))
                    return true;
            }
        }

        return false;
    }

    private void FindCandidateWalls(RoomPair pair)
    {
        RoomWalls WallsA = AllRoomWalls.Find(x => x.Room == pair.RoomA);
        RoomWalls WallsB = AllRoomWalls.Find(x => x.Room == pair.RoomB);
        if (WallsA == null || WallsB == null)
            return;
        foreach (BoxCollider wallA in WallsA.Colliders)
        {
            foreach (BoxCollider wallB in WallsB.Colliders)
            {
                if (!WallsMatch(wallA, wallB))
                    continue;
                if (!pair.CandidateWallsA.Contains(wallA))
                    pair.CandidateWallsA.Add(wallA);
                if (!pair.CandidateWallsB.Contains(wallB))
                    pair.CandidateWallsB.Add(wallB);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Matrix4x4 PreviousMatrix = Gizmos.matrix;
        Color PreviousColor = Gizmos.color;
// All walls: cyan.
        Gizmos.color = Color.cyan;
        foreach (RoomWalls room in AllRoomWalls)
        {
            foreach (BoxCollider wall in room.Colliders)
            {
                if (wall == null)
                    continue;
                Gizmos.matrix = wall.transform.localToWorldMatrix;
                Gizmos.DrawWireCube(wall.center, wall.size);
            }
        }

// Candidate walls: magenta.
        Gizmos.color = Color.magenta;
        foreach (RoomPair pair in ConnectedRoomPairs)
        {
            foreach (BoxCollider wall in pair.CandidateWallsA)
            {
                if (wall == null)
                    continue;
                Gizmos.matrix = wall.transform.localToWorldMatrix;
                Gizmos.DrawWireCube(wall.center, wall.size);
            }

            foreach (BoxCollider wall in pair.CandidateWallsB)
            {
                if (wall == null)
                    continue;
                Gizmos.matrix = wall.transform.localToWorldMatrix;
                Gizmos.DrawWireCube(wall.center, wall.size);
            }
        }

// Logical room connections: yellow.
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.color = Color.yellow;
        foreach (RoomPair pair in ConnectedRoomPairs)
        {
            if (pair.RoomA == null || pair.RoomB == null)
                continue;
            Gizmos.DrawLine(
                pair.RoomA.transform.position,
                pair.RoomB.transform.position
            );
        }

        Gizmos.matrix = PreviousMatrix;
        Gizmos.color = PreviousColor;
    }
}