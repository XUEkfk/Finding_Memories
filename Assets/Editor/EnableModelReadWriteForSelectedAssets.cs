using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// 對 Project 視窗目前選取的模型，自動開啟 Model Importer 的 Read/Write。
public static class EnableModelReadWriteForSelectedAssets
{
    private const string MenuPath = "Tools/Finding Memories/Enable Readable on Selected Models";

    [MenuItem(MenuPath, false, 200)]
    private static void EnableReadWrite()
    {
        // 收集選取物件所屬的模型路徑。
        // 選取 FBX 內的 Mesh 子資產也會取得其 FBX 路徑。
        HashSet<string> modelPaths = new HashSet<string>();

        foreach (Object selectedObject in Selection.objects)
        {
            if (selectedObject == null)
                continue;

            string assetPath = AssetDatabase.GetAssetPath(selectedObject);
            if (string.IsNullOrEmpty(assetPath))
                continue;

            if (AssetImporter.GetAtPath(assetPath) is ModelImporter)
                modelPaths.Add(assetPath);
        }

        if (modelPaths.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "Enable Read/Write",
                "目前選取項目中沒有可處理的模型。請在 Project 視窗選取 FBX 或模型內的 Mesh。",
                "確定");
            return;
        }

        List<string> pathsToChange = new List<string>();

        foreach (string path in modelPaths)
        {
            ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer != null && !importer.isReadable)
                pathsToChange.Add(path);
        }

        if (pathsToChange.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "Enable Read/Write",
                "選取的模型都已經開啟 Read/Write，沒有需要修改的項目。",
                "確定");
            return;
        }

        string message =
            "即將對以下 " + pathsToChange.Count + " 個模型開啟 Read/Write，並重新匯入：\n\n" +
            string.Join("\n", pathsToChange.ToArray()) +
            "\n\n這會增加這些模型的 CPU Mesh 記憶體使用量。是否繼續？";

        if (!EditorUtility.DisplayDialog("確認啟用 Read/Write", message, "啟用並重新匯入", "取消"))
            return;

        int successCount = 0;
        List<string> errors = new List<string>();

        foreach (string path in pathsToChange)
        {
            try
            {
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    errors.Add(path + "：找不到 ModelImporter。");
                    continue;
                }

                // * 修改模型匯入設定，讓 Unity 保留 CPU Mesh 資料。
                importer.isReadable = true;
                importer.SaveAndReimport();

                // 重新取得 Importer，確認設定已套用。
                ModelImporter updatedImporter = AssetImporter.GetAtPath(path) as ModelImporter;
                if (updatedImporter != null && updatedImporter.isReadable)
                    successCount++;
                else
                    errors.Add(path + "：重新匯入後仍未確認 Read/Write 已開啟。");
            }
            catch (System.Exception exception)
            {
                errors.Add(path + "：" + exception.Message);
            }
        }

        AssetDatabase.Refresh();

        string result =
            "完成：" + successCount + " 個模型已確認開啟 Read/Write。";

        if (errors.Count > 0)
            result += "\n\n未完成項目：\n" + string.Join("\n", errors.ToArray());

        Debug.Log("[Enable Model Read/Write]\n" + result);
        EditorUtility.DisplayDialog("Enable Read/Write 結果", result, "確定");
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidateEnableReadWrite()
    {
        foreach (Object selectedObject in Selection.objects)
        {
            if (selectedObject == null)
                continue;

            string assetPath = AssetDatabase.GetAssetPath(selectedObject);
            if (string.IsNullOrEmpty(assetPath))
                continue;

            if (AssetImporter.GetAtPath(assetPath) is ModelImporter)
                return true;
        }

        return false;
    }
}
