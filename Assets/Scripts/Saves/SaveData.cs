using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveData
{
    [Header("Player")]
    public Vector3 playerPosition;
    public Quaternion playerRotation;
    public Quaternion playerModelRotation;

    [Header("Party")]
    public List<CreatureSaveData> party =
        new List<CreatureSaveData>();

    [Header("Inventory")]
    public List<ItemStackSaveData> inventory =
        new List<ItemStackSaveData>();

    [Header("Progress")]
    public int money;
    public bool[] defeatedBosses = new bool[4];
    public List<string> completedNPCInteractionIds =
        new List<string>();
}

[Serializable]
public class ItemStackSaveData
{
    public string itemID;
    public int quantity;
}