using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class DoorController : MonoBehaviour
{
    public bool IsClosed;

    [Header("Door Positions")] [SerializeField]
    private Transform Door;

    [SerializeField] private Transform OpenPosition;
    [SerializeField] private Transform ClosedPosition;

    [Header("Animation")] [SerializeField] private float MoveDuration = 0.5f;

    public UnityEvent OnOpen;
    public UnityEvent OnClose;
    public bool CanUse = true;
    private bool IsMoving;
    private Coroutine MoveCoroutine;

    public void ToggleDoor()
    {
        if (!CanUse || IsMoving)
            return;
        Debug.Log(gameObject.name + " is " +
                  (!IsClosed ? "CLOSED" : "OPEN"));
        IsMoving = true;
        IsClosed = !IsClosed;
        var TargetPosition = !IsClosed
            ? OpenPosition.position
            : ClosedPosition.position;

        MoveCoroutine = StartCoroutine(
            MoveDoor(TargetPosition));


        if (!IsClosed)
            OnOpen?.Invoke();
        else
            OnClose?.Invoke();
    }

    private IEnumerator MoveDoor(Vector3 TargetPosition)
    {
        var StartPosition = Door.position;
        var Elapsed = 0f;

        while (Elapsed < MoveDuration)
        {
            Elapsed += Time.deltaTime;
            var Progress = Mathf.Clamp01(Elapsed / MoveDuration);

            Door.position = Vector3.Lerp(
                StartPosition, TargetPosition, Progress);

            yield return null;
        }

        Door.position = TargetPosition;
        MoveCoroutine = null;
        IsMoving = false;
    }

    public void OpenDoor()
    {
        IsClosed = false;
        var TargetPosition = OpenPosition.position;
        MoveCoroutine = StartCoroutine(MoveDoor(TargetPosition));
        OnOpen?.Invoke();
        IsClosed = false;
    }

    public void DisableDoor()
    {
        CanUse = false;
    }
}