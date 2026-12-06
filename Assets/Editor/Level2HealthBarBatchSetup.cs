
#if UNITY_EDITOR
using System.Collections.Generic;
using ForestAdventure;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Level2HealthBarBatchSetup
{
    private const string MenuPath =
        "Tools/Forest Adventure/Setup Level 2 Health Bars";

    [MenuItem(MenuPath)]
    private static void Setup()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "無法操作",
                "請先停止 Play Mode。",
                "確定"
            );
            return;
        }

        Scene scene = SceneManager.GetActiveScene();

        if (!scene.IsValid() ||
            !scene.isLoaded ||
            scene.name != "Level 2")
        {
            EditorUtility.DisplayDialog(
                "場景不正確",
                "請先開啟 Level 2.unity，" +
                "並將 Level 2 設為 Active Scene。",
                "確定"
            );
            return;
        }

        List<GameObject> animals = new List<GameObject>();

        GameObject templateAnimal = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (IsKind(root.name, "Deer_001") ||
                IsKind(root.name, "Tiger_001") ||
                IsKind(root.name, "Horse_001"))
            {
                animals.Add(root);
            }

            if (root.name == "Deer_001")
                templateAnimal = root;
        }

        if (templateAnimal == null)
        {
            EditorUtility.DisplayDialog(
                "找不到範本",
                "找不到第一隻 Deer_001。",
                "確定"
            );
            return;
        }

        Transform template =
            templateAnimal.transform.Find("HealthBarCanvas");

        if (template == null)
        {
            EditorUtility.DisplayDialog(
                "缺少血條範本",
                "請確認第一隻 Deer_001 底下" +
                "已建立 HealthBarCanvas。",
                "確定"
            );
            return;
        }

        if (template.GetComponent<Canvas>() == null ||
            template.GetComponentInChildren<Slider>(true) == null ||
            template.GetComponentInChildren<TMP_Text>(true) == null)
        {
            EditorUtility.DisplayDialog(
                "血條範本不完整",
                "HealthBarCanvas 必須包含 Canvas、" +
                "HealthSlider 和 HealthText。",
                "確定"
            );
            return;
        }

        int missingHealth = 0;

        foreach (GameObject animal in animals)
        {
            if (animal.GetComponent<EnemyHealth>() == null)
                missingHealth++;
        }

        if (missingHealth > 0)
        {
            EditorUtility.DisplayDialog(
                "缺少 EnemyHealth",
                $"有 {missingHealth} 隻動物沒有 EnemyHealth，" +
                "請先完成動物整合。",
                "確定"
            );
            return;
        }

        bool confirm = EditorUtility.DisplayDialog(
            "Level 2 血條批次安裝",
            $"找到 {animals.Count} 隻動物。\n\n" +
            "將使用第一隻 Deer_001 的 HealthBarCanvas" +
            "作為範本。\n\n" +
            "每隻動物將獲得：\n" +
            "1. 獨立的紅色血條\n" +
            "2. 獨立的 EnemyHealth 連接\n" +
            "3. 受傷後顯示 3 秒\n" +
            "4. 距離超過 15 公尺隱藏\n" +
            "5. 面向玩家攝影機\n\n" +
            "已有血條的動物不會重複建立。\n" +
            "不修改動物位置、AI、生命值或掉寶。",
            "開始安裝",
            "取消"
        );

        if (!confirm)
            return;

        Undo.IncrementCurrentGroup();

        int group = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Setup Level 2 Health Bars"
        );

        int created = 0;
        int updated = 0;
        int failed = 0;

        foreach (GameObject animal in animals)
        {
            Transform existing =
                animal.transform.Find("HealthBarCanvas");

            GameObject canvasObject;

            if (existing == null)
            {
                canvasObject = Object.Instantiate(
                    template.gameObject,
                    animal.transform,
                    false
                );

                canvasObject.name = "HealthBarCanvas";

                Undo.RegisterCreatedObjectUndo(
                    canvasObject,
                    "Create Animal Health Bar"
                );

                created++;
            }
            else
            {
                canvasObject = existing.gameObject;
                updated++;
            }

            AnimalHealthBar bar =
                canvasObject.GetComponent<AnimalHealthBar>();

            if (bar == null)
            {
                bar = Undo.AddComponent<AnimalHealthBar>(
                    canvasObject
                );
            }
            else
            {
                Undo.RecordObject(
                    bar,
                    "Connect Animal Health Bar"
                );
            }

            EnemyHealth health =
                animal.GetComponent<EnemyHealth>();

            Slider slider =
                canvasObject.GetComponentInChildren<Slider>(true);

            TMP_Text hpText =
                canvasObject.GetComponentInChildren<TMP_Text>(true);

            Canvas canvas =
                canvasObject.GetComponent<Canvas>();

            if (slider == null ||
                hpText == null ||
                canvas == null)
            {
                failed++;
                Debug.LogWarning(
                    "[HealthBar] 血條結構不完整：" +
                    animal.name,
                    animal
                );
                continue;
            }

            bar.health = health;
            bar.healthSlider = slider;
            bar.healthText = hpText;
            bar.visibleDistance = 15f;
            bar.displaySeconds = 3f;

            Undo.RecordObject(
                canvas,
                "Configure World Space Canvas"
            );

            canvas.renderMode = RenderMode.WorldSpace;

            // 血條不需要接收 UI 點擊事件
            GraphicRaycaster raycaster =
                canvasObject.GetComponent<GraphicRaycaster>();

            if (raycaster != null)
            {
                Undo.DestroyObjectImmediate(raycaster);
            }

            EditorUtility.SetDirty(bar);
            EditorUtility.SetDirty(canvas);
        }

        Undo.CollapseUndoOperations(group);

        EditorSceneManager.MarkSceneDirty(scene);

        string result =
            $"找到動物：{animals.Count}\n" +
            $"新增血條：{created}\n" +
            $"更新既有血條：{updated}\n" +
            $"結構不完整：{failed}\n\n" +
            "請按 Ctrl+S 儲存場景。\n" +
            "再進入第二關測試射擊。";

        Debug.Log(
            "[Level2HealthBar] " +
            result.Replace("\n", " | ")
        );

        EditorUtility.DisplayDialog(
            "血條安裝完成",
            result,
            "確定"
        );
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidateSetup()
    {
        return !Application.isPlaying;
    }

    private static bool IsKind(
        string name,
        string prefix
    )
    {
        if (name == prefix)
            return true;

        if (!name.StartsWith(prefix + " (") ||
            !name.EndsWith(")"))
        {
            return false;
        }

        string number = name.Substring(
            prefix.Length + 2,
            name.Length - prefix.Length - 3
        );

        return int.TryParse(number, out _);
    }
}
#endif
