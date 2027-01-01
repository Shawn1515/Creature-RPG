using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance;

    [Header("Settings")]
    public string worldSceneName = "World";
    public SaveAssetDatabase assetDatabase;

    private string SavePath =>
        Path.Combine(Application.persistentDataPath, "save.json");

    private readonly HashSet<string> completedNPCInteractionIds =
        new HashSet<string>();

    public bool HasSaveFile => TryReadSaveData(out _);
    public bool HasValidSave => HasSaveFile;
    public bool IsLoading { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (SceneManager.GetActiveScene().name != worldSceneName)
            return;

        if (Input.GetKeyDown(KeyCode.F5))
            SaveGame();

        if (Input.GetKeyDown(KeyCode.F9))
            LoadGame();
    }

    public void SaveGame()
    {
        if (IsLoading)
        {
            Debug.LogWarning("SaveManager: Cannot save while a game is loading.");
            return;
        }

        if (assetDatabase == null)
        {
            Debug.LogError("SaveManager: Asset Database is not assigned.");
            return;
        }

        PlayerMovement player = FindAnyObjectByType<PlayerMovement>();

        if (player == null ||
            player.GetComponent<Inventory>() == null ||
            PartyManager.Instance == null ||
            MoneyManager.Instance == null ||
            BossProgressManager.Instance == null)
        {
            Debug.LogError("SaveManager: Required gameplay objects were not found.");
            return;
        }

        if (!ValidateNPCInteractionIDs())
            return;

        SaveData save = new SaveData();

        // Player
        save.playerPosition = player.transform.position;
        save.playerRotation = player.transform.rotation;

        if (player.playerModel != null)
            save.playerModelRotation = player.playerModel.rotation;

        // Party
        foreach (CreatureInstance creature in PartyManager.Instance.party)
        {
            if (creature == null || creature.species == null ||
                string.IsNullOrWhiteSpace(creature.species.saveID))
            {
                Debug.LogError("SaveManager: Party contains a creature without a valid species save ID.");
                return;
            }

            if ((creature.heldItem != null &&
                 string.IsNullOrWhiteSpace(creature.heldItem.saveID)) ||
                creature.Moves.Exists(move =>
                    move == null || string.IsNullOrWhiteSpace(move.saveID)) ||
                creature.UnlockedMoves.Exists(move =>
                    move == null || string.IsNullOrWhiteSpace(move.saveID)))
            {
                Debug.LogError("SaveManager: Party contains data without valid save IDs.");
                return;
            }

            CreatureSaveData data = new CreatureSaveData();

            data.speciesID = creature.species.saveID;
            data.level = creature.level;
            data.experience = creature.experience;
            data.currentHP = creature.currentHP;
            data.statMultiplier = creature.statMultiplier;

            if (creature.heldItem != null)
                data.heldItemID = creature.heldItem.saveID;

            foreach (MoveData move in creature.Moves)
            {
                if (move != null)
                    data.moves.Add(move.saveID);
            }

            foreach (MoveData move in creature.UnlockedMoves)
            {
                if (move != null)
                    data.unlockedMoves.Add(move.saveID);
            }

            save.party.Add(data);
        }

        // Inventory
        Inventory inventory = player.GetComponent<Inventory>();

        if (inventory != null)
        {
            foreach (ItemStack stack in inventory.items)
            {
                if (stack == null || stack.item == null ||
                    string.IsNullOrWhiteSpace(stack.item.saveID) ||
                    stack.quantity <= 0)
                {
                    Debug.LogError("SaveManager: Inventory contains an invalid item stack.");
                    return;
                }

                save.inventory.Add(new ItemStackSaveData
                {
                    itemID = stack.item.saveID,
                    quantity = stack.quantity
                });
            }
        }

        // Money and bosses
        save.money = MoneyManager.Instance.money;
        save.defeatedBosses = BossProgressManager.Instance.GetDefeatedBosses();
        save.completedNPCInteractionIds =
            new List<string>(completedNPCInteractionIds);

        string json = JsonUtility.ToJson(save, true);

        try
        {
            File.WriteAllText(SavePath, json);
        }
        catch (IOException exception)
        {
            Debug.LogError("SaveManager: Could not write save file. " + exception.Message);
            return;
        }
        catch (System.UnauthorizedAccessException exception)
        {
            Debug.LogError("SaveManager: Could not write save file. " + exception.Message);
            return;
        }

        Debug.Log("Game saved to: " + SavePath);
    }

    public void LoadGame()
    {
        if (IsLoading)
            return;

        if (assetDatabase == null)
        {
            Debug.LogError("SaveManager: Asset Database is not assigned.");
            return;
        }

        if (!TryReadSaveData(out SaveData save))
        {
            Debug.LogWarning("SaveManager: No valid save file was found.");
            return;
        }

        IsLoading = true;
        StartCoroutine(LoadGameRoutine(save));
    }

    private bool TryReadSaveData(out SaveData save)
    {
        save = null;
        if (!File.Exists(SavePath) || assetDatabase == null)
            return false;

        try
        {
            string json = File.ReadAllText(SavePath);
            if (string.IsNullOrWhiteSpace(json))
                return false;

            save = JsonUtility.FromJson<SaveData>(json);
        }
        catch (IOException exception)
        {
            Debug.LogError("SaveManager: Could not read save file. " + exception.Message);
            return false;
        }
        catch (System.UnauthorizedAccessException exception)
        {
            Debug.LogError("SaveManager: Could not read save file. " + exception.Message);
            return false;
        }
        catch (System.ArgumentException exception)
        {
            Debug.LogError("SaveManager: Save file contains invalid JSON. " + exception.Message);
            return false;
        }

        if (save == null || save.party == null || save.party.Count > 6)
            return false;

        foreach (CreatureSaveData creature in save.party)
        {
            if (creature == null ||
                string.IsNullOrWhiteSpace(creature.speciesID) ||
                assetDatabase.GetCreature(creature.speciesID) == null)
            {
                return false;
            }

            if ((!string.IsNullOrWhiteSpace(creature.heldItemID) &&
                 assetDatabase.GetItem(creature.heldItemID) == null) ||
                !AreMoveIDsValid(creature.moves) ||
                !AreMoveIDsValid(creature.unlockedMoves))
            {
                return false;
            }
        }

        if (save.inventory == null)
            save.inventory = new List<ItemStackSaveData>();
        foreach (ItemStackSaveData stack in save.inventory)
        {
            if (stack == null || string.IsNullOrWhiteSpace(stack.itemID) ||
                stack.quantity <= 0 || assetDatabase.GetItem(stack.itemID) == null)
            {
                return false;
            }
        }
        if (save.completedNPCInteractionIds == null)
            save.completedNPCInteractionIds = new List<string>();
        if (save.defeatedBosses == null)
            save.defeatedBosses = new bool[4];
        if (save.defeatedBosses.Length != 4)
            return false;

        return true;
    }

    public GameObject GetSavedFollowerPrefab()
    {
        if (!TryReadSaveData(out SaveData save))
            return null;

        foreach (CreatureSaveData creature in save.party)
        {
            if (creature.currentHP <= 0)
                continue;

            CreatureData species = assetDatabase.GetCreature(creature.speciesID);

            if (species != null && species.creaturePrefab != null)
                return species.creaturePrefab;
        }

        return null;
    }

    private bool AreMoveIDsValid(List<string> moveIDs)
    {
        if (moveIDs == null)
            return true;

        foreach (string moveID in moveIDs)
        {
            if (string.IsNullOrWhiteSpace(moveID) ||
                assetDatabase.GetMove(moveID) == null)
            {
                return false;
            }
        }

        return true;
    }

    private IEnumerator LoadGameRoutine(SaveData save)
    {
        if (SceneManager.GetActiveScene().name != worldSceneName)
        {
            AsyncOperation loadOperation =
                SceneManager.LoadSceneAsync(worldSceneName);

            if (loadOperation == null)
            {
                Debug.LogError("SaveManager: Could not load scene: " + worldSceneName);
                IsLoading = false;
                yield break;
            }

            yield return loadOperation;
        }

        float remainingWaitTime = 15f;
        while (!AreWorldManagersReady() && remainingWaitTime > 0f)
        {
            remainingWaitTime -= Time.unscaledDeltaTime;
            yield return null;
        }

        if (!AreWorldManagersReady())
        {
            Debug.LogError(
                "SaveManager: World did not initialize all required gameplay managers."
            );
            IsLoading = false;
            yield break;
        }

        try
        {
            if (ValidateNPCInteractionIDs())
                ApplySaveData(save);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ApplySaveData(SaveData save)
    {
        PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
        Inventory inventory = player.GetComponent<Inventory>();

        List<CreatureInstance> restoredParty =
            new List<CreatureInstance>(save.party.Count);

        foreach (CreatureSaveData data in save.party)
        {
            CreatureData species = assetDatabase.GetCreature(data.speciesID);

            CreatureInstance creature =
                new CreatureInstance(species, data.level);

            creature.statMultiplier = data.statMultiplier;

            if (!string.IsNullOrEmpty(data.heldItemID))
                creature.heldItem = assetDatabase.GetItem(data.heldItemID);

            creature.experience = data.experience;

            creature.Moves.Clear();

            if (data.moves != null)
            {
                foreach (string moveID in data.moves)
                {
                    MoveData move = assetDatabase.GetMove(moveID);

                    if (move != null)
                        creature.Moves.Add(move);
                }
            }

            creature.UnlockedMoves.Clear();

            if (data.unlockedMoves != null)
            {
                foreach (string moveID in data.unlockedMoves)
                {
                    MoveData move = assetDatabase.GetMove(moveID);

                    if (move != null)
                        creature.UnlockedMoves.Add(move);
                }
            }

            creature.currentHP = data.currentHP;
            restoredParty.Add(creature);
        }

        PartyManager.Instance.ReplaceParty(restoredParty);
        completedNPCInteractionIds.Clear();
        foreach (string interactionId in save.completedNPCInteractionIds)
        {
            if (!string.IsNullOrWhiteSpace(interactionId))
                completedNPCInteractionIds.Add(interactionId);
        }

        inventory.items.Clear();
        foreach (ItemStackSaveData stack in save.inventory)
        {
            if (stack == null || string.IsNullOrWhiteSpace(stack.itemID))
                continue;

            ItemData item = assetDatabase.GetItem(stack.itemID);

            if (item != null && stack.quantity > 0)
            {
                inventory.AddItem(item, stack.quantity);
            }
        }

        // Restore money and boss progress
        MoneyManager.Instance.money = save.money;
        MoneyManager.Instance.RefreshMoneyText();

        BossProgressManager.Instance.LoadBossProgress(save.defeatedBosses);

        // Restore player position and rotation
        CharacterController controller =
            player.GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = false;

        player.transform.SetPositionAndRotation(
            save.playerPosition,
            save.playerRotation
        );

        if (player.playerModel != null)
            player.playerModel.rotation = save.playerModelRotation;

        if (controller != null)
            controller.enabled = true;

        player.SnapToGround();

        FollowerManager.Instance.DespawnFollower();
        FollowerManager.Instance.SpawnFollower();

        GameManager.Instance.SetState(GameState.Exploration);
        Debug.Log("Game loaded successfully!");
    }

    private bool AreWorldManagersReady()
    {
        return FindAnyObjectByType<PlayerMovement>() != null &&
               FindAnyObjectByType<Inventory>() != null &&
               PartyManager.Instance != null &&
               PlayerCreatureManager.Instance != null &&
               FollowerManager.Instance != null &&
               PartyUI.Instance != null &&
               GameManager.Instance != null &&
               BossProgressManager.Instance != null &&
               MoneyManager.Instance != null;
    }

    public bool HasCompletedNPCInteraction(string interactionId)
    {
        return !string.IsNullOrWhiteSpace(interactionId) &&
               completedNPCInteractionIds.Contains(interactionId);
    }

    public void MarkNPCInteractionCompleted(string interactionId)
    {
        if (string.IsNullOrWhiteSpace(interactionId))
        {
            Debug.LogError("SaveManager: NPC interaction has no stable identifier.");
            return;
        }

        completedNPCInteractionIds.Add(interactionId);
    }

    public void ClearNPCInteractionProgress()
    {
        completedNPCInteractionIds.Clear();
    }

    private bool ValidateNPCInteractionIDs()
    {
        HashSet<string> interactionIds = new HashSet<string>();

        foreach (NPCInteractable npc in
                 FindObjectsByType<NPCInteractable>(
                     FindObjectsInactive.Include
                 ))
        {
            if (!npc.HasOneTimeAction)
                continue;

            if (string.IsNullOrWhiteSpace(npc.interactionId))
            {
                Debug.LogError(
                    "SaveManager: One-time NPC interaction on " + npc.name +
                    " is missing its stable interaction ID."
                );
                return false;
            }

            if (!interactionIds.Add(npc.interactionId))
            {
                Debug.LogError(
                    "SaveManager: Duplicate NPC interaction ID: " +
                    npc.interactionId
                );
                return false;
            }
        }

        return true;
    }

    public void StartNewGame()
    {
        // Remove the previous save file.
        if (File.Exists(SavePath))
        {
            File.Delete(SavePath);
        }

        // Reset NPC progress.
        completedNPCInteractionIds.Clear();

        // Reset persistent money.
        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.money = 0;
            MoneyManager.Instance.RefreshMoneyText();
        }

        Debug.Log("SaveManager: Started a new game.");
    }
}