using System.Collections.Generic;
using UnityEngine;

public class FreddyAI : AnimatronicAPI
{
    [Header("Office Doors")]
    [SerializeField] private DoorController[] Doors; // 0 == left, 1 == right, 2 == back, so on
    private NodeInfo StageNode;

    void Start()
    {
        CurrentNode = transform.parent.parent.GetComponent<NodeInfo>();
        StageNode = CurrentNode;

        DoInitializeAI();
    }

    private void Update()
    {
        if (!GetAutoMove())
            return;

        float timer = GetMoveTimer();

        if (timer > 0f)
        {
            SetMoveTimer(timer - Time.deltaTime);
            return;
        }

        // Reset the timer whether or not Freddy moves.
        DoResetMoveTimer();

        // Check whether Freddy successfully attempts to move.
        if (!DoAttemptMove())
            return;

        DoChooseMove();
    }

    private void DoChooseMove()
    {
        if (CurrentNode == null)
            return;

        List<GameObject> validNodes = GetValidNodes(false);

        // If no normal moves are available, allow backtracking.
        if (validNodes.Count == 0)
            validNodes = GetValidNodes(true);

        if (validNodes.Count == 0)
            return;

        GameObject chosenNode =
            validNodes[Random.Range(0, validNodes.Count)];
        if (IsOfficeAttackPoint(CurrentNode) &&
            IsOfficeEnterPoint(chosenNode.GetComponent<NodeInfo>()))
        {
            DoorController door = GetDoorForEnterPoint(chosenNode.GetComponent<NodeInfo>());
            if (door != null)
            {
                if (door.IsClosed == true)
                {
                    DoBonk();
                    //bonk
                }
                else
                {
                    DoMoveToNode(chosenNode, gameObject);
                    DoKill();
                }
            }
            return;
        }
        DoMoveToNode(chosenNode, gameObject);
    }
    private bool IsOfficeAttackPoint(NodeInfo node) => node.name.Contains("_Attack_Point");
    private bool IsOfficeEnterPoint(NodeInfo node) => node.name.Contains("_Enter_Point");
    private DoorController GetDoorForEnterPoint(NodeInfo node)
    {
        if (node.name.Contains("Left"))
            return Doors[0];

        if (node.name.Contains("Right"))
            return Doors[1];

        return null;
    }
    private void DoBonk()
    {
        GameObject MovingObject = transform.parent.gameObject;

        // Free the node Freddy currently occupies.
        CurrentNode.OccupyingAnimatronic = null;

        // Update node references and occupancy.
        PreviousNode = CurrentNode;
        CurrentNode = StageNode;
        StageNode.OccupyingAnimatronic = this;

        // Teleport Freddy back to Stage.
        DoChangeParent(StageNode.gameObject, MovingObject);
        DoMoveTowards(
            new Pose(StageNode.transform.position, StageNode.transform.rotation),
            MovingObject.transform
        );

        DoResetEvent();
    }
}