using UnityEngine;
using UnityEngine.UI;

public class SpawnPointButton : MonoBehaviour
{
    [Header("Spawn Point")]
    public string NodeID;

    [Header("Visuals")]
    public Image Icon;
    public Color EmptyColor = Color.green;
    public Color OccupiedColor = Color.red;

    public void SetOccupied(bool occupied)
    {
        Icon.color = occupied ? OccupiedColor : EmptyColor;
    }
}