using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RoomDatabase", menuName = "FazTech/Room Database")]
public class RoomDatabase : ScriptableObject
{
    public List<RoomInfo> Rooms = new();
    
    public RoomInfo GetRoomInfo(string roomID)
    {
        return Rooms.Find(r => r.name == roomID);
    }

    public GameObject GetRoomPrefab(string roomID)
    {
        var room = GetRoomInfo(roomID);
        return room != null ? room.RoomPrefab : null;
    }

    public GameObject GetNightPrefab(string roomID)
    {
        var room = GetRoomInfo(roomID);
        return room != null ? room.NightPrefab : null;
    }
}