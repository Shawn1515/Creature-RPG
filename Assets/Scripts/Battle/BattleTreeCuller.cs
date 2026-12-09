
using System.Collections.Generic;
using UnityEngine;

public class BattleTreeCuller : MonoBehaviour
{
    [Header("Tree Clearing")]
    public float clearRadius = 7f;

    private Dictionary<Terrain, TreeInstance[]> originalTrees =
        new Dictionary<Terrain, TreeInstance[]>();

    private bool treesHidden;

    public void HideTrees(params Vector3[] centers)
    {
        RestoreTrees();

        foreach (Terrain terrain in Terrain.activeTerrains)
        {
            if (terrain == null || terrain.terrainData == null)
                continue;

            TreeInstance[] original =
                terrain.terrainData.treeInstances;

            List<TreeInstance> remaining =
                new List<TreeInstance>();

            bool removedAny = false;

            foreach (TreeInstance tree in original)
            {
                Vector3 localPosition = Vector3.Scale(
                    tree.position,
                    terrain.terrainData.size
                );

                Vector3 worldPosition =
                    terrain.transform.TransformPoint(localPosition);

                bool shouldHide = false;

                foreach (Vector3 center in centers)
                {
                    Vector3 a = worldPosition;
                    Vector3 b = center;

                    a.y = 0f;
                    b.y = 0f;

                    if ((a - b).sqrMagnitude <=
                        clearRadius * clearRadius)
                    {
                        shouldHide = true;
                        break;
                    }
                }

                if (shouldHide)
                {
                    removedAny = true;
                }
                else
                {
                    remaining.Add(tree);
                }
            }

            if (removedAny)
            {
                originalTrees.Add(terrain, original);

                terrain.terrainData.SetTreeInstances(
                    remaining.ToArray(),
                    true
                );
            }
        }

        treesHidden = true;
    }

    public void RestoreTrees()
    {
        if (!treesHidden)
            return;

        foreach (var entry in originalTrees)
        {
            if (entry.Key != null && entry.Key.terrainData != null)
            {
                entry.Key.terrainData.SetTreeInstances(
                    entry.Value,
                    true
                );
            }
        }

        originalTrees.Clear();
        treesHidden = false;
    }
}