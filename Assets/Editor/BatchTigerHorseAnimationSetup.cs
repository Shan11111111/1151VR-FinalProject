
#if UNITY_EDITOR
using System.Collections.Generic;
using ForestAdventure;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BatchTigerHorseAnimationSetup
{
    private const string MenuPath =
        "Tools/Forest Adventure/Setup Tiger and Horse Animations";

    [MenuItem(MenuPath)]
    private static void Setup()
    {
        if (Application.isPlaying)
        {
            Show("請先停止 Play Mode。");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();

        if (!scene.IsValid() ||
            !scene.isLoaded ||
            scene.name != "Level 2")
        {
            Show("請先開啟 Level 2 場景。");
            return;
        }

        if (!EditorUtility.DisplayDialog(
            "整合老虎與馬動畫",
            "將自動建立 Idle、Walk、Run 控制器，" +
            "並設定第二關的老虎與馬。\n\n" +
            "原本的 AI、血量、掉寶、位置與血條不會更動。" +
            "\n\n確定開始？",
            "開始",
            "取消"))
        {
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName(
            "Setup Tiger and Horse Animations"
        );

        int tigerCount = SetupKind(
            scene,
            "Tiger_001 1",
            "Assets/Level2/Tiger/Model/Tiger_001 1.fbx",
            "Assets/Level2/Tiger/Animation/Tiger_AnimationController.controller",
            "Tiger_001_idle",
            "Tiger_001_walk",
            "Tiger_001_run"
        );

        int horseCount = SetupKind(
            scene,
            "Horse_001",
            "Assets/Level2/Horse/Model/Horse_001.fbx",
            "Assets/Level2/Horse/Animation/Horse_AnimationController.controller",
            "Horse_001_idle",
            "Horse_001_walk",
            "Horse_001_run"
        );

        Undo.CollapseUndoOperations(group);

        EditorSceneManager.MarkSceneDirty(scene);

        AssetDatabase.SaveAssets();

        string message =
            "老虎完成：" + tigerCount + " 隻\n" +
            "馬完成：" + horseCount + " 隻\n\n" +
            "如果數量不足，請查看 Console 警告。" +
            "\n請儲存場景並測試動畫。";

        Debug.Log("[AnimalSetup] " + message);

        EditorUtility.DisplayDialog(
            "動畫整合結果",
            message,
            "確定"
        );
    }

    private static int SetupKind(
        Scene scene,
        string prefix,
        string modelPath,
        string controllerPath,
        string idleName,
        string walkName,
        string runName)
    {
        // 讀取 FBX 中的動畫
        AnimationClip idle =
            FindClip(modelPath, idleName);

        AnimationClip walk =
            FindClip(modelPath, walkName);

        AnimationClip run =
            FindClip(modelPath, runName);

        if (idle == null || walk == null || run == null)
        {
            Debug.LogError(
                "[AnimalSetup] 動畫不完整：" + prefix +
                "\n請確認：" + modelPath
            );
            return 0;
        }

        // 讀取原始模型 Avatar
        Avatar avatar = FindAvatar(modelPath);

        if (avatar == null || !avatar.isValid)
        {
            Debug.LogError(
                "[AnimalSetup] 缺少有效 Avatar：" +
                prefix +
                "\n請先開啟 FBX 的 Rig 分頁，" +
                "設定 Generic / Create From This Model，" +
                "按 Apply 後重新執行。"
            );
            return 0;
        }

        // 如果控制器已存在，直接沿用
        AnimatorController controller =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(
                controllerPath
            );

        if (controller == null)
        {
            controller =
                AnimatorController.CreateAnimatorControllerAtPath(
                    controllerPath
                );
        }

        // 建立或更新三個動畫 State
        AnimatorStateMachine stateMachine =
            controller.layers[0].stateMachine;

        AnimatorState idleState =
            GetOrCreateState(stateMachine, "Idle", idle);

        GetOrCreateState(stateMachine, "Walk", walk);
        GetOrCreateState(stateMachine, "Run", run);

        stateMachine.defaultState = idleState;

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(stateMachine);

        int count = 0;

        foreach (GameObject animal in scene.GetRootGameObjects())
        {
            if (!IsAnimal(animal.name, prefix))
                continue;

            // 避免處理到非正式動物
            if (animal.GetComponent<EnemyAI>() == null ||
                animal.GetComponent<EnemyHealth>() == null)
            {
                Debug.LogWarning(
                    "[AnimalSetup] 缺少 AI 或生命值，略過：" +
                    animal.name,
                    animal
                );
                continue;
            }

            // 優先沿用已存在的 Animator
            Animator animator =
                animal.GetComponent<Animator>();

            if (animator == null)
                animator =
                    animal.GetComponentInChildren<Animator>(true);

            if (animator == null)
                animator = Undo.AddComponent<Animator>(animal);

            Undo.RecordObject(
                animator,
                "Configure Animal Animator"
            );

            animator.runtimeAnimatorController = controller;
            animator.avatar = avatar;
            animator.applyRootMotion = false;
            animator.cullingMode =
                AnimatorCullingMode.AlwaysAnimate;

            // 取得或新增 AI 動畫控制器
            AnimalAnimationController animation =
                animal.GetComponent<AnimalAnimationController>();

            if (animation == null)
            {
                animation =
                    Undo.AddComponent<AnimalAnimationController>(
                        animal
                    );
            }

            Undo.RecordObject(
                animation,
                "Configure Animal Animation"
            );

            animation.animator = animator;

            animation.idleState = "Idle";
            animation.walkState = "Walk";
            animation.runState = "Run";

            animation.movingThreshold = 0.08f;
            animation.runThreshold = 3f;
            animation.transitionDuration = 0.15f;

            PrefabUtility.RecordPrefabInstancePropertyModifications(
                animator
            );

            PrefabUtility.RecordPrefabInstancePropertyModifications(
                animation
            );

            EditorUtility.SetDirty(animator);
            EditorUtility.SetDirty(animation);

            count++;

            Debug.Log(
                "[AnimalSetup] 完成：" + animal.name,
                animal
            );
        }

        return count;
    }

    private static AnimationClip FindClip(
        string path,
        string name)
    {
        foreach (Object asset in
                 AssetDatabase.LoadAllAssetsAtPath(path))
        {
            AnimationClip clip = asset as AnimationClip;

            if (clip != null && clip.name == name)
                return clip;
        }

        return null;
    }

    private static Avatar FindAvatar(string path)
    {
        foreach (Object asset in
                 AssetDatabase.LoadAllAssetsAtPath(path))
        {
            Avatar avatar = asset as Avatar;

            if (avatar != null && avatar.isValid)
                return avatar;
        }

        return null;
    }

    private static AnimatorState GetOrCreateState(
        AnimatorStateMachine machine,
        string stateName,
        AnimationClip clip)
    {
        AnimatorState state = null;

        foreach (ChildAnimatorState child in machine.states)
        {
            if (child.state.name == stateName)
            {
                state = child.state;
                break;
            }
        }

        if (state == null)
            state = machine.AddState(stateName);

        state.motion = clip;
        EditorUtility.SetDirty(state);

        return state;
    }

    private static bool IsAnimal(
        string name,
        string prefix)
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

    private static void Show(string message)
    {
        EditorUtility.DisplayDialog(
            "動畫批次設定",
            message,
            "確定"
        );
    }
}
#endif
