using UnityEngine;

public class MenuCreatureDisplay : MonoBehaviour
{
    [Header("Spawn Settings")]
    public Transform spawnPoint;
    public GameObject defaultCreaturePrefab;

    private GameObject currentCreature;

    private void Start()
    {
        SpawnMenuCreature();
    }

    private void SpawnMenuCreature()
    {
        GameObject prefab = defaultCreaturePrefab;

        if (SaveManager.Instance != null)
        {
            GameObject savedPrefab =
                SaveManager.Instance.GetSavedFollowerPrefab();

            if (savedPrefab != null)
                prefab = savedPrefab;
        }

        if (prefab == null || spawnPoint == null)
        {
            Debug.LogWarning("MenuCreatureDisplay: Missing creature prefab or spawn point.");
            return;
        }

        currentCreature = Instantiate(
            prefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        DisableGameplayComponents(currentCreature);
    }

    private void DisableGameplayComponents(GameObject creature)
    {
        // Disable NavMeshAgent so it doesn't complain about missing NavMesh.
        UnityEngine.AI.NavMeshAgent navAgent =
            creature.GetComponent<UnityEngine.AI.NavMeshAgent>();

        if (navAgent != null)
            navAgent.enabled = false;

        // Disable follower movement.
        FollowerCreature follower = creature.GetComponent<FollowerCreature>();

        if (follower != null)
            follower.enabled = false;

        // Disable other gameplay scripts while preserving visuals.
        MonoBehaviour[] scripts = creature.GetComponentsInChildren<MonoBehaviour>(true);

        foreach (MonoBehaviour script in scripts)
        {
            if (script == null)
                continue;

            if (script is Animator ||
                script is FloatingCreature)
                continue;

            script.enabled = false;
        }
    }
}