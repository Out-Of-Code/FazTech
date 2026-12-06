using System.IO;
using UnityEngine;

public class PreDayLoader : MonoBehaviour
{
    [SerializeField] private RoomDatabase RoomDatabase;
    [SerializeField] private RoomInventory RoomInventory;
    [SerializeField] private AnimatronicInventory AnimatronicInventory;
    [SerializeField] private RoomPlacement RoomPlacement;

    private void Awake()
    {
        LoadRoomInventory();
        LoadAnimatronicInventory();
        LoadPizzeria();

        RoomInventory.InitializeUI();
    }

    private void LoadRoomInventory()
    {
        string path = Path.Combine(
            Application.persistentDataPath,
            "playerSave.json"
        );

        if (!File.Exists(path))
        {
            Debug.Log("No save file found. Using default inventory.");
            return;
        }

        string json = File.ReadAllText(path);
        GameSave save = JsonUtility.FromJson<GameSave>(json);

        if (save == null || save.RoomInventory == null)
        {
            Debug.LogError("Invalid room inventory save!");
            return;
        }

        foreach (var entry in save.RoomInventory)
        {
            RoomInfo room = RoomDatabase.GetRoomInfo(entry.RoomID);

            if (room == null)
            {
                Debug.LogWarning("Unknown Room ID: " + entry.RoomID);
                continue;
            }

            RoomInventory.SetRoomQuantity(room, entry.Quantity);
        }
    }
    private void LoadAnimatronicInventory()
    {
        string path = Path.Combine(Application.persistentDataPath, "playerSave.json");

        if (!File.Exists(path))
        {
            Debug.Log("No save file found. Using default animatronic inventory.");
            return;
        }

        string json = File.ReadAllText(path);
        GameSave save = JsonUtility.FromJson<GameSave>(json);

        if (save == null || save.AnimatronicSaves == null)
        {
            Debug.LogError("Invalid animatronic inventory save!");
            return;
        }

        AnimatronicInventory.Animatronics.Clear();

        foreach (var entry in save.AnimatronicSaves)
        {
            if (entry.Animatronic == null)
                continue;

            AnimatronicInventory.AddAnimatronic(entry.Animatronic);
        }
        Debug.Log($"Loaded {AnimatronicInventory.Animatronics.Count} owned animatronics.");

        foreach (var animatronic in AnimatronicInventory.Animatronics)
        {
            Debug.Log($"ID: {animatronic.ID} | Personality: {animatronic.PersonalityID}");
        }
    }
    private void LoadPizzeria()
    {
        string path = Path.Combine(
            Application.persistentDataPath,
            "playerSave.json"
        );

        if (!File.Exists(path))
        {
            Debug.Log("No save file found. Keeping default pizzeria.");
            return;
        }

        string json = File.ReadAllText(path);
        GameSave save = JsonUtility.FromJson<GameSave>(json);

        if (save == null || save.Pizzeria == null || save.Pizzeria.Rooms == null)
        {
            Debug.LogError("Invalid pizzeria save!");
            return;
        }

        RoomPlacement.LoadSavedRooms(save.Pizzeria.Rooms, RoomDatabase);
    }
}