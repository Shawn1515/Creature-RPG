
using UnityEngine;

public class BossProgressManager : MonoBehaviour
{
    public static BossProgressManager Instance { get; private set; }
    private bool[] defeatedBosses = new bool[4];
    public int DefeatedBossCount { get; private set; }
    public bool AllBossesDefeated => DefeatedBossCount >= 4;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void DefeatBoss(int bossID)
    {
        if (bossID < 0 || bossID >= defeatedBosses.Length)
        {
            Debug.LogWarning("Invalid boss ID: " + bossID);
            return;
        }
        if (defeatedBosses[bossID]) {
            return;
        }
        defeatedBosses[bossID] = true;
        DefeatedBossCount++;
        Debug.Log("Boss defeated! Total: " + DefeatedBossCount + "/4");
        if (AllBossesDefeated)
        {
            Debug.Log("All four bosses defeated! The final trainer is now challengeable.");
        }
    }

    public bool[] GetDefeatedBosses()
    {
        return (bool[])defeatedBosses.Clone();
    }

    public void LoadBossProgress(bool[] savedBosses)
    {
        if (savedBosses == null || savedBosses.Length != 4)
        {
            Debug.LogWarning("Invalid saved boss progress.");
            return;
        }

        defeatedBosses = (bool[])savedBosses.Clone();

        DefeatedBossCount = 0;

        foreach (bool defeated in defeatedBosses)
        {
            if (defeated)
                DefeatedBossCount++;
        }
    }
}