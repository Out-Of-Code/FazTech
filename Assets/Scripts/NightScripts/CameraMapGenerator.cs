using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CameraMapGenerator : MonoBehaviour
{
    [Header("UI References")] [SerializeField]
    private RectTransform MapContent;

    [SerializeField] private Button CameraButtonPrefab;
    [SerializeField] private CameraSystem CameraSystem;

    [Header("Map Settings")] [SerializeField]
    private float PixelsPerWorldUnit = 100f;

    [SerializeField] private float Padding = 1f;
    [SerializeField] private Vector2 CameraButtonSize = new(100, 60);

    public void GenerateMap(IEnumerable<GameObject> spawnedRooms)
    {
        var Rooms = new List<GameObject>(spawnedRooms);
        // Clear any previously generated map objects.
        for (var i = MapContent.childCount - 1; i >= 0; i--)
            Destroy(MapContent.GetChild(i).gameObject);

        var RoomMaps = new List<RoomMapData>();
        var AllCameras = new List<Camera>();

        var MinX = float.PositiveInfinity;
        var MaxX = float.NegativeInfinity;
        var MinZ = float.PositiveInfinity;
        var MaxZ = float.NegativeInfinity;

        foreach (var room in spawnedRooms)
        {
            if (room == null)
                continue;

            var data = new RoomMapData();

            // Collect cameras belonging to this room.
            var cameras = room.GetComponentsInChildren<Camera>(true);

            foreach (var cam in cameras)
            {
                if (cam == null)
                    continue;

                data.Cameras.Add(cam);

                if (!AllCameras.Contains(cam))
                    AllCameras.Add(cam);

                var cameraPosition = cam.transform.position;

                MinX = Mathf.Min(MinX, cameraPosition.x);
                MaxX = Mathf.Max(MaxX, cameraPosition.x);
                MinZ = Mathf.Min(MinZ, cameraPosition.z);
                MaxZ = Mathf.Max(MaxZ, cameraPosition.z);
            }

            // Map is a direct child of the Night room prefab.
            var mapTransform = room.transform.Find(room.name.Replace("_Night(Clone)", "")).Find("Map");

            if (mapTransform == null)
            {
                Debug.LogWarning("No Map object found in " + room.name);
                continue;
            }

            var mapRenderer =
                mapTransform.GetComponent<SpriteRenderer>();

            if (mapRenderer == null || mapRenderer.sprite == null)
            {
                Debug.LogWarning("Map has no SpriteRenderer or Sprite: " + room.name);
                continue;
            }

            data.MapRenderer = mapRenderer;
            RoomMaps.Add(data);

            // Calculate the actual world-space corners of the sprite.
            var spriteBounds = mapRenderer.sprite.bounds;

            Vector3[] corners =
            {
                new(spriteBounds.min.x, spriteBounds.min.y, spriteBounds.center.z),
                new(spriteBounds.min.x, spriteBounds.max.y, spriteBounds.center.z),
                new(spriteBounds.max.x, spriteBounds.min.y, spriteBounds.center.z),
                new(spriteBounds.max.x, spriteBounds.max.y, spriteBounds.center.z)
            };

            foreach (var corner in corners)
            {
                var worldPosition = mapTransform.TransformPoint(corner);

                MinX = Mathf.Min(MinX, worldPosition.x);
                MaxX = Mathf.Max(MaxX, worldPosition.x);
                MinZ = Mathf.Min(MinZ, worldPosition.z);
                MaxZ = Mathf.Max(MaxZ, worldPosition.z);
            }
        }

        // Give the CameraSystem the cameras discovered in all rooms.
        CameraSystem.InitializeCameras(Rooms);

        if (RoomMaps.Count == 0)
        {
            Debug.LogWarning("Camera map generation failed: no room sprites found.");
            return;
        }

        // Configure the Scroll View content.
        MapContent.anchorMin = Vector2.zero;
        MapContent.anchorMax = Vector2.zero;
        MapContent.pivot = Vector2.zero;
        MapContent.anchoredPosition = Vector2.zero;
        MapContent.localScale = Vector3.one;

        var MapWidth = (MaxX - MinX + Padding * 2) * PixelsPerWorldUnit;
        var MapHeight = (MaxZ - MinZ + Padding * 2) * PixelsPerWorldUnit;

        MapContent.sizeDelta = new Vector2(MapWidth, MapHeight);

        // Generate room sprites.
        foreach (var data in RoomMaps)
        {
            var map = data.MapRenderer;
            var mapTransform = map.transform;

            var spriteBounds = map.sprite.bounds;

            var worldCenter =
                mapTransform.TransformPoint(spriteBounds.center);

            var worldRight =
                mapTransform.TransformVector(Vector3.right);

            var rotation = Mathf.Atan2(
                worldRight.z,
                worldRight.x
            ) * Mathf.Rad2Deg;

            var width =
                mapTransform.TransformVector(
                    Vector3.right * spriteBounds.size.x
                ).magnitude;

            var height =
                mapTransform.TransformVector(
                    Vector3.up * spriteBounds.size.y
                ).magnitude;

            var imageObject = new GameObject(
                "RoomMap_" + map.transform.parent.name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );

            imageObject.transform.SetParent(MapContent, false);

            var image = imageObject.GetComponent<Image>();
            image.sprite = map.sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            var imageRect =
                imageObject.GetComponent<RectTransform>();

            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.zero;
            imageRect.pivot = new Vector2(0.5f, 0.5f);

            imageRect.sizeDelta = new Vector2(
                width * PixelsPerWorldUnit,
                height * PixelsPerWorldUnit
            );

            imageRect.anchoredPosition = WorldToMapPosition(
                worldCenter, MinX, MinZ
            );

            imageRect.localRotation =
                Quaternion.Euler(0, 0, rotation);
        }

        // Generate camera buttons on top of the room sprites.
        foreach (var data in RoomMaps)
        foreach (var cam in data.Cameras)
        {
            var button = Instantiate(
                CameraButtonPrefab,
                MapContent,
                false
            );

            var cameraName = cam.transform.parent != null
                ? cam.transform.parent.name
                : cam.name;

            button.name = "CameraButton_" + cameraName;

            var buttonText = button.GetComponentInChildren<TMP_Text>();

            if (buttonText != null)
                buttonText.text = cameraName.Replace("_", " ");
            Debug.Log("Button text found: " + buttonText.text);
            Debug.Log("Camera name: " + cameraName);

            var buttonRect =
                button.GetComponent<RectTransform>();

            buttonRect.anchorMin = Vector2.zero;
            buttonRect.anchorMax = Vector2.zero;
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            buttonRect.sizeDelta = CameraButtonSize;

            buttonRect.anchoredPosition = WorldToMapPosition(
                cam.transform.position, MinX, MinZ
            );

            // Capture this camera for its button.
            var selectedCamera = cam;

            button.onClick.AddListener(() => CameraSystem.SelectCamera(selectedCamera)
            );
        }

        Debug.Log("Generated camera map with " +
                  RoomMaps.Count + " rooms and " +
                  AllCameras.Count + " cameras.");
    }

    private Vector2 WorldToMapPosition(
        Vector3 worldPosition,
        float minX,
        float minZ)
    {
        return new Vector2(
            (worldPosition.x - minX + Padding) * PixelsPerWorldUnit,
            (worldPosition.z - minZ + Padding) * PixelsPerWorldUnit
        );
    }

    private class RoomMapData
    {
        public readonly List<Camera> Cameras = new();
        public SpriteRenderer MapRenderer;
    }
}