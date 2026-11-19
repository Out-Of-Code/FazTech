using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(
    fileName = "Animatronic Database",
    menuName = "FazTech/Animatronic Database"
)]
public class AnimatronicDatabase : ScriptableObject
{
    public List<AnimatronicPersonality> Animatronics = new();

    public AnimatronicPersonality GetPersonality(string animatronicID)
    {
        return Animatronics.FirstOrDefault(
            a => a.name == animatronicID
        );
    }
}