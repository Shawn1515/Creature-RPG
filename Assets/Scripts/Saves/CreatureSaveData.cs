using System;
using System.Collections.Generic;

[Serializable]
public class CreatureSaveData
{
    public string speciesID;

    public int level;
    public int experience;
    public int currentHP;

    public float statMultiplier;

    public string heldItemID;

    public List<string> moves = new List<string>();
    public List<string> unlockedMoves = new List<string>();
}