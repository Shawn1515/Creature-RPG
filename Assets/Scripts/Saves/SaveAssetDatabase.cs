using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(
    fileName = "SaveAssetDatabase",
    menuName = "Game/Save Asset Database"
)]
public class SaveAssetDatabase : ScriptableObject
{
    public CreatureData[] creatures;
    public MoveData[] moves;
    public ItemData[] items;

    public CreatureData GetCreature(string id)
    {
        foreach (CreatureData asset in creatures)
        {
            if (asset != null && asset.saveID == id)
                return asset;
        }

        Debug.LogWarning("Could not find creature ID: " + id);
        return null;
    }

    public MoveData GetMove(string id)
    {
        foreach (MoveData asset in moves)
        {
            if (asset != null && asset.saveID == id)
                return asset;
        }

        Debug.LogWarning("Could not find move ID: " + id);
        return null;
    }

    public ItemData GetItem(string id)
    {
        foreach (ItemData asset in items)
        {
            if (asset != null && asset.saveID == id)
                return asset;
        }

        Debug.LogWarning("Could not find item ID: " + id);
        return null;
    }
}