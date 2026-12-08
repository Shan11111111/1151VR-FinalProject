
#if UNITY_EDITOR
using System.Collections.Generic;
using ForestAdventure;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BatchDeerAnimationSetup
{
    private const string MenuPath =
        "Tools/Forest Adventure/Setup Deer Animations";

    [MenuItem(MenuPath)]
    private static void Setup()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog(
                "無法執行",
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
                "場景錯誤",
                "請先開啟 Level 2 並設為 Active Scene。",
                "確定"
            );
            return;
        }

        // 找到第一隻已完成設定的鹿
        GameObject source = null;
        List<GameObject> targets = new List<GameObject>();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Deer_001")
            {
                source = root;
            }
            else if (IsDeerCopy(root.name))
            {
                targets.Add(root);
            }
        }

        if (source == null)
        {
            ShowError("找不到範本 Deer_001");
            return;
        }

        Animator sourceAnimator =
            source.GetComponent<Animator>();

        AnimalAnimationController sourceController =
            source.GetComponent<AnimalAnimationController>();

        if (sourceAnimator == null ||
            sourceController == null)
        {
            ShowError(
                "第一隻鹿缺少 Animator 或 AnimalAnimationController。"
            );
            return;
        }

        if (sourceAnimator.runtimeAnimatorController == null)
        {
            ShowError("第一隻鹿尚未指定 Animator Controller。");
            return;
        }

        if (targets.Count == 0)
        {
            ShowError("找不到其他 Deer_001 複製物件。");
            return;
        }

        bool confirmed = EditorUtility.DisplayDialog(
            "鹿動畫批次設定",
            "範本：" + source.name +
            "\nAnimator Controller：" +
            sourceAnimator.runtimeAnimatorController.name +
            "\nAvatar：" +
            (sourceAnimator.avatar != null
                ? sourceAnimator.avatar.name
                : "None") +
            "\n\n準備套用到其他 " +
            targets.Count + " 隻鹿。" +
            "\n不會修改 AI、血量、掉寶、血條或位置。" +
            "\n\n確定執行？",
            "開始設定",
            "取消"
        );

        if (!confirmed)
            return;

        Undo.IncrementCurrentGroup();

        int group = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Setup Deer Animations"
        );

        int configured = 0;
        int addedAnimators = 0;
        int addedControllers = 0;
        int skipped = 0;

        foreach (GameObject deer in targets)
        {
            // 僅處理具備原本 AI 的場景動物
            if (deer.GetComponent<EnemyAI>() == null)
            {
                Debug.LogWarning(
                    "[DeerAnimation] 缺少 EnemyAI，略過：" +
                    deer.name,
                    deer
                );
                skipped++;
                continue;
            }

            // 優先使用根物件上的 Animator
            Animator animator =
                deer.GetComponent<Animator>();

            // 如果子物件已經有 Animator，就沿用
            if (animator == null)
            {
                animator =
                    deer.GetComponentInChildren<Animator>(true);
            }

            // 完全沒有才新增
            if (animator == null)
            {
                animator =
                    Undo.AddComponent<Animator>(deer);

                addedAnimators++;
            }

            Undo.RecordObject(
                animator,
                "Configure Deer Animator"
            );

            // 複製已測試成功的 Animator 設定
            animator.runtimeAnimatorController =
                sourceAnimator.runtimeAnimatorController;

            animator.avatar = sourceAnimator.avatar;
            animator.applyRootMotion = false;

            animator.cullingMode =
                sourceAnimator.cullingMode;

            animator.updateMode =
                sourceAnimator.updateMode;

            animator.speed = sourceAnimator.speed;

            // 取得動畫控制腳本
            AnimalAnimationController controller =
                deer.GetComponent<AnimalAnimationController>();

            if (controller == null)
            {
                controller =
                    Undo.AddComponent<AnimalAnimationController>(
                        deer
                    );

                addedControllers++;
            }

            Undo.RecordObject(
                controller,
                "Configure Deer Animation Controller"
            );

            // 正確綁定每隻鹿自己的 Animator
            controller.animator = animator;

            // 複製第一隻鹿的動畫 State 設定
            controller.idleState =
                sourceController.idleState;

            controller.walkState =
                sourceController.walkState;

            controller.runState =
                sourceController.runState;

            controller.movingThreshold =
                sourceController.movingThreshold;

            controller.runThreshold =
                sourceController.runThreshold;

            controller.transitionDuration =
                sourceController.transitionDuration;

            // 記錄 Prefab Instance 的修改
            PrefabUtility
                .RecordPrefabInstancePropertyModifications(
                    animator
                );

            PrefabUtility
                .RecordPrefabInstancePropertyModifications(
                    controller
                );

            EditorUtility.SetDirty(animator);
            EditorUtility.SetDirty(controller);

            configured++;

            Debug.Log(
                "[DeerAnimation] 完成：" +
                deer.name,
                deer
            );
        }

        Undo.CollapseUndoOperations(group);

        EditorSceneManager.MarkSceneDirty(scene);

        EditorUtility.DisplayDialog(
            "鹿動畫設定完成",
            "成功設定：" + configured + " 隻" +
            "\n新增 Animator：" + addedAnimators +
            "\n新增動畫控制腳本：" + addedControllers +
            "\n略過：" + skipped +
            "\n\n請儲存 Level 2 場景並測試。",
            "確定"
        );

        Debug.Log(
            "[DeerAnimation] 批次設定完成：" +
            configured + " 隻鹿"
        );
    }

    private static bool IsDeerCopy(string name)
    {
        const string prefix = "Deer_001";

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

    private static void ShowError(string message)
    {
        Debug.LogError("[DeerAnimation] " + message);

        EditorUtility.DisplayDialog(
            "動畫設定失敗",
            message,
            "確定"
        );
    }
}
#endif
