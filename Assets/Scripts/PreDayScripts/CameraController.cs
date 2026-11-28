using UnityEngine;

public class CameraController : MonoBehaviour
{
    public float MouseScrollSensitivity = 10;
    public float MinZoom = 0.1f;
    public float MaxZoom = 15f;

    private Camera Cam;
    private Vector3 PreviousMouseWorldPos;

    private void Awake()
    {
        Cam = Camera.main;
    }

    private void Update()
    {
        HandleZoom();
        HandlePanning();
    }

    private Vector3 GetMouseWorldPosition()
    {
        var ray = Cam.ScreenPointToRay(Input.mousePosition);
        var plane = new Plane(Vector3.up, Vector3.zero);

        if (plane.Raycast(ray, out var distance))
            return ray.GetPoint(distance);

        return Cam.transform.position;
    }

    private void HandleZoom()
    {
        var BeforeZoom = GetMouseWorldPosition();

        var ScrollAmount = Input.GetAxis("Mouse ScrollWheel") * MouseScrollSensitivity;

        Cam.orthographicSize = Mathf.Clamp(
            Cam.orthographicSize - ScrollAmount,
            MinZoom,
            MaxZoom
        );

        var AfterZoom = GetMouseWorldPosition();

        Cam.transform.position += BeforeZoom - AfterZoom;
    }

    private void HandlePanning()
    {
        if (Input.GetMouseButtonDown(2)) PreviousMouseWorldPos = GetMouseWorldPosition();

        if (Input.GetMouseButton(2))
        {
            var CurrentMouseWorldPos = GetMouseWorldPosition();

            Cam.transform.position += PreviousMouseWorldPos - CurrentMouseWorldPos;

            PreviousMouseWorldPos = GetMouseWorldPosition();
        }
    }
}