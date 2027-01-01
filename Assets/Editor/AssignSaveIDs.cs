using UnityEditor;
using UnityEngine;

public class AssignSaveIDs
{
    [MenuItem("Tools/Save System/Assign Asset IDs")]
    public static void AssignIDs()
    {
        AssignForType("CreatureData");
        AssignForType("MoveData");
        AssignForType("ItemData");

        AssetDatabase.SaveAssets();
        Debug.Log("Save IDs assigned successfully!");
    }

    private static void AssignForType(string typeName)
    {
        string[] assets = AssetDatabase.FindAssets("t:" + typeName);

        foreach (string guid in assets)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ScriptableObject asset =
                AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);

            SerializedObject serializedAsset = new SerializedObject(asset);
            SerializedProperty saveID =
                serializedAsset.FindProperty("saveID");

            if (saveID != null)
            {
                saveID.stringValue = guid;
                serializedAsset.ApplyModifiedProperties();
            }
        }
    }
}