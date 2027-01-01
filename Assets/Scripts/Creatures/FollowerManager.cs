using UnityEngine;

public class FollowerManager : MonoBehaviour
{
    public static FollowerManager Instance;

    public Transform player;

    public GameObject currentFollower;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (SaveManager.Instance != null && SaveManager.Instance.IsLoading)
        {
            return;
        }

        SpawnFollower();
    }

    public void SpawnFollower()
    {
        if (PartyManager.Instance == null || player == null)
        {
            DespawnFollower();
            Debug.LogError("FollowerManager: Player or PartyManager is missing.");
            return;
        }

        CreatureInstance leader = PartyManager.Instance.GetActiveCreature();
        if (leader == null || leader.species == null)
        {
            DespawnFollower();
            return;
        }

        GameObject prefab = leader.species.creaturePrefab;
        if (prefab == null)
        {
            DespawnFollower();
            Debug.LogError("FollowerManager: Active creature has no follower prefab.");
            return;
        }

        Vector3 spawnOrigin = player.position + Vector3.right * 5f;
        if (currentFollower != null &&
            (SaveManager.Instance == null || !SaveManager.Instance.IsLoading))
        {
            spawnOrigin = currentFollower.transform.position;
        }

        Vector3 spawnPosition = spawnOrigin +
                                Vector3.up * leader.species.groundOffset;
        int groundMask = LayerMask.GetMask("Ground");
        if (Physics.Raycast(
                spawnOrigin + Vector3.up * 50f,
                Vector3.down,
                out RaycastHit hit,
                200f,
                groundMask))
        {
            spawnPosition = hit.point +
                            Vector3.up * leader.species.groundOffset;
        }

        DespawnFollower();
        currentFollower = Instantiate(
            prefab,
            spawnPosition,
            Quaternion.identity
        );

        FollowerCreature follower =
            currentFollower.GetComponent<FollowerCreature>();
        if (follower == null)
        {
            Debug.LogError("FollowerManager: Follower prefab has no FollowerCreature component.");
            DespawnFollower();
            return;
        }

        follower.player = player;
    }

    public void DespawnFollower()
    {
        if (currentFollower == null)
            return;

        currentFollower.SetActive(false);
        Destroy(currentFollower);
        currentFollower = null;
    }
}