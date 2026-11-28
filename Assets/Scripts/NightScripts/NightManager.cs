using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class NightManager : MonoBehaviour
{
    [Header("Room Generation")] [SerializeField]
    private RoomDatabase RoomDatabase;


    [Header("Night Settings")] [SerializeField]
    private float NightDuration = 360f;

    public int SelectedNight = 1;

    [Header("Events")] public UnityEvent OnNightWon;

    [Header("Office Clock")] [SerializeField]
    private TMP_Text ClockText;

    [Header("End Screen")] [SerializeField]
    private GameObject EndScreenPanel;

    [SerializeField] private TMP_Text EndTitleText;
    [SerializeField] private TMP_Text EndMessageText;

    [Header("Misc.")] public SimpleFPSController Player;

    public CameraSystem cameraSystem;
    [SerializeField] private CameraMapGenerator CameraMapGenerator;

    private GameSave LoadedSave;
    private bool NightOver;
    private readonly Dictionary<string, GameObject> SpawnedRooms = new();

    private float TimeRemaining;

    private void Awake()
    {
        LoadPizzeria();

        SelectedNight = PlayerPrefs.GetInt("SelectedNight", 1);
        TimeRemaining = NightDuration;
        cameraSystem.InitializeCameras(SpawnedRooms.Values);
        CameraMapGenerator.GenerateMap(SpawnedRooms.Values);
    }

    private void Update()
    {
        if (NightOver)
            return;

        TimeRemaining -= Time.deltaTime;
        var Progress = 1f - TimeRemaining / NightDuration;
        var HoursPassed = Mathf.Min(6, Mathf.FloorToInt(Progress * 6));

        var Hour = (12 + HoursPassed) % 12;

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

    public void LoadPizzeria()
    {
        var PathName = Path.Combine(Application.persistentDataPath, "playerSave.json");
        if (File.Exists(PathName))
        {
            var fileraw = File.ReadAllText(PathName);
            LoadedSave = JsonUtility.FromJson<GameSave>(fileraw);
            if (LoadedSave == null || LoadedSave.Pizzeria == null)
            {
                Debug.LogError("Save data is invalid!");
                return;
            }

            foreach (var room in LoadedSave.Pizzeria.Rooms)
            {
                var NightRotation = Quaternion.Euler(
                    0f,
                    room.Rotation.eulerAngles.y,
                    room.Rotation.eulerAngles.z
                );

                var RoomSpawn = Instantiate(
                    RoomDatabase.GetNightPrefab(room.RoomID),
                    room.Position,
                    NightRotation
                );
                SpawnedRooms.Add(room.InstanceID, RoomSpawn);
            }

            foreach (var room in LoadedSave.Pizzeria.Rooms)
            {
                var RoomSpawn = SpawnedRooms[room.InstanceID];
                ConnectRooms(room, RoomSpawn);
            }

            return;
        }

        Debug.LogError("Path does not exist at " + PathName + "!");
    }

    public void ConnectRooms(SavedRoom room, GameObject RoomSpawn)
    {
        var nodes = RoomSpawn.GetComponentsInChildren<RoomNode>();
        foreach (var connection in room.Connections)
        {
            GameObject destRoom;
            SpawnedRooms.TryGetValue(connection.ConnectedRoomInstanceID, out destRoom);
            if (destRoom == null)
                continue;
            var connectedNodes = destRoom.GetComponentsInChildren<RoomNode>();
            var CurrentNode = nodes[connection.NodeIndex]; /* retrieve using NodeIndex */
            ;
            var DestinationNode = connectedNodes[connection.ConnectedNodeIndex]; /* retrieve using ConnectedNodeIndex */
            ;

            CurrentNode.ConnectedNode = DestinationNode;
            DestinationNode.ConnectedNode = CurrentNode;
            var AINodes = RoomSpawn.GetComponentsInChildren<NodeInfo>();
            var DestAINodes = destRoom.GetComponentsInChildren<NodeInfo>();
            foreach (var nodeInfo in AINodes)
            {
                if (nodeInfo.ExitNode == null || !nodeInfo.ExitNode.Contains(CurrentNode))
                    continue;

                foreach (var destNodeInfo in DestAINodes)
                {
                    if (destNodeInfo.ExitNode == null || !destNodeInfo.ExitNode.Contains(DestinationNode))
                        continue;

                    var CurrentConnection = new ConnectedNode
                    {
                        Node = destNodeInfo.gameObject,
                        Connection = CurrentNode.Connection
                    };

                    var DestConnection = new ConnectedNode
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