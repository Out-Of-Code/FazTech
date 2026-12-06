using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class RoomInventoryEntry
{
    public RoomInfo RoomData;
    public int Quantity;
}

public class RoomInventory : MonoBehaviour
{
    public List<RoomInventoryEntry> Rooms = new();
    public Transform Content;
    public GameObject RoomEntryPrefab;
    public RectTransform InventoryPanel;
    public RoomPlacement Placement; 
    private readonly List<GameObject> Buttons = new();
    private bool Initialized;

    public void InitializeUI()
    {
        if (Initialized) return;
        Initialized = true;
        foreach (var room in Rooms)
        {
            var entry = Instantiate(RoomEntryPrefab, Content);

            var button = entry.AddComponent<RoomInventoryButton>();

            button.RoomData = room.RoomData;
            button.Button = entry.GetComponent<Button>();
            button.Text = entry.GetComponentInChildren<TMP_Text>();
            button.Inventory = this;

            var text = entry.GetComponentInChildren<TMP_Text>();
            text.text = room.RoomData.DisplayName + " X" + room.Quantity;

            Buttons.Add(entry);
        }
    }

    public bool SelectRoom(RoomInventoryButton button)
    {
        if (button.RoomData == null)
            return false;

        var room = Rooms.Find(r => r.RoomData == button.RoomData);

        if (room == null || room.Quantity <= 0)
            return false;

        room.Quantity--;
        button.Text.text = room.RoomData.DisplayName + " X" + room.Quantity;

        Debug.Log("Selected room: " + button.RoomData.DisplayName);
        return true;
        //button.gameObject.SetActive(room.Quantity > 0);
    }

    public bool IsPointerInsideInventory(Vector2 screenPosition)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(
            InventoryPanel,
            screenPosition
        );
    }

    public void ReturnRoom(RoomInventoryButton button)
    {
        var room = Rooms.Find(r => r.RoomData == button.RoomData);

        if (room == null)
            return;

        room.Quantity++;
        button.Text.text = room.RoomData.DisplayName + " X" + room.Quantity;
        button.gameObject.SetActive(true);
    }

    public void ReturnRoom(RoomInfo roomData)
    {
        var room = Rooms.Find(r => r.RoomData == roomData);

        if (room == null)
            return;

        room.Quantity++;

        var button = Buttons.Find(b => b.GetComponent<RoomInventoryButton>().RoomData == roomData);
        if (button == null)
            return;
        button.GetComponent<RoomInventoryButton>().Text.text = room.RoomData.DisplayName + " X" + room.Quantity;
        button.gameObject.SetActive(true);
    }
    
    public void SetRoomQuantity(RoomInfo roomData, int quantity)
    {
        var room = Rooms.Find(r => r.RoomData == roomData);

        if (room == null)
        {
            Rooms.Add(new RoomInventoryEntry
            {
                RoomData = roomData,
                Quantity = quantity
            });
            return;
        }

        room.Quantity = quantity;
    }
}