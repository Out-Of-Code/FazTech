using UnityEngine;
using UnityEngine.Events;
using UnityEngine.PlayerLoop;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using TMPro;

public class SecurityCameraInfo
{
    public Camera Camera;
    public Transform Room;

    public GameObject CameraObject => Camera.transform.parent.gameObject;
}
public class CameraSystem : MonoBehaviour
{
    [Header("Camera Setup")]
    private List<SecurityCameraInfo> SecurityCameras = new List<SecurityCameraInfo>();
    [SerializeField] private RenderTexture CameraFeedTexture;


    [Header("UI")]
    [SerializeField] private GameObject CameraFeed;
    [SerializeField] private RawImage CameraDisplay;

    public UnityEvent OnCameraOpen;
    public UnityEvent OnCameraClose;
    
    public SimpleFPSController Player;

    private int CurrentCameraIndex = 0;
    private bool CamerasOpen = false;
    private bool CanUse = true;
    private GameObject currentCameraButton;
    
    void Start()
    {
        CameraDisplay.texture = CameraFeedTexture;
        CameraFeed.SetActive(false);
    }
    public void InitializeCameras(IEnumerable<GameObject> spawnedRooms)
    {
        SecurityCameras.Clear();

        foreach (GameObject room in spawnedRooms)
        {
            if (room == null)
                continue;

            Camera[] cameras = room.GetComponentsInChildren<Camera>(true);

            foreach (Camera cam in cameras)
            {
                if (cam == null || cam == Camera.main)
                    continue;

                SecurityCameraInfo info = new SecurityCameraInfo
                {
                    Camera = cam,
                    Room = room.transform
                };

                SecurityCameras.Add(info);
                Debug.Log(
                    $"Registered {cam.transform.parent.name} | " +
                    $"Object Active: {cam.gameObject.activeInHierarchy} | " +
                    $"Camera Enabled: {cam.enabled}"
                );
                cam.targetTexture = CameraFeedTexture;
            }
        }

        CurrentCameraIndex = 0;
    }

    private void Update()
    {
        if (CamerasOpen)
        {
            Player.canMove = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
    public void ToggleCameras()
    {
        if (CamerasOpen)
            CloseCameras();
        else
            OpenCameras();
    }

    public void OpenCameras()
    {
        if (!CanUse)
            return;
        OnCameraOpen.Invoke();
        CamerasOpen = true;
        CameraFeed.SetActive(true);
        ShowCamera(CurrentCameraIndex);
    }

    public void CloseCameras()
    {
        OnCameraClose.Invoke();
        CamerasOpen = false;
        CameraFeed.SetActive(false);

        foreach (SecurityCameraInfo info in SecurityCameras)
        {
            if (info.Camera != null)
                info.CameraObject.SetActive(false);
        }

        Player.canMove = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
    public void NextCamera()
    {
        if (SecurityCameras.Count == 0)
            return;

        CurrentCameraIndex++;

        if (CurrentCameraIndex >= SecurityCameras.Count)
            CurrentCameraIndex = 0;

        if (CamerasOpen)
            ShowCamera(CurrentCameraIndex);
    }

    public void PreviousCamera()
    {
        if (SecurityCameras.Count == 0)
            return;

        CurrentCameraIndex--;

        if (CurrentCameraIndex < 0)
            CurrentCameraIndex = SecurityCameras.Count - 1;

        if (CamerasOpen)
            ShowCamera(CurrentCameraIndex);
    }

    private void ShowCamera(int Index)
    {
        if (Index < 0 || Index >= SecurityCameras.Count)
            return;

        foreach (SecurityCameraInfo info in SecurityCameras)
        {
            if (info.Camera == null)
                continue;

            info.CameraObject.SetActive(false);
        }

        SecurityCameraInfo selectedInfo = SecurityCameras[Index];

        selectedInfo.CameraObject.SetActive(true);
        selectedInfo.Camera.enabled = true;

        Debug.Log(
            $"Showing {selectedInfo.CameraObject.name} | " +
            $"Parent Active: {selectedInfo.CameraObject.activeInHierarchy} | " +
            $"Camera Enabled: {selectedInfo.Camera.enabled}"
        );
    }
    

    public void SelectCamera(Camera selectedCamera)
    {
        Debug.Log("Map button clicked: " + selectedCamera.name);
        Debug.Log("CamerasOpen: " + CamerasOpen);
        Debug.Log("Registered cameras: " + SecurityCameras.Count);

        if (!CamerasOpen || !CanUse || selectedCamera == null)
            return;

        for (int i = 0; i < SecurityCameras.Count; i++)
        {
            SecurityCameraInfo info = SecurityCameras[i];

            Debug.Log("Checking: " + info.Camera.name);

            if (info.Camera == selectedCamera)
            {
                Debug.Log("FOUND CAMERA AT INDEX: " + i);

                CurrentCameraIndex = i;
                ShowCamera(CurrentCameraIndex);
                return;
            }
        }

        Debug.LogWarning("SELECTED CAMERA WAS NOT FOUND!");
    }

}
