using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class GameSave
{
    public PizzeriaSave Pizzeria = new();
    public List<AnimatronicSave> AnimatronicSaves = new();
    public List<RoomInventoryEntrySave> RoomInventory = new();
    // Future:
    // public int Money;
    // public List<string> Unlocks;
    // public ...
}

[Serializable]
public class AnimatronicSave
{
    public OwnedAnimatronic Animatronic;
}

[Serializable]
public class RoomInventoryEntrySave
{
    public string RoomID;
    public int Quantity;
}

[Serializable]
public class PizzeriaSave
{
    public List<SavedRoom> Rooms = new();
}

[Serializable]
public class SavedRoom
{
    public string RoomID;
    public string InstanceID;
    public Vector3 Position;
    public Quaternion Rotation;

    public List<SavedNodeConnection> Connections = new();
    public List<SavedAnimatronicAssignment> Animatronics = new();
}

[Serializable]
public class SavedAnimatronicAssignment
{
    public string AnimatronicID;
    public string NodeID;
}

[Serializable]
public class SavedNodeConnection
{
    public int NodeIndex;
    public string ConnectedRoomInstanceID;
    public int ConnectedNodeIndex;
    public ConnectionType ConnectionType;
}

public class SaveSystem : MonoBehaviour
{
    public GameSave Save = new();
    [SerializeField] private AnimatronicInventory AnimatronicInventory;
    [SerializeField] private RoomInventory RoomInventory;
    [SerializeField] private AnimatronicDatabase AnimatronicDatabase;

    public void SavePizzeria(RoomPlacement placement)
    {
        print("Saved");
        Save.Pizzeria.Rooms.Clear();
        Debug.Log($"Rooms available to save: {placement.AllRooms.Count}");
        foreach (var room in placement.AllRooms)
        {
            var roomSave = new SavedRoom();

            roomSave.RoomID = room.RoomTransform.GetComponent<RoomInstance>().RoomData.name;
            roomSave.InstanceID = room.InstanceID;
            //we're just gonna ignore the possible 'System.NullReferenceException'
            roomSave.Position = room.RoomTransform.position;
            roomSave.Rotation = room.RoomTransform.rotation;
            foreach (var node in room.Nodes)
            {
                if (node.ConnectedNode == null)
                    continue;
                var DestRoom = placement.AllRooms.FirstOrDefault(r =>
                    r.Nodes.Contains(node.ConnectedNode));

                if (DestRoom == null)
                    continue;

                var currentRoomIndex = placement.AllRooms.IndexOf(room);
                var destinationRoomIndex = placement.AllRooms.IndexOf(DestRoom);

                if (currentRoomIndex > destinationRoomIndex)
                    continue;

                var currentNodeIndex = Array.IndexOf(room.Nodes, node);
                var destinationNodeIndex = Array.IndexOf(DestRoom.Nodes, node.ConnectedNode);

                // If both nodes belong to the same room, avoid saving the pair twice.
                if (currentRoomIndex == destinationRoomIndex &&
                    currentNodeIndex > destinationNodeIndex)
                    continue;
                var nodeSave = new SavedNodeConnection();
                nodeSave.NodeIndex = currentNodeIndex;
                nodeSave.ConnectedRoomInstanceID = DestRoom.InstanceID;
                nodeSave.ConnectedNodeIndex = destinationNodeIndex;
                nodeSave.ConnectionType = node.Connection;
                roomSave.Connections.Add(nodeSave);
            }

            Debug.Log($"Saving {roomSave.RoomID} with ID: {roomSave.InstanceID}");
            Save.Pizzeria.Rooms.Add(roomSave);
        }
        SaveRoomInventory();
        SaveAnimatronicInventory();
        var json = JsonUtility.ToJson(Save, true);
        File.WriteAllText(Path.Combine(Application.persistentDataPath, "playerSave.json"), json);
        Debug.Log(Application.persistentDataPath);
        SceneManager.LoadScene("Night");
    }
    
    public void SaveRoomInventory()
    {
        Save.RoomInventory.Clear();

        foreach (var room in RoomInventory.Rooms)
        {
            var entry = new RoomInventoryEntrySave
            {
                RoomID = room.RoomData.name,
                Quantity = room.Quantity
            };

            Save.RoomInventory.Add(entry);
        }
    }
    public void SaveAnimatronicInventory()
    {
        Save.AnimatronicSaves.Clear();

        foreach (var animatronic in AnimatronicInventory.Animatronics)
        {
            Save.AnimatronicSaves.Add(new AnimatronicSave
            {
                Animatronic = animatronic
            });
        }
    }
}