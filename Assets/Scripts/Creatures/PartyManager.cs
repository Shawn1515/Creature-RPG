using System.Collections.Generic;
using UnityEngine;

public class PartyManager : MonoBehaviour
{
    public static PartyManager Instance;
    public List<CreatureInstance> party = new List<CreatureInstance>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public CreatureInstance GetActiveCreature()
    {
        foreach(CreatureInstance creature in party)
        {
            if(creature.currentHP > 0)
            {
                return creature;
            }
        }
        return null;
    }

    public int ActiveCreatureIndex()
    {
        for(int i = 0; i < party.Count; i++)
        {
            if(party[i].currentHP > 0)
            {
                return i;
            }
        }
        return -1;
    }

    public bool AddCreature(CreatureInstance creature)
    {
        if (creature == null || party.Count >= 6)
        {
            return false;
        }
        party.Add(creature);
        return true;
    }

    public bool ReplaceParty(List<CreatureInstance> creatures)
    {
        if (creatures == null || creatures.Count > 6)
        {
            Debug.LogError("PartyManager: Cannot replace party with invalid data.");
            return false;
        }

        foreach (CreatureInstance creature in creatures)
        {
            if (creature == null || creature.species == null)
            {
                Debug.LogError("PartyManager: Restored party contains an invalid creature.");
                return false;
            }
        }

        party.Clear();
        party.AddRange(creatures);
        PartyUI.Instance?.RefreshPartySlots();
        return true;
    }

    public void SetCreature(CreatureInstance creature, int index)
    {
        if(index < 0 || index >= party.Count)
        {
            return;
        }
        party[index] = creature;
    }

    public void SwapCreatures(int firstIndex, int secondIndex)
    {
        if (firstIndex < 0 || firstIndex >= party.Count ||
            secondIndex < 0 || secondIndex >= party.Count ||
            firstIndex == secondIndex)
        {
            return;
        }

        CreatureInstance oldFollower = null;

        foreach (CreatureInstance creature in party)
        {
            if (creature.currentHP > 0)
            {
                oldFollower = creature;
                break;
            }
        }

        (party[firstIndex], party[secondIndex]) = (party[secondIndex], party[firstIndex]);

        CreatureInstance newFollower = null;

        foreach (CreatureInstance creature in party)
        {
            if (creature.currentHP > 0)
            {
                newFollower = creature;
                break;
            }
        }

        if (oldFollower != newFollower)
        {
            if (GameManager.Instance.GetState() == GameState.Party)
            {
                ScreenFade.Instance.BattleTransition(
                    FollowerManager.Instance.SpawnFollower
                );
            }
            else
            {
                FollowerManager.Instance.SpawnFollower();
            }
        }
    }

    public void SetLeader(int index)
    {
        if(index <= 0 || index >= party.Count)
        {
            return;
        }
        SwapCreatures(0, index);
    }

    public bool HasUsableCreature()
    {
        foreach(CreatureInstance creature in party)
        {
            if(creature.currentHP > 0)
            {
                return true;
            }
        }
        return false;
    }

    public void HealParty()
    {
        foreach(CreatureInstance creature in party)
        {
            creature.HealFull();
        }
        if (FollowerManager.Instance != null)
            FollowerManager.Instance.SpawnFollower();
    }
}