using System.Collections.Generic;
using UnityEngine;

public class AnimatronicInventory : MonoBehaviour
{
    
    public List<OwnedAnimatronic> Animatronics = new();
    private bool Initialized;

    public void InitializeUI()
    {
        if (Initialized) return;
        Initialized = true;
    }

    public void AddAnimatronic(OwnedAnimatronic animatronic)
    {
        if (animatronic == null) return;

        Animatronics.Add(animatronic);
    }

    public bool RemoveAnimatronic(string id)
    {
        OwnedAnimatronic animatronic = GetAnimatronic(id);

        if (animatronic == null) return false;

        return Animatronics.Remove(animatronic);
    }

    public OwnedAnimatronic GetAnimatronic(string id)
    {
        return Animatronics.Find(a => a.ID == id);
    }

    public bool HasAnimatronic(string id)
    {
        return GetAnimatronic(id) != null;
    }
}