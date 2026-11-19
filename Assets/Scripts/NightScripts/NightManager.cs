using System;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using UnityEngine.SceneManagement;
using System.IO;
using System.Collections.Generic;
using System.Linq;

public class NightManager : MonoBehaviour
{
    [Header("Room Generation")]
    [SerializeField] private RoomDatabase RoomDatabase;

    private GameSave LoadedSave;
    private Dictionary<string, GameObject> SpawnedRooms = new();
    
    
    [Header("Night Settings")]
    [SerializeField] private float NightDuration = 360f;
    public int SelectedNight = 1;

    [Header("Events")]
    public UnityEvent OnNightWon;
    
    [Header("Office Clock")]
    [SerializeField] private TMP_Text ClockText;
    
    [Header("End Screen")]
    [SerializeField] private GameObject EndScreenPanel;
    [SerializeField] private TMP_Text EndTitleText;
    [SerializeField] private TMP_Text EndMessageText;
    
    [Header("Misc.")]
    public SimpleFPSController Player;

    public CameraSystem cameraSystem;
    [SerializeField] private CameraMapGenerator CameraMapGenerator;
    
    private float TimeRemaining;
    private bool NightOver = false;

    public void LoadPizzeria()
    {
        string PathName = Path.Combine(Application.persistentDataPath, "playerSave.json");
        if (File.Exists(PathName))
        {
            string fileraw = File.ReadAllText(PathName);
            LoadedSave = JsonUtility.FromJson<GameSave>(fileraw);
            if (LoadedSave == null || LoadedSave.Pizzeria == null)
            {
                Debug.LogError("Save data is invalid!");
                return;
            }

            foreach (SavedRoom room in LoadedSave.Pizzeria.Rooms)
            {
                Quaternion NightRotation = Quaternion.Euler(
                    0f,
                    room.Rotation.eulerAngles.y,
                    room.Rotation.eulerAngles.z
                );

                GameObject RoomSpawn = Instantiate(
                    RoomDatabase.GetNightPrefab(room.RoomID),
                    room.Position,
                    NightRotation
                );
                SpawnedRooms.Add(room.InstanceID, RoomSpawn);
            }

            foreach (SavedRoom room in LoadedSave.Pizzeria.Rooms)
            {
                GameObject RoomSpawn = SpawnedRooms[room.InstanceID];
                ConnectRooms(room, RoomSpawn);
            }
            
            return;
        }
        Debug.LogError("Path does not exist at " + PathName + "!");
    }

    public void ConnectRooms(SavedRoom room, GameObject RoomSpawn)
    {
        RoomNode[] nodes = RoomSpawn.GetComponentsInChildren<RoomNode>();
        foreach (SavedNodeConnection connection in room.Connections)
        {
            GameObject destRoom;
            SpawnedRooms.TryGetValue(connection.ConnectedRoomInstanceID, out destRoom);
            if (destRoom == null)
                continue;
            RoomNode[] connectedNodes = destRoom.GetComponentsInChildren<RoomNode>();
            RoomNode CurrentNode = nodes[connection.NodeIndex]; /* retrieve using NodeIndex */;
            RoomNode DestinationNode = connectedNodes[connection.ConnectedNodeIndex];/* retrieve using ConnectedNodeIndex */;

            CurrentNode.ConnectedNode = DestinationNode;
            DestinationNode.ConnectedNode = CurrentNode;
            NodeInfo[] AINodes = RoomSpawn.GetComponentsInChildren<NodeInfo>();
            NodeInfo[] DestAINodes = destRoom.GetComponentsInChildren<NodeInfo>();
            foreach (NodeInfo nodeInfo in AINodes)
            {
                if (nodeInfo.ExitNode == null || !nodeInfo.ExitNode.Contains(CurrentNode))
                    continue;

                foreach (NodeInfo destNodeInfo in DestAINodes)
                {
                    if (destNodeInfo.ExitNode == null || !destNodeInfo.ExitNode.Contains(DestinationNode))
                        continue;

                    ConnectedNode CurrentConnection = new ConnectedNode
                    {
                        Node = destNodeInfo.gameObject,
                        Connection = CurrentNode.Connection
                    };

                    ConnectedNode DestConnection = new ConnectedNode
                    {
                        Node = nodeInfo.gameObject,
                        Connection = DestinationNode.Connection
                    };

                    nodeInfo.ConnectedNodes.Add(CurrentConnection);
                    destNodeInfo.ConnectedNodes.Add(DestConnection);
                }
            }
// Connect both directions
        }
    }
    
    void Awake()
    {
        LoadPizzeria();

        GetComponent<WallGapDetector>()?.SetRooms(SpawnedRooms.Values);

        SelectedNight = PlayerPrefs.GetInt("SelectedNight", 1);
        TimeRemaining = NightDuration;
        cameraSystem.InitializeCameras(SpawnedRooms.Values);
        CameraMapGenerator.GenerateMap(SpawnedRooms.Values);
    }

    void Update()
    {
        if (NightOver)
            return;

        TimeRemaining -= Time.deltaTime;
        float Progress = 1f - (TimeRemaining / NightDuration);
        int HoursPassed = Mathf.Min(6, Mathf.FloorToInt(Progress * 6));

        int Hour = (12 + HoursPassed) % 12;

        if (Hour == 0)
            Hour = 12;

        ClockText.text = Hour + " AM";

        if (TimeRemaining <= 0f)
        {
            TimeRemaining = 0f;
            NightOver = true;
            Debug.Log("6 AM! YOU SURVIVED!");
            ShowWinScreen();
            OnNightWon.Invoke();
        }
    }

    public float GetTimeRemaining()
    {
        return TimeRemaining;
    }

    public void EndNight()
    {
        NightOver = true;
    }

    public int GetAILevel()
    {
        if (SelectedNight == 0)
            return 0;

        if (SelectedNight == 1)
            return 1;

        if (SelectedNight == 2)
            return 2;

        if (SelectedNight >= 3 && SelectedNight <= 9)
            return (SelectedNight - 1) * 2;

        if (SelectedNight == 10)
            return 20;

        return 1;
    }
    public void ShowWinScreen()
    {
        NightOver = true;
        EndScreenPanel.SetActive(true);
        EndTitleText.text = "YOU SURVIVED";
        EndMessageText.text = "6 AM";
    }
    public void ShowDeathScreen()
    {
        NightOver = true;
        EndScreenPanel.SetActive(true);
        EndTitleText.text = "GAME OVER";
        EndMessageText.text = "YOU DIED";
        Player.canMove = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
    public void ReturnToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
