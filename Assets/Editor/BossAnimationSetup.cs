
#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class BossAnimationSetup
{
    private const string MenuPath =
        "Tools/Forest Adventure/Setup Boss Animations";

    private const string AnimationFolder =
        "Assets/Blink/Art/Animals/Stylized/Bear/Bear_Animations";

    private const string ControllerPath =
        "Assets/Level3/Bear/Animator/BossAnimation.controller";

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
            scene.name != "Level 3")
        {
            Show("請先開啟 Level 3 場景。");
            return;
        }

        GameObject bear = null;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == "Bear")
            {
                bear = root;
                break;
            }
        }

        if (bear == null)
        {
            Show("找不到 Level 3 的 Bear。");
            return;
        }

        string[] stateNames =
        {
            "Idle",
            "Chase",
            "Prepare",
            "Charge",
            "Recover",
            "Dead",
            "Eat",
            "Hurt"
        };

        string[] clipNames =
        {
            "Bear_IdleCombat",
            "Bear_RunForward",
            "Bear_Buff",
            "Bear_Attack1",
            "Bear_IdleCombat",
            "Bear_Death",
            "Bear_Eat",
            "Bear_GetHitFromFront"
        };

        AnimationClip[] clips =
            new AnimationClip[clipNames.Length];

        // 先檢查所有素材，避免建立一半
        for (int i = 0; i < clipNames.Length; i++)
        {
            clips[i] = FindClip(clipNames[i]);

            if (clips[i] == null)
            {
                Show(
                    "找不到動畫：" + clipNames[i] +
                    "\n請確認 Blink 熊王素材仍在專案中。"
                );
                return;
            }
        }

        if (!EditorUtility.DisplayDialog(
            "熊王動畫設定",
            "已找到 8 個動畫狀態所需的素材。" +
            "\n\n將建立或更新 BossAnimation.controller，" +
            "並指定到 Level 3 的 Bear。" +
            "\n\n不修改 BossController、血量或位置。",
            "開始",
            "取消"))
        {
            return;
        }

        AnimatorController controller =
            AssetDatabase.LoadAssetAtPath<AnimatorController>(
                ControllerPath
            );

        if (controller == null)
        {
            controller =
                AnimatorController.CreateAnimatorControllerAtPath(
                    ControllerPath
                );
        }

        AnimatorStateMachine machine =
            controller.layers[0].stateMachine;

        AnimatorState idle = null;

        for (int i = 0; i < stateNames.Length; i++)
        {
            AnimatorState state = null;

            foreach (ChildAnimatorState child in machine.states)
            {
                if (child.state.name == stateNames[i])
                {
                    state = child.state;
                    break;
                }
            }

            if (state == null)
                state = machine.AddState(stateNames[i]);

            state.motion = clips[i];

            EditorUtility.SetDirty(state);

            if (stateNames[i] == "Idle")
                idle = state;
        }

        machine.defaultState = idle;

        Animator animator = bear.GetComponent<Animator>();

        if (animator == null)
            animator = Undo.AddComponent<Animator>(bear);

        Undo.RecordObject(animator, "Setup Boss Animator");

        // 保留原本的 Bear Avatar
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        PrefabUtility.RecordPrefabInstancePropertyModifications(
            animator
        );

        EditorUtility.SetDirty(animator);
        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(controller);

        EditorSceneManager.MarkSceneDirty(scene);

        AssetDatabase.SaveAssets();

        Debug.Log(
            "[BossAnimation] 已建立熊王 8 個動畫狀態，" +
            "保留原本 Avatar 與 BossController。"
        );

        EditorUtility.DisplayDialog(
            "設定完成",
            "熊王 Animator 已設定！" +
            "\n\nController：" + ControllerPath +
            "\n\n接下來需要讓 BossController 的狀態" +
            "與動畫切換連動。",
            "確定"
        );
    }

    private static AnimationClip FindClip(string clipName)
    {
        string[] guids = AssetDatabase.FindAssets(
            "t:AnimationClip",
            new[] { AnimationFolder }
        );

        foreach (string guid in guids)
        {
            string path =
                AssetDatabase.GUIDToAssetPath(guid);

            Object[] assets =
                AssetDatabase.LoadAllAssetsAtPath(path);

            foreach (Object asset in assets)
            {
                AnimationClip clip = asset as AnimationClip;

                if (clip != null &&
                    clip.name == clipName)
                {
                    return clip;
                }
            }
        }

        return null;
    }

    private static void Show(string message)
    {
        Debug.LogWarning("[BossAnimation] " + message);

        EditorUtility.DisplayDialog(
            "熊王動畫設定",
            message,
            "確定"
        );
    }
}
#endif
