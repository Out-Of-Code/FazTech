using UnityEngine;

public class CameraController : MonoBehaviour
{
    public float MouseScrollSensitivity = 10;
    public float MinZoom = 0.1f;
    public float MaxZoom = 15f;

    private Camera Cam;
    private Vector3 PreviousMouseWorldPos;

    void Awake()
    {
        Cam = Camera.main;
    }

    void Update()
    {
        HandleZoom();
        HandlePanning();
    }

    Vector3 GetMouseWorldPosition()
    {
        Ray ray = Cam.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, Vector3.zero);

        if (plane.Raycast(ray, out float distance))
            return ray.GetPoint(distance);

        return Cam.transform.position;
    }

    void HandleZoom()
    {
        Vector3 BeforeZoom = GetMouseWorldPosition();

        float ScrollAmount = Input.GetAxis("Mouse ScrollWheel") * MouseScrollSensitivity;

        Cam.orthographicSize = Mathf.Clamp(
            Cam.orthographicSize - ScrollAmount,
            MinZoom,
            MaxZoom
        );

        Vector3 AfterZoom = GetMouseWorldPosition();

        Cam.transform.position += BeforeZoom - AfterZoom;
    }

    void HandlePanning()
    {
        if (Input.GetMouseButtonDown(2))
        {
            PreviousMouseWorldPos = GetMouseWorldPosition();
        }

        if (Input.GetMouseButton(2))
        {
            Vector3 CurrentMouseWorldPos = GetMouseWorldPosition();

            Cam.transform.position += PreviousMouseWorldPos - CurrentMouseWorldPos;

            PreviousMouseWorldPos = GetMouseWorldPosition();
        }
    }
}