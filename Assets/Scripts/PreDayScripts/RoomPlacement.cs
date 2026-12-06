using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[Serializable]
public class Room
{
    public string InstanceID;
    public Transform RoomTransform;
    public RoomNode[] Nodes;
}

[Serializable]
public class RoomTransformBackup
{
    public Transform Room;
    public Vector3 Position;
    public Quaternion Rotation;
}

public class RoomPlacement : MonoBehaviour
{
    public Room RoomSelected;
    public List<Room> AllRooms = new();
    public LineRenderer ConnectionLine;
    public RoomInventory Inventory;
    public List<GameObject> Offices = new();
    public GameObject OfficeEntryPrefab;
    public Transform OfficeContent;
    public GameObject OfficeMenu;
    public Vector2 OfficeMenuOffset = new(20, 20);
    private List<Transform> DragGroup;
    private Vector3 DragOffset;
    private RoomNode SelectedNode;
    private Vector3 WorldMousePos;
    private bool LoadedFromSave;

    private void Start()
    {
        RoomSelected = new Room();

        if (!LoadedFromSave)
            RegisterExistingRooms();

        CreateOfficeButtons();
    }

    private void Update()
    {
        var mouseRay = Camera.main.ScreenPointToRay(Input.mousePosition);
        var placementPlane = new Plane(Vector3.up, Vector3.zero);

        if (placementPlane.Raycast(mouseRay, out var Distance)) WorldMousePos = mouseRay.GetPoint(Distance);
        if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject())
        {
            print("Mouse Down");

            var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            var hits = Physics.RaycastAll(ray, 100f);

            var clickedNodes = new RoomNode[hits.Length];
            var nodeCount = 0;

            foreach (var hit in hits)
            {
                var node = hit.transform.GetComponent<RoomNode>();

                if (node != null && node.ConnectedNode != null)
                {
                    var connectedNode = node.ConnectedNode;

                    var nodesOverlap = Physics.ComputePenetration(
                        node.GetComponent<Collider>(),
                        node.transform.position,
                        node.transform.rotation,
                        connectedNode.GetComponent<Collider>(),
                        connectedNode.transform.position,
                        connectedNode.transform.rotation,
                        out var direction,
                        out var distance
                    );

                    if (nodesOverlap)
                    {
                        node.ConnectedNode = null;
                        connectedNode.ConnectedNode = null;

                        print("Disconnected " + node.name + " from " + connectedNode.name);
                        return;
                    }
                }
                else if (node != null)
                {
                    clickedNodes[nodeCount] = node;
                    nodeCount++;
                }
            }

            if (nodeCount >= 2)
            {
                var firstNode = clickedNodes[0];
                RoomNode secondNode = null;

                for (var i = 1; i < nodeCount; i++)
                    if (clickedNodes[i].Connection == firstNode.Connection &&
                        clickedNodes[i].transform.parent != firstNode.transform.parent)
                    {
                        secondNode = clickedNodes[i];
                        break;
                    }

                if (secondNode != null)
                {
                    ConnectNodes(firstNode, secondNode);
                    print("Automatically connected " + firstNode.name + " to " + secondNode.name);
                }
                else
                {
                    print("No compatible overlapping nodes found.");
                }
            }
            else if (nodeCount == 1)
            {
                SelectedNode = clickedNodes[0];
                ConnectionLine.gameObject.SetActive(true);
            }

            OfficeMenu.SetActive(false);
            if (nodeCount == 0 && hits.Length > 0)
            {
                RoomSelected.RoomTransform = hits[0].transform.parent;
                if (RoomSelected.RoomTransform.gameObject.name.Contains("Office"))
                {
                    OpenOfficeMenu(RoomSelected.RoomTransform.gameObject);
                }
                else
                {
                    RoomSelected.Nodes = RoomSelected.RoomTransform.GetComponentsInChildren<RoomNode>();

                    DragGroup = GetConnectedRooms(RoomSelected.RoomTransform);

                    DragOffset = RoomSelected.RoomTransform.position - WorldMousePos;
                }
            }
        }

        if (SelectedNode != null && Input.GetMouseButton(0))
        {
            ConnectionLine.SetPosition(0, SelectedNode.transform.position);
            ConnectionLine.SetPosition(1, WorldMousePos);
        }
        else if (RoomSelected.RoomTransform != null &&
                 DragGroup != null &&
                 Input.GetMouseButton(0))
        {
            if (!DragGroup.Exists(room => room.name.Contains("Office"))) DragGroupTowardMouse();
        }

        if (Input.GetMouseButtonUp(0))
        {
            if (RoomSelected.RoomTransform != null &&
                Inventory.IsPointerInsideInventory(Input.mousePosition))
                if (DragGroup != null && !DragGroup.Exists(r => r.name.Contains("Office")))
                    ReturnGroupToInventory(DragGroup);

            RoomSelected.RoomTransform = null;
            RoomSelected.Nodes = null;
            var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (SelectedNode != null &&
                Physics.Raycast(ray, out hit, 100f))
            {
                var targetNode = hit.transform.GetComponent<RoomNode>();

                if (targetNode != null) ConnectNodes(SelectedNode, targetNode);
            }

            DragGroup = null;
            ConnectionLine.gameObject.SetActive(false);
            SelectedNode = null;
        }
    }

    private List<Transform> GetConnectedRooms(Transform startingRoom)
    {
        var visitedRooms = new List<Transform>();
        var roomsToCheck = new Queue<Transform>();

        roomsToCheck.Enqueue(startingRoom);

        while (roomsToCheck.Count > 0)
        {
            var currentRoom = roomsToCheck.Dequeue();

            if (visitedRooms.Contains(currentRoom))
                continue;

            visitedRooms.Add(currentRoom);

            var nodes = currentRoom.GetComponentsInChildren<RoomNode>();

            foreach (var node in nodes)
                if (node.ConnectedNode != null)
                {
                    var connectedRoom = node.ConnectedNode.transform.parent;

                    if (!visitedRooms.Contains(connectedRoom))
                        roomsToCheck.Enqueue(connectedRoom);
                }
        }

        return visitedRooms;
    }

    private List<RoomTransformBackup> SaveGroupTransforms(List<Transform> group)
    {
        var backups = new List<RoomTransformBackup>();

        foreach (var room in group)
            backups.Add(new RoomTransformBackup
            {
                Room = room,
                Position = room.position,
                Rotation = room.rotation
            });

        return backups;
    }

    private void RestoreGroupTransforms(List<RoomTransformBackup> backups)
    {
        foreach (var backup in backups)
        {
            backup.Room.position = backup.Position;
            backup.Room.rotation = backup.Rotation;
        }
    }

    private bool HasRoomCollision(List<Transform> movingGroup)
    {
        foreach (var movingRoom in movingGroup)
        {
            var movingColliders = movingRoom.GetComponentsInChildren<Collider>();

            foreach (var room in AllRooms)
            {
                if (room.RoomTransform == null ||
                    movingGroup.Contains(room.RoomTransform))
                    continue;

                var stationaryColliders =
                    room.RoomTransform.GetComponentsInChildren<Collider>();

                foreach (var movingCollider in movingColliders)
                {
                    if (movingCollider.transform.parent != movingRoom ||
                        movingCollider.gameObject.name != "Collider")
                        continue;

                    foreach (var stationaryCollider in stationaryColliders)
                    {
                        if (stationaryCollider.transform.parent != room.RoomTransform ||
                            stationaryCollider.gameObject.name != "Collider")
                            continue;

                        var overlapping = Physics.ComputePenetration(
                            movingCollider,
                            movingCollider.transform.position,
                            movingCollider.transform.rotation,
                            stationaryCollider,
                            stationaryCollider.transform.position,
                            stationaryCollider.transform.rotation,
                            out var direction,
                            out var distance
                        );

                        if (overlapping)
                            return true;
                    }
                }
            }
        }

        return false;
    }

    private void DragGroupTowardMouse()
    {
        var targetPosition = DragOffset + WorldMousePos;
        var movement = targetPosition - RoomSelected.RoomTransform.position;

        // Divide movement into small steps to prevent passing through rooms.
        var steps = Mathf.Max(1, Mathf.CeilToInt(movement.magnitude / 0.05f));
        var step = movement / steps;

        for (var i = 0; i < steps; i++)
        {
            // First try moving diagonally.
            if (TryMoveGroup(step))
                continue;

            // If blocked, try moving along each axis separately.
            var horizontal = new Vector3(step.x, 0, 0);
            var vertical = new Vector3(0, 0, step.z);

            if (Mathf.Abs(step.x) >= Mathf.Abs(step.z))
            {
                TryMoveGroup(horizontal);
                TryMoveGroup(vertical);
            }
            else
            {
                TryMoveGroup(vertical);
                TryMoveGroup(horizontal);
            }
        }
    }

    private bool TryMoveGroup(Vector3 movement)
    {
        if (movement.sqrMagnitude < 0.000001f)
            return false;

        foreach (var room in DragGroup) room.position += movement;

        if (HasRoomCollision(DragGroup))
        {
            foreach (var room in DragGroup) room.position -= movement;

            return false;
        }

        return true;
    }

    private void ConnectNodes(RoomNode firstNode, RoomNode secondNode)
    {
        if (firstNode == secondNode ||
            firstNode.ConnectedNode != null ||
            secondNode.ConnectedNode != null ||
            firstNode.Connection != secondNode.Connection ||
            firstNode.transform.parent == secondNode.transform.parent)
            return;

        var selectedGroup = GetConnectedRooms(firstNode.transform.parent);
        var targetGroup = GetConnectedRooms(secondNode.transform.parent);

        var sameGroup = selectedGroup.Contains(secondNode.transform.parent);

        if (sameGroup)
        {
            var nodesOverlap = Physics.ComputePenetration(
                firstNode.GetComponent<Collider>(),
                firstNode.transform.position,
                firstNode.transform.rotation,
                secondNode.GetComponent<Collider>(),
                secondNode.transform.position,
                secondNode.transform.rotation,
                out var direction,
                out var distance
            );

            if (nodesOverlap)
            {
                firstNode.ConnectedNode = secondNode;
                secondNode.ConnectedNode = firstNode;
                print("Connected overlapping nodes in the same group.");
            }
            else
            {
                print("Cannot connect nodes in the same group unless they overlap.");
            }

            return;
        }

        var selectedHasOffice = selectedGroup.Exists(room => room.name.Contains("Office")
        );

        var movingGroup = selectedHasOffice ? targetGroup : selectedGroup;

        var movingNode = selectedHasOffice ? secondNode : firstNode;
        var stationaryNode = selectedHasOffice ? firstNode : secondNode;

        var backups = SaveGroupTransforms(movingGroup);

        var angle = Vector3.SignedAngle(
            movingNode.transform.right,
            -stationaryNode.transform.right,
            Vector3.up
        );

        var rotation = Quaternion.AngleAxis(angle, Vector3.up);
        var pivot = movingNode.transform.parent.position;

        foreach (var room in movingGroup)
        {
            room.position = pivot + rotation * (room.position - pivot);
            room.rotation = rotation * room.rotation;
        }

        var offset = stationaryNode.transform.position - movingNode.transform.position;

        foreach (var room in movingGroup) room.position += offset;

        if (HasRoomCollision(movingGroup))
        {
            RestoreGroupTransforms(backups);
            print("Connection rejected: room collision.");
            return;
        }

        firstNode.ConnectedNode = secondNode;
        secondNode.ConnectedNode = firstNode;

        print("Rooms successfully connected.");
    }

    public void RegisterRoom(GameObject roomObject)
    {
        var existingRoom = AllRooms.Find(r => r.RoomTransform == roomObject.transform);

        if (existingRoom != null)
        {
            if (string.IsNullOrEmpty(existingRoom.InstanceID))
                existingRoom.InstanceID = Guid.NewGuid().ToString();

            return;
        }

        var newRoom = new Room();

        newRoom.InstanceID = Guid.NewGuid().ToString();
        newRoom.RoomTransform = roomObject.transform;
        newRoom.Nodes = roomObject.GetComponentsInChildren<RoomNode>();

        AllRooms.Add(newRoom);
        Debug.Log($"Registered {roomObject.name} with ID: {newRoom.InstanceID}");
    }

    private void RegisterExistingRooms()
    {
        var existingRooms = FindObjectsByType<RoomInstance>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        Debug.Log($"Found {existingRooms.Length} RoomInstances.");

        foreach (var room in existingRooms)
        {
            Debug.Log($"Found room: {room.name}");
            RegisterRoom(room.gameObject);
        }

        Debug.Log($"Registered {AllRooms.Count} rooms.");
    }

    public GameObject SpawnRoom(RoomInfo roomData, Vector3 position)
    {
        var newRoom = Instantiate(
            roomData.RoomPrefab,
            position,
            Quaternion.Euler(90f, 0f, 0f)
        );

        RegisterRoom(newRoom);

        return newRoom;
    }

    public Vector3 GetMouseWorldPosition()
    {
        return WorldMousePos;
    }

    public void StartDraggingSpawnedRoom(GameObject roomObject)
    {
        RoomSelected.RoomTransform = roomObject.transform;
        RoomSelected.Nodes = roomObject.GetComponentsInChildren<RoomNode>();

        DragGroup = new List<Transform> { roomObject.transform };

        DragOffset = roomObject.transform.position - WorldMousePos;
    }

    public void RemoveSpawnedRoom(GameObject roomObject)
    {
        if (roomObject == null)
            return;

        AllRooms.RemoveAll(room => room.RoomTransform == roomObject.transform);

        if (RoomSelected.RoomTransform == roomObject.transform)
        {
            RoomSelected.RoomTransform = null;
            RoomSelected.Nodes = null;
        }

        DragGroup = null;
        RoomSelected.RoomTransform = null;
        RoomSelected.Nodes = null;

        Destroy(roomObject);
    }


    private void ReturnGroupToInventory(List<Transform> Rooms)
    {
        foreach (var room in Rooms)
        {
            var roomInstance = room.GetComponent<RoomInstance>();

            if (roomInstance)
                Inventory.ReturnRoom(roomInstance.RoomData);
            else
                Debug.LogError("No room instance on room " + room.name + "!");
            AllRooms.RemoveAll(r => r.RoomTransform == room);
            Destroy(room.gameObject);
        }
    }

    private void IsolateOffice()
    {
        var room = AllRooms.Find(r => r.RoomTransform.name.Contains("Office"));
        if (room == null || room.RoomTransform == null)
            return;
        var Office = room.RoomTransform.gameObject;
        foreach (var node in Office.GetComponentsInChildren<RoomNode>())
            if (node.ConnectedNode != null)
            {
                node.ConnectedNode.ConnectedNode = null;
                node.ConnectedNode = null;
            }
    }

    public void ChangeOffice(GameObject NewOffice)
    {
        var room = AllRooms.Find(r => r.RoomTransform.name.Contains("Office"));
        if (room == null || room.RoomTransform == null)
            return;
        var OldOffice = room.RoomTransform.gameObject;
        IsolateOffice();
        RemoveSpawnedRoom(OldOffice);
        var spawnedOffice = Instantiate(NewOffice, new Vector3(0, 0, 0), Quaternion.Euler(90f, 0f, 0f));
        RegisterRoom(spawnedOffice);
        MoveOverlappingGroups(spawnedOffice);
    }

    private void MoveOverlappingGroups(GameObject room)
    {
        var MovedRooms = new List<Transform>();
        foreach (var _room in AllRooms)
        {
            if (_room.RoomTransform == null || _room.RoomTransform == room.transform ||
                MovedRooms.Contains(_room.RoomTransform))
                continue;
            var IsColliding = RoomsCollide(room.gameObject, _room.RoomTransform.gameObject);
            if (IsColliding)
            {
                var Connected_roomGroup = GetConnectedRooms(_room.RoomTransform);
                foreach (var transform in Connected_roomGroup) MovedRooms.Add(transform);
                if (!FindAvailablePositions(Connected_roomGroup))
                    Debug.LogError("Couldn't move a room group out of the way of the new Office!");
            }
        }
    }

    private bool TryPlaceGroupAtOffset(List<Transform> group, Vector3 offset)
    {
        var doesWork = true;
        foreach (var room in group) room.position += offset;
        if (HasRoomCollision(group)) doesWork = false;
        if (doesWork) return true;
        foreach (var room in group)
            room.position -= offset;
        return false;
    }

    private bool RoomsCollide(GameObject roomOne, GameObject roomTwo)
    {
        if (roomOne == null || roomTwo == null)
            return false;
        var movingColliders = roomOne.GetComponentsInChildren<Collider>();

        var stationaryColliders =
            roomTwo.transform.GetComponentsInChildren<Collider>();

        foreach (var movingCollider in movingColliders)
        {
            if (movingCollider.transform.parent != roomOne ||
                movingCollider.gameObject.name != "Collider")
                continue;

            foreach (var stationaryCollider in stationaryColliders)
            {
                if (stationaryCollider.transform.parent != roomTwo.transform ||
                    stationaryCollider.gameObject.name != "Collider")
                    continue;

                var overlapping = Physics.ComputePenetration(
                    movingCollider,
                    movingCollider.transform.position,
                    movingCollider.transform.rotation,
                    stationaryCollider,
                    stationaryCollider.transform.position,
                    stationaryCollider.transform.rotation,
                    out var direction,
                    out var distance
                );

                if (overlapping)
                    return true;
            }
        }

        return false;
    }

    private bool FindAvailablePositions(List<Transform> group)
    {
        var loops = 1;
        while (loops <= 150)
        {
            for (var x = -loops; x <= loops; x++)
            for (var z = -loops; z <= loops; z++)
            {
                if (Mathf.Abs(x) != loops && Mathf.Abs(z) != loops)
                    continue;
                if (TryPlaceGroupAtOffset(group, new Vector3(x, 0, z))) return true;
            }

            loops += 1;
        }

        Debug.LogError("No available positions within 150 units!");
        return false;
    }

    private void CreateOfficeButtons()
    {
        foreach (var Office in Offices)
        {
            var entry = Instantiate(OfficeEntryPrefab, OfficeContent);

            var button = entry.AddComponent<OfficeSelectionButton>();

            button.Button = entry.GetComponent<Button>();
            button.prefab = Office;
            //button.Text = entry.GetComponentInChildren<TMP_Text>();
            button.Placement = this;

            var text = entry.GetComponentInChildren<TMP_Text>();
            text.text = Office.name;

            //Buttons.Add(entry);
        }
    }

    private void OpenOfficeMenu(GameObject office)
    {
        Vector2 Position = Camera.main.WorldToScreenPoint(office.transform.position);
        Position += OfficeMenuOffset;
        OfficeMenu.transform.position = Position;
        OfficeMenu.SetActive(true);
    }
    public void LoadSavedRooms(List<SavedRoom> savedRooms, RoomDatabase database)
    {
        LoadedFromSave = true;

        // Remove the default rooms from the scene.
        var existingRooms = FindObjectsByType<RoomInstance>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var room in existingRooms)
            Destroy(room.gameObject);

        AllRooms.Clear();

        // Reconstruct the saved rooms.
        foreach (var savedRoom in savedRooms)
        {
            RoomInfo roomInfo = database.GetRoomInfo(savedRoom.RoomID);

            if (roomInfo == null)
            {
                Debug.LogWarning("Unknown Room ID: " + savedRoom.RoomID);
                continue;
            }

            GameObject roomObject = Instantiate(
                roomInfo.RoomPrefab,
                savedRoom.Position,
                savedRoom.Rotation
            );

            RegisterRoom(roomObject);

            Room registeredRoom = AllRooms.Find(
                r => r.RoomTransform == roomObject.transform
            );

            registeredRoom.InstanceID = savedRoom.InstanceID;
        }
        foreach (var savedRoom in savedRooms)
        {
            Room currentRoom = AllRooms.Find(
                r => r.InstanceID == savedRoom.InstanceID
            );

            if (currentRoom == null)
                continue;

            foreach (var connection in savedRoom.Connections)
            {
                Room destinationRoom = AllRooms.Find(
                    r => r.InstanceID == connection.ConnectedRoomInstanceID
                );

                if (destinationRoom == null)
                {
                    Debug.LogWarning("Could not find connected room: " + connection.ConnectedRoomInstanceID);
                    continue;
                }

                if (connection.NodeIndex >= currentRoom.Nodes.Length ||
                    connection.ConnectedNodeIndex >= destinationRoom.Nodes.Length)
                {
                    Debug.LogWarning("Invalid node index in saved connection.");
                    continue;
                }

                RoomNode node = currentRoom.Nodes[connection.NodeIndex];
                RoomNode connectedNode = destinationRoom.Nodes[connection.ConnectedNodeIndex];

                node.ConnectedNode = connectedNode;
                connectedNode.ConnectedNode = node;
            }
        }

        Debug.Log($"Loaded {AllRooms.Count} saved rooms.");
    }
}