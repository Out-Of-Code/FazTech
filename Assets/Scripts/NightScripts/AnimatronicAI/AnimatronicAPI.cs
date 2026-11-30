using System.Collections.Generic;
using System.Linq;
using FazTech.AIDictionary;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Events;
using Random = UnityEngine.Random;

public abstract class AnimatronicAPI : MonoBehaviour
{
    [Header("Personality")] [SerializeField]
    protected AnimatronicPersonality Personality;

    [Range(0, 20)] [SerializeField] protected int AILevel = 5;
    [SerializeField] protected bool AutoMove;
    [SerializeField] public float MoveTimer;
    [SerializeField] [ReadOnly] protected NodeInfo CurrentNode;
    [SerializeField] [ReadOnly] protected NodeInfo PreviousNode;

    [Header("Knowledge")] [SerializeField] [ReadOnly]
    public AnimatronicKnowledge Knowledge = new();

    protected float timerInterval = 1f / 60f;

    public class Footprint
    {
        public Vector3[] Corners;
        public GameObject Room;
    }

    public enum MapSide
    {
        Left,
        Right,
        Bottom,
        Top
    }

    public struct RoomBounds
    {
        public GameObject Room;
        public Vector3[] Corners;
    }

    public struct RoomTest
    {
        public bool Blocked;
    }


    #region On

    public UnityEvent OnKill;
    public UnityEvent OnMove;
    public UnityEvent OnReset;

    #endregion

    #region Do

    public void DoToggleAutoMove()
    {
        AutoMove = !AutoMove;
    }

    public void DoStopMovement()
    {
        AutoMove = false;
    }

    public void DoStartMovement()
    {
        AutoMove = true;
    }

    public void DoResetMoveTimer()
    {
        MoveTimer = Personality.GeneralInfo.MoveInterval;
    }

    public void DoKill()
    {
        OnKill.Invoke();
    }

    public void DoMoveEvent()
    {
        OnMove.Invoke();
        // later when we set up actual movement, we can rename it DoMove and add logic or just keep it like this
    }

    public void DoResetEvent()
    {
        OnReset.Invoke();
        // same with DoMoveEvent, and also DoReset should be triggered when they get resetted like Freddy getting sent back to the stage when he bonks the door
    }

    public bool DoAttemptMove()
    {
        if (AILevel <= 0)
            return false;

        var Roll = Random.Range(1, 21);

        if (Roll > AILevel)
            return false;
        return true;
    }

    public void DoUpdatePos(Vector3 Position, Transform MovingObject)
    {
        MovingObject.position = Position;
    }

    public void DoUpdateRotation(Quaternion Rotation, Transform MovingObject)
    {
        MovingObject.rotation = Rotation;
    }

    public void DoChangeParent(GameObject Parent, GameObject Target)
    {
        Target.transform.parent = Parent.transform;
    }

    public void DoMoveTowards(Pose Position, Transform MovingObject)
    {
        DoUpdatePos(Position.position, MovingObject);
        DoUpdateRotation(Position.rotation, MovingObject);
    }

    public void DoMoveToNode(GameObject Node, GameObject Target)
    {
        AnimatronicAPI animatronic = Target.GetComponent<AnimatronicAPI>();

        GameObject MovingObject = Target.transform.parent.gameObject;

        if (DoUpdateNode(
                Node.GetComponent<NodeInfo>(),
                Target.transform.parent.GetComponentInParent<NodeInfo>(),
                animatronic))
        {
            DoChangeParent(Node, MovingObject);
            DoMoveTowards(
                new Pose(Node.transform.position, Node.transform.rotation),
                MovingObject.transform
            );

            DoMoveEvent();
        }
        else
        {
            Debug.LogWarning("Node couldn't update!");
        }
    }

    public bool DoUpdateNode(NodeInfo Destination, NodeInfo Current, AnimatronicAPI animatronic)
    {
        if (Current.OccupyingAnimatronic == animatronic && Destination.OccupyingAnimatronic == null)
        {
            PreviousNode = Current;
            CurrentNode = Destination;
            DoDiscoverRoom(Destination);

            Destination.OccupyingAnimatronic = animatronic;
            Current.OccupyingAnimatronic = null;
            return true;
        }

        if (Current.OccupyingAnimatronic == null && Destination.OccupyingAnimatronic == null)
        {
            Debug.LogWarning("Current did not assign correctly!");
            PreviousNode = Current;
            CurrentNode = Destination;
            Current.OccupyingAnimatronic = null;
            Destination.OccupyingAnimatronic = animatronic;
            DoDiscoverRoom(Destination);
            return true;
        }

        if (Current.OccupyingAnimatronic == animatronic && Destination.OccupyingAnimatronic != null &&
            Destination.OccupyingAnimatronic != animatronic)
        {
            Debug.LogWarning("Destination is occupied!");
            return false;
        }

        if (Destination.OccupyingAnimatronic == animatronic)
        {
            Debug.LogWarning("Already at destination!");
            PreviousNode = Current;
            CurrentNode = Destination;
            return true;
        }

        return false;
    }

    public float DoTryNode(
        NodeInfo Node,
        NodeInfo CurrentNode,
        AnimatronicPersonality personality,
        bool IgnoreBacktrack = false)
    {
        float num = 0;
        if (Node == null || CurrentNode == null)
            return -1f;

        var Connection = CurrentNode.ConnectedNodes
            .FirstOrDefault(cn => cn.Node == Node.gameObject);

        if (Connection == null || !personality.AllowConnection.Allowed ||
            !personality.AllowConnection.Connection.Contains(Connection.Connection))
            return -1f;

        if (!personality.AllowEnteringOccupiedRooms.Allowed && Node.gameObject.transform.parent
                .GetComponentsInChildren<NodeInfo>().Any(r => r.OccupyingAnimatronic != null &&
                                                              r.OccupyingAnimatronic != this))
            return -1f;

        if (!IgnoreBacktrack &&
            !personality.AllowBacktrack.Allowed &&
            Node == PreviousNode)
            return -1f;

        if (!personality.AllowSameRoomMovement.Allowed &&
            Node.transform.parent == CurrentNode.transform.parent)
            return -1f;

        if (!personality.AllowOfficeEntry.Allowed && Node.transform.parent.name.Contains("Office"))
            return -1f;

        foreach (PreferConnection P in personality.PreferConnection)
        {
            if (P.Connection == Connection.Connection)
            {
                num += P.PreferWeight;
            }
        }

        var CandidateRoom = FindKnownRoom(GetRoomRoot(Node));

        if (CandidateRoom != null && CandidateRoom.Depth >= 0)
        {
            var MaxDepth = Knowledge.Map.Rooms
                .Where(r => r != null)
                .Select(r => r.Depth)
                .DefaultIfEmpty(0)
                .Max();

            if (MaxDepth > 0)
            {
                var DepthPreference =
                    CandidateRoom.Depth / (float)MaxDepth;

                if (!personality.AllowCenterNavigate.Allowed)
                    // Lower depth = closer to the edge.
                    num += 1f - DepthPreference;
            }
        }

        return num;
    }


    public void DoDiscoverRoom(NodeInfo EnteredNode)
    {
        if (!Personality.Intelligence.KnowMap || EnteredNode == null)
            return;

        var Room = GetRoomRoot(EnteredNode);
        var Changed = false;

        if (FindKnownRoom(Room) == null)
        {
            AddKnownRoom(Room);
            Changed = true;
        }

        // Discover adjacent rooms through authoritative RoomNode connections.
        foreach (var RoomNode in Room.GetComponentsInChildren<RoomNode>(true))
        {
            if (RoomNode == null || RoomNode.ConnectedNode == null)
                continue;

            var AdjacentRoom = GetRoomRoot(RoomNode.ConnectedNode);

            if (AdjacentRoom == null)
                continue;

            if (FindKnownRoom(AdjacentRoom) == null)
            {
                AddKnownRoom(AdjacentRoom);
                Changed = true;
            }
        }

        // Preserve the animatronic's individual NodeInfo navigation knowledge.
        foreach (var Node in Room.GetComponentsInChildren<NodeInfo>(true))
        foreach (var Connection in Node.ConnectedNodes)
        {
            if (Connection == null || Connection.Node == null)
                continue;

            var Destination =
                Connection.Node.GetComponent<NodeInfo>();

            if (Destination == null)
                continue;

            // Do not discover rooms through NodeInfo connections.
            // Only record navigation connections whose rooms are known.
            if (FindKnownRoom(GetRoomRoot(Destination)) == null)
                continue;

            var AlreadyKnown = Knowledge.Map.Connections.Exists(c =>
                c.From == Node &&
                c.To == Destination &&
                c.Connection == Connection.Connection);

            if (!AlreadyKnown)
            {
                Knowledge.Map.Connections.Add(new KnownNodeConnection
                {
                    From = Node,
                    To = Destination,
                    Connection = Connection.Connection
                });

                Changed = true;
            }
        }

        if (Changed)
            DoUpdateKnownMap();
    }


    public GameObject GetRoomRoot(RoomNode node)
    {
        if (node == null || node.transform.parent == null ||
            node.transform.parent.parent == null)
            return null;

        return node.transform.parent.parent.gameObject;
    }

    public GameObject GetRoomRoot(NodeInfo node)
    {
        if (node == null || node.transform.parent == null)
            return null;

        return node.transform.parent.gameObject;
    }


    public KnownRoom FindKnownRoom(GameObject room)
    {
        return Knowledge.Map.Rooms.Find(r => r.Room == room);
    }

    public KnownRoom AddKnownRoom(GameObject room)
    {
        var known = FindKnownRoom(room);

        if (known != null)
            return known;

        known = new KnownRoom
        {
            Room = room,
            Depth = -1
        };

        Knowledge.Map.Rooms.Add(known);
        return known;
    }


    public void DoInitializeKnownMap(NodeInfo StartingNode)
    {
        Knowledge.Map.Rooms.Clear();
        Knowledge.Map.Connections.Clear();

        if (!Personality.Intelligence.KnowMap || StartingNode == null)
            return;

        var StartingRoom = GetRoomRoot(StartingNode);

        if (StartingRoom == null)
            return;

        Queue<GameObject> Queue = new();
        HashSet<GameObject> Visited = new();

        Queue.Enqueue(StartingRoom);
        Visited.Add(StartingRoom);

        // BFS: discover every room reachable through RoomNode connections.
        while (Queue.Count > 0)
        {
            var CurrentRoom = Queue.Dequeue();

            AddKnownRoom(CurrentRoom);

            foreach (var RoomNode in
                     CurrentRoom.GetComponentsInChildren<RoomNode>(true))
            {
                if (RoomNode == null || RoomNode.ConnectedNode == null)
                    continue;

                var AdjacentRoom = GetRoomRoot(RoomNode.ConnectedNode);

                if (AdjacentRoom == null || !Visited.Add(AdjacentRoom))
                    continue;

                Queue.Enqueue(AdjacentRoom);
            }
        }

        // Now that every reachable room is known, collect its
        // individual NodeInfo navigation connections.
        foreach (var KnownRoom in Knowledge.Map.Rooms)
        {
            if (KnownRoom == null || KnownRoom.Room == null)
                continue;

            foreach (var Node in
                     KnownRoom.Room.GetComponentsInChildren<NodeInfo>(true))
            {
                if (Node == null)
                    continue;

                foreach (var Connection in Node.ConnectedNodes)
                {
                    if (Connection == null || Connection.Node == null)
                        continue;

                    var Destination =
                        Connection.Node.GetComponent<NodeInfo>();

                    if (Destination == null)
                        continue;

                    var DestinationRoom = GetRoomRoot(Destination);

                    if (FindKnownRoom(DestinationRoom) == null)
                        continue;

                    var AlreadyKnown = Knowledge.Map.Connections.Exists(c =>
                        c.From == Node &&
                        c.To == Destination &&
                        c.Connection == Connection.Connection);

                    if (AlreadyKnown)
                        continue;

                    Knowledge.Map.Connections.Add(new KnownNodeConnection
                    {
                        From = Node,
                        To = Destination,
                        Connection = Connection.Connection
                    });
                }
            }
        }

        DoUpdateKnownMap();
    }


    public void DoUpdateKnownMap()
    {
        Knowledge.Map.Rooms.RemoveAll(r => r == null || r.Room == null);

        Knowledge.Map.Connections.RemoveAll(c =>
            c == null ||
            c.From == null ||
            c.To == null ||
            !Knowledge.Map.Rooms.Exists(r => r.Room == GetRoomRoot(c.From)) ||
            !Knowledge.Map.Rooms.Exists(r => r.Room == GetRoomRoot(c.To)) ||
            !c.From.ConnectedNodes.Exists(n =>
                n.Node == c.To.gameObject &&
                n.Connection == c.Connection)
        );

        DoCalculateMapDepth();
    }


    public void DoCalculateMapDepth()
    {
        // Every part of the geometry calculation uses known rooms only.
        var Footprints = GetKnownFootprints();

        Dictionary<KnownRoom, HashSet<KnownRoom>> Graph = new();

        Dictionary<RoomNode, KnownRoom> RoomNodeOwners = new();

        foreach (var Room in Knowledge.Map.Rooms)
        {
            Room.Depth = -1;
            Graph[Room] = new HashSet<KnownRoom>();

            if (Room.Room == null)
                continue;

            foreach (var Node in
                     Room.Room.GetComponentsInChildren<RoomNode>(true))
                if (Node != null)
                    RoomNodeOwners[Node] = Room;
        }

        // Build an undirected graph from RoomNode connections.
        foreach (var Entry in RoomNodeOwners)
        {
            var Node = Entry.Key;
            var From = Entry.Value;

            if (Node.ConnectedNode == null)
                continue;

            // If the destination RoomNode isn't in the known map,
            // its room is unknown and must not participate.
            if (!RoomNodeOwners.TryGetValue(
                    Node.ConnectedNode, out var To))
                continue;

            if (From == To)
                continue;

            Graph[From].Add(To);
            Graph[To].Add(From);
        }

        if (Footprints.Count == 0)
            return;

        // The map rectangle is calculated from known footprints only.
        CalculateMapBounds(
            Footprints,
            out var MapMin,
            out var MapMax
        );

        // Identify depth-zero rooms using only known geometry.
        foreach (var Room in Knowledge.Map.Rooms)
        {
            if (Room.Room == null)
                continue;

            if (!TryGetRoomBounds(Room.Room, Footprints, out var Bounds))
                continue;

            var Test = TestRoom(
                Bounds,
                MapMin,
                MapMax,
                Footprints
            );

            if (!Test.Blocked) Room.Depth = 0;
        }

        // Multi-source BFS from all known depth-zero rooms.
        Queue<KnownRoom> Queue = new();

        foreach (var Room in Knowledge.Map.Rooms)
        {
            if (Room.Depth != 0)
                continue;

            Queue.Enqueue(Room);
        }

        while (Queue.Count > 0)
        {
            var Current = Queue.Dequeue();

            foreach (var Neighbor in Graph[Current])
            {
                if (Neighbor.Depth != -1)
                    continue;

                Neighbor.Depth = Current.Depth + 1;
                Queue.Enqueue(Neighbor);
            }
        }
    }

    public void DoInitializeKnowledge()
    {
        Knowledge.KnowsOffice = Personality.Intelligence.KnowOffice;
        Knowledge.KnowsUpgrades = Personality.Intelligence.KnowUpgrades;

        DoInitializeKnownMap(CurrentNode);
    }

    public virtual void DoInitializeAI()
    {
        DoInitializeKnowledge();
        DoResetMoveTimer();
    }

    public void DoDiscoverOffice()
    {
        Knowledge.KnowsOffice = true;
        Knowledge.KnowsUpgrades = true;
    }

    public void DoForgetKnowledge()
    {
        if (!Personality.Intelligence.ForgetAfterNight)
            return;

        Knowledge.KnowsOffice = Personality.Intelligence.KnowOffice;
        Knowledge.KnowsUpgrades = Personality.Intelligence.KnowUpgrades;

        Knowledge.Map.Rooms.Clear();
        Knowledge.Map.Connections.Clear();
    }

    #endregion

    #region Set

    public void SetAILevel(int Level)
    {
        AILevel = Mathf.Clamp(Level, 0, 20);
    }

    public void SetAutoMove(bool Enabled)
    {
        AutoMove = Enabled;
    }

    public void SetMoveInterval(string Seconds)
    {
        if (float.TryParse(Seconds, out var parsedFloat))
            Personality.GeneralInfo.MoveInterval = Mathf.Max(0.1f, parsedFloat);
    }

    public void SetMoveTimer(float Seconds)
    {
        MoveTimer = Mathf.Max(0f, Seconds);
    }

    public void SetActive(bool Active, GameObject Target)
    {
        Target.SetActive(Active);
    }

    #endregion

    #region Get

    public bool GetAllowConnection(ConnectionType Connection)
    {
        return Personality.AllowConnection.Allowed &&
               Personality.AllowConnection.Connection.Contains(
                   Connection);
    }

    public int GetAILevel()
    {
        return AILevel;
    }

    public float GetMoveInterval()
    {
        return Personality.GeneralInfo.MoveInterval;
    }

    public bool GetAutoMove()
    {
        return AutoMove;
    }

    public float GetMoveTimer()
    {
        return MoveTimer;
    }

    public bool GetAllowConnection()
    {
        return Personality.AllowConnection.Allowed;
    }

    public List<ConnectionType> GetAllowConnectionType()
    {
        return Personality.AllowConnection.Connection;
    }

    public bool GetAllowBacktrack()
    {
        return Personality.AllowBacktrack.Allowed;
    }

    public bool GetAllowEnteringOccupiedRooms()
    {
        return Personality.AllowEnteringOccupiedRooms.Allowed;
    }

    public bool GetAllowCenterNavigate()
    {
        return Personality.AllowCenterNavigate.Allowed;
    }

    public bool GetAllowCamMove()
    {
        return Personality.AllowCamMove.Allowed;
    }

    public bool GetAllowWander()
    {
        return Personality.AllowWander.Allowed;
    }

    public bool GetAllowAwayMovement()
    {
        return Personality.AllowAwayMovement.Allowed;
    }

    public bool GetAllowIndirectMovement()
    {
        return Personality.AllowIndirectMovement.Allowed;
    }

    public bool GetAllowOfficeEntry()
    {
        return Personality.AllowOfficeEntry.Allowed;
    }

    public bool GetAllowSameRoomMovement()
    {
        return Personality.AllowSameRoomMovement.Allowed;
    }

    public bool GetAllowOfficeKill()
    {
        return Personality.AllowOfficeKill.Allowed;
    }

    public bool GetAllowDoorBlock()
    {
        return Personality.AllowDoorBlock.Allowed;
    }

    public bool GetAllowProceduralAnimatedMoving()
    {
        return Personality.AllowProceduralAnimatedMoving.Allowed;
    }

    public bool GetAllowMovementWhileMoving()
    {
        return Personality.AllowMovementWhileMoving.Allowed;
    }

    public bool GetAllowLightDetection()
    {
        return Personality.AllowLightDetection.Allowed;
    }

    public bool GetAllowCameraDetection()
    {
        return Personality.AllowCameraDetection.Allowed;
    }

    public bool GetAllowAudioDetection()
    {
        return Personality.AllowAudioDetection.Allowed;
    }

    public bool GetAllowPlayerDetection()
    {
        return Personality.AllowPlayerDetection.Allowed;
    }

    public bool GetAllowPlayerActionInterruption()
    {
        return Personality.AllowPlayerActionInterruption.Allowed;
    }

    public bool GetAllowOfficeAttack()
    {
        return Personality.AllowOfficeAttack.Allowed;
    }

    public bool GetAllowRemoteAttack()
    {
        return Personality.AllowRemoteAttack.Allowed;
    }

    public bool GetAllowInstantKill()
    {
        return Personality.AllowInstantKill.Allowed;
    }

    public bool GetAllowAttackInterruption()
    {
        return Personality.AllowAttackInterruption.Allowed;
    }

    public bool GetAllowAttackCooldown()
    {
        return Personality.AllowAttackCooldown.Allowed;
    }

    public bool GetAllowMultipleAttacks()
    {
        return Personality.AllowMultipleAttacks.Allowed;
    }

    public bool GetAllowAttackRetreat()
    {
        return Personality.AllowAttackRetreat.Allowed;
    }

    public bool GetAllowPlayerEscape()
    {
        return Personality.AllowPlayerEscape.Allowed;
    }

    public bool GetAllowAwarenessChange()
    {
        return Personality.AllowAwarenessChange.Allowed;
    }

    public bool GetAllowAggressionChange()
    {
        return Personality.AllowAggressionChange.Allowed;
    }

    public bool GetAllowBehaviorEscalation()
    {
        return Personality.AllowBehaviorEscalation.Allowed;
    }

    public bool GetAllowBehaviorDeescalation()
    {
        return Personality.AllowBehaviorDeescalation.Allowed;
    }

    public bool GetAllowPlayerHabitDetection()
    {
        return Personality.AllowPlayerHabitDetection.Allowed;
    }

    public bool GetKnowMap()
    {
        return Personality.Intelligence.KnowMap;
    }

    public bool GetKnowAnimatronics()
    {
        return Personality.Intelligence.KnowAnimatronics;
    }

    public bool GetKnowOffice()
    {
        return Knowledge.KnowsOffice;
    }

    public bool GetKnowUpgrades()
    {
        return Knowledge.KnowsUpgrades;
    }

    public KnownMap GetKnownMap()
    {
        return Knowledge.Map;
    }

    public bool GetForgetAfterNight()
    {
        return Personality.Intelligence.ForgetAfterNight;
    }

    public bool GetAntNavigation()
    {
        return Personality.Intelligence.AntNavigation;
    }

    public List<KnownRoom> GetKnownRooms()
    {
        return Knowledge.Map.Rooms;
    }

    public List<KnownNodeConnection> GetKnownConnections()
    {
        return Knowledge.Map.Connections;
    }

    public List<Footprint> GetKnownFootprints()
    {
        List<Footprint> Result = new();

        foreach (var Known in Knowledge.Map.Rooms)
        {
            if (Known == null || Known.Room == null)
                continue;

            foreach (var Collider in
                     Known.Room.GetComponentsInChildren<BoxCollider>(true))
            {
                if (Collider == null || Collider.gameObject.name != "Collider")
                    continue;

                Result.Add(new Footprint
                {
                    Room = Known.Room,
                    Corners = GetColliderCorners(Collider)
                });
            }
        }

        return Result;
    }

    public Vector3[] GetColliderCorners(BoxCollider Collider)
    {
        var Center = Collider.center;
        var Half = Collider.size * 0.5f;

        // The collider's parent is rotated 90 degrees around X.
        // Local XY therefore corresponds to world XZ.
        Vector3[] LocalCorners =
        {
            Center + new Vector3(-Half.x, -Half.y, 0f),
            Center + new Vector3(-Half.x, Half.y, 0f),
            Center + new Vector3(Half.x, Half.y, 0f),
            Center + new Vector3(Half.x, -Half.y, 0f)
        };

        var WorldCorners = new Vector3[4];

        for (var i = 0; i < 4; i++)
            WorldCorners[i] =
                Collider.transform.TransformPoint(LocalCorners[i]);

        return WorldCorners;
    }

    public bool TryGetRoomBounds(
        GameObject Room,
        List<Footprint> Footprints,
        out RoomBounds Bounds)
    {
        Bounds = new RoomBounds();

        Vector3 Min = new(
            float.PositiveInfinity,
            float.PositiveInfinity,
            float.PositiveInfinity
        );

        Vector3 Max = new(
            float.NegativeInfinity,
            float.NegativeInfinity,
            float.NegativeInfinity
        );

        var Found = false;

        foreach (var Footprint in Footprints)
        {
            if (Footprint.Room != Room)
                continue;

            foreach (var WorldCorner in Footprint.Corners)
            {
                var Local =
                    Room.transform.InverseTransformPoint(WorldCorner);

                Min = Vector3.Min(Min, Local);
                Max = Vector3.Max(Max, Local);

                Found = true;
            }
        }

        if (!Found)
            return false;

        var CenterY = (Min.y + Max.y) * 0.5f;

        Vector3[] Corners =
        {
            Room.transform.TransformPoint(
                new Vector3(Min.x, CenterY, Min.z)),

            Room.transform.TransformPoint(
                new Vector3(Min.x, CenterY, Max.z)),

            Room.transform.TransformPoint(
                new Vector3(Max.x, CenterY, Max.z)),

            Room.transform.TransformPoint(
                new Vector3(Max.x, CenterY, Min.z))
        };

        Bounds = new RoomBounds
        {
            Room = Room,
            Corners = Corners
        };

        return true;
    }

    public MapSide GetNearestMapSide(
        RoomBounds Bounds,
        Vector2 MapMin,
        Vector2 MapMax)
    {
        var RoomMinX = float.PositiveInfinity;
        var RoomMaxX = float.NegativeInfinity;
        var RoomMinZ = float.PositiveInfinity;
        var RoomMaxZ = float.NegativeInfinity;

        foreach (var Corner in Bounds.Corners)
        {
            RoomMinX = Mathf.Min(RoomMinX, Corner.x);
            RoomMaxX = Mathf.Max(RoomMaxX, Corner.x);
            RoomMinZ = Mathf.Min(RoomMinZ, Corner.z);
            RoomMaxZ = Mathf.Max(RoomMaxZ, Corner.z);
        }

        var Left = RoomMinX - MapMin.x;
        var Right = MapMax.x - RoomMaxX;
        var Bottom = RoomMinZ - MapMin.y;
        var Top = MapMax.y - RoomMaxZ;

        var Nearest = Left;
        var Result = MapSide.Left;

        if (Right < Nearest)
        {
            Nearest = Right;
            Result = MapSide.Right;
        }

        if (Bottom < Nearest)
        {
            Nearest = Bottom;
            Result = MapSide.Bottom;
        }

        if (Top < Nearest)
            Result = MapSide.Top;

        return Result;
    }

    public void GetFacingRoomFace(
        RoomBounds Bounds,
        Vector2 MapMin,
        Vector2 MapMax,
        out int FaceIndex,
        out Vector3 FaceStart,
        out Vector3 FaceEnd,
        out Vector3 Direction)
    {
        var Side = GetNearestMapSide(Bounds, MapMin, MapMax);

        var TargetDirection = Side switch
        {
            MapSide.Left => Vector3.left,
            MapSide.Right => Vector3.right,
            MapSide.Bottom => Vector3.back,
            _ => Vector3.forward
        };

        var Corners = Bounds.Corners;

        Vector3[] Normals =
        {
            -Bounds.Room.transform.right,
            Bounds.Room.transform.forward,
            Bounds.Room.transform.right,
            -Bounds.Room.transform.forward
        };

        int[,] FaceCorners =
        {
            { 0, 1 },
            { 1, 2 },
            { 2, 3 },
            { 3, 0 }
        };

        FaceIndex = 0;
        var BestDot = float.NegativeInfinity;

        for (var i = 0; i < 4; i++)
        {
            var Normal = Vector3.ProjectOnPlane(
                Normals[i], Vector3.up
            ).normalized;

            var Dot = Vector3.Dot(Normal, TargetDirection);

            if (Dot > BestDot)
            {
                BestDot = Dot;
                FaceIndex = i;
            }
        }

        FaceStart = Corners[FaceCorners[FaceIndex, 0]];
        FaceEnd = Corners[FaceCorners[FaceIndex, 1]];

        Direction = Vector3.ProjectOnPlane(
            Normals[FaceIndex], Vector3.up
        ).normalized;
    }
    
    public List<GameObject> GetValidNodes(bool ignoreBacktrack)
    {
        List<GameObject> validNodes = new();

        foreach (var connection in CurrentNode.ConnectedNodes)
        {
            if (connection == null || connection.Node == null)
                continue;

            NodeInfo destination =
                connection.Node.GetComponent<NodeInfo>();

            if (destination == null)
                continue;
            
            float preference = DoTryNode(
                destination,
                CurrentNode,
                Personality,
                ignoreBacktrack
            );
            Debug.Log(
                $"IgnoreBacktrack={ignoreBacktrack} | " +
                $"From={(CurrentNode != null ? CurrentNode.name : "NULL")} | " +
                $"To={(destination != null ? destination.name : "NULL")} | " +
                $"Preference={preference} | " +
                $"Previous={(PreviousNode != null ? PreviousNode.name : "NULL")}"
            );

            if (preference < 0f)
                continue;

            validNodes.Add(connection.Node);
        }

        return validNodes;
    }

    #endregion

    #region Misc.

    public void CalculateMapBounds(
        List<Footprint> Footprints,
        out Vector2 Min,
        out Vector2 Max)
    {
        Min = new Vector2(
            float.PositiveInfinity,
            float.PositiveInfinity
        );

        Max = new Vector2(
            float.NegativeInfinity,
            float.NegativeInfinity
        );

        foreach (var Footprint in Footprints)
        foreach (var Corner in Footprint.Corners)
        {
            Min.x = Mathf.Min(Min.x, Corner.x);
            Min.y = Mathf.Min(Min.y, Corner.z);

            Max.x = Mathf.Max(Max.x, Corner.x);
            Max.y = Mathf.Max(Max.y, Corner.z);
        }
    }

    public RoomTest TestRoom(
        RoomBounds Bounds,
        Vector2 MapMin,
        Vector2 MapMax,
        List<Footprint> Footprints)
    {
        GetFacingRoomFace(
            Bounds,
            MapMin,
            MapMax,
            out var FaceIndex,
            out var FaceStart,
            out var FaceEnd,
            out var Direction
        );

        var ValidStart = TryExtendPointToMapBoundary(
            FaceStart, Direction, MapMin, MapMax,
            out var ExtendedStart, out var StartDistance
        );

        var ValidEnd = TryExtendPointToMapBoundary(
            FaceEnd, Direction, MapMin, MapMax,
            out var ExtendedEnd, out var EndDistance
        );

        var Blocked = !ValidStart || !ValidEnd;

        if (!Blocked &&
            StartDistance <= 0.01f &&
            EndDistance <= 0.01f)
            return new RoomTest { Blocked = false };

        if (!Blocked)
        {
            Vector2[] Extension =
            {
                new(FaceStart.x, FaceStart.z),
                new(FaceEnd.x, FaceEnd.z),
                new(ExtendedEnd.x, ExtendedEnd.z),
                new(ExtendedStart.x, ExtendedStart.z)
            };

            foreach (var Footprint in Footprints)
            {
                if (Footprint.Room == Bounds.Room)
                    continue;

                var Other = new Vector2[4];

                for (var i = 0; i < 4; i++)
                    Other[i] = new Vector2(
                        Footprint.Corners[i].x,
                        Footprint.Corners[i].z
                    );

                if (PolygonsIntersect(Extension, Other))
                {
                    Blocked = true;
                    break;
                }
            }
        }

        return new RoomTest { Blocked = Blocked };
    }

    public bool TryExtendPointToMapBoundary(
        Vector3 Point,
        Vector3 Direction,
        Vector2 MapMin,
        Vector2 MapMax,
        out Vector3 ExtendedPoint,
        out float Distance)
    {
        ExtendedPoint = Point;
        Distance = 0f;

        Direction = Vector3.ProjectOnPlane(
            Direction, Vector3.up
        ).normalized;

        if (Direction.sqrMagnitude < 0.000001f)
            return false;

        var Nearest = float.PositiveInfinity;

        if (Direction.x > 0.000001f)
        {
            var T = (MapMax.x - Point.x) / Direction.x;
            if (T >= -0.01f)
                Nearest = Mathf.Min(Nearest, Mathf.Max(0f, T));
        }
        else if (Direction.x < -0.000001f)
        {
            var T = (MapMin.x - Point.x) / Direction.x;
            if (T >= -0.01f)
                Nearest = Mathf.Min(Nearest, Mathf.Max(0f, T));
        }

        if (Direction.z > 0.000001f)
        {
            var T = (MapMax.y - Point.z) / Direction.z;
            if (T >= -0.01f)
                Nearest = Mathf.Min(Nearest, Mathf.Max(0f, T));
        }
        else if (Direction.z < -0.000001f)
        {
            var T = (MapMin.y - Point.z) / Direction.z;
            if (T >= -0.01f)
                Nearest = Mathf.Min(Nearest, Mathf.Max(0f, T));
        }

        if (float.IsInfinity(Nearest))
            return false;

        Distance = Nearest;
        ExtendedPoint = Point + Direction * Distance;

        return true;
    }

    public bool PolygonsIntersect(Vector2[] A, Vector2[] B)
    {
        return !HasSeparatingAxis(A, B) &&
               !HasSeparatingAxis(B, A);
    }

    public bool HasSeparatingAxis(Vector2[] Source, Vector2[] Other)
    {
        for (var i = 0; i < Source.Length; i++)
        {
            var Edge =
                Source[(i + 1) % Source.Length] - Source[i];

            if (Edge.sqrMagnitude < 0.000001f)
                continue;

            var Axis = new Vector2(-Edge.y, Edge.x).normalized;

            ProjectPolygon(Source, Axis, out var MinA, out var MaxA);
            ProjectPolygon(Other, Axis, out var MinB, out var MaxB);

            if (MaxA < MinB - 0.001f ||
                MaxB < MinA - 0.001f)
                return true;
        }

        return false;
    }

    public void ProjectPolygon(
        Vector2[] Polygon,
        Vector2 Axis,
        out float Min,
        out float Max)
    {
        Min = float.PositiveInfinity;
        Max = float.NegativeInfinity;

        foreach (var Point in Polygon)
        {
            var Projection = Vector2.Dot(Point, Axis);
            Min = Mathf.Min(Min, Projection);
            Max = Mathf.Max(Max, Projection);
        }
    }

    #endregion
}