#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// 將 Assets 資料夾內所有模型的 Model Importer Read/Write 設為 Enabled。
/// 執行位置：Tools > Finding Memories > Enable Read/Write For All Models
/// </summary>
public static class EnableReadWriteForAllModels
{
    [MenuItem("Tools/Finding Memories/Enable Read-Write For All Models")]
    private static void EnableAllModels()
    {
        string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { "Assets" });
        int changedCount = 0;
        int alreadyEnabledCount = 0;
        int skippedCount = 0;

        foreach (string guid in modelGuids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            ModelImporter importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;

            if (importer == null)
            {
                skippedCount++;
                continue;
            }

            if (importer.isReadable)
            {
                alreadyEnabledCount++;
                continue;
            }

            importer.isReadable = true;
            importer.SaveAndReimport();
            changedCount++;
            Debug.Log($"[Read/Write] 已啟用：{assetPath}");
        }

        AssetDatabase.Refresh();

        Debug.Log(
            $"[Read/Write] 批次完成。修改：{changedCount}，原本已啟用：{alreadyEnabledCount}，略過：{skippedCount}，搜尋到模型：{modelGuids.Length}"
        );

        EditorUtility.DisplayDialog(
            "Read/Write 設定完成",
            $"已修改：{changedCount}\n原本已啟用：{alreadyEnabledCount}\n略過：{skippedCount}\n模型總數：{modelGuids.Length}",
            "確定"
        );
    }
}
#endif
