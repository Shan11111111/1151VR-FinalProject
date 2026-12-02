
#if UNITY_EDITOR
using System.Collections.Generic;
using ForestAdventure;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 批次整合 Level 2 場景中的 30 隻動物。
/// 不修改 Prefab 資產、不新增動物、不改動動物位置。
/// </summary>
public static class Level2AnimalBatchSetup
{
    private const string MenuPath =
        "Tools/Forest Adventure/Setup Level 2 Animals";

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
                "請先開啟 Assets/Level2/Level 2.unity。",
                "確定"
            );
            return;
        }

        GameObject gemPrefab =
            AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/GreenGem.prefab"
            );

        if (gemPrefab == null)
        {
            EditorUtility.DisplayDialog(
                "缺少 GreenGem",
                "找不到 Assets/Prefabs/GreenGem.prefab。",
                "確定"
            );
            return;
        }

        List<GameObject> animals = new List<GameObject>();

        int deer = 0;
        int tiger = 0;
        int horse = 0;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            string name = root.name;

            if (IsKind(name, "Deer_001"))
            {
                animals.Add(root);
                deer++;
            }
            else if (IsKind(name, "Tiger_001"))
            {
                animals.Add(root);
                tiger++;
            }
            else if (IsKind(name, "Horse_001"))
            {
                animals.Add(root);
                horse++;
            }
        }

        if (animals.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "找不到動物",
                "Level 2 場景內找不到指定的動物。",
                "確定"
            );
            return;
        }

        string counts =
            $"鹿 {deer}、老虎 {tiger}、馬 {horse}；" +
            $"共 {animals.Count} 隻。";

        bool confirm = EditorUtility.DisplayDialog(
            "Level 2 動物 AI 批次整合",
            counts +
            "\n\n這次將：\n" +
            "1. 將動物 Max Health 統一設為 40\n" +
            "2. 補上缺少的 EnemyAI\n" +
            "3. 鹿設定逃跑、老虎靠近、馬巡邏\n" +
            "4. 設定各自的活動中心與半徑\n" +
            "5. 保留死亡掉寶、Collider 和位置\n" +
            "6. 不修改原始 Prefab\n\n" +
            "現有 EnemyAI 的行為參數也會更新。\n" +
            "確定執行？",
            "開始整合",
            "取消"
        );

        if (!confirm)
            return;

        Undo.IncrementCurrentGroup();

        int group = Undo.GetCurrentGroup();

        Undo.SetCurrentGroupName(
            "Setup Level 2 Animal AI"
        );

        int addedHealth = 0;
        int updatedHealth = 0;
        int addedDeath = 0;
        int addedCollider = 0;
        int assignedGems = 0;
        int addedAI = 0;
        int updatedAI = 0;
        int missingGeometry = 0;

        foreach (GameObject animal in animals)
        {
            // ==============================
            // 1. 動物生命值
            // ==============================

            EnemyHealth health =
                animal.GetComponent<EnemyHealth>();

            if (health == null)
            {
                health = Undo.AddComponent<EnemyHealth>(animal);
                addedHealth++;
            }
            else
            {
                Undo.RecordObject(
                    health,
                    "Update Animal Health"
                );
                updatedHealth++;
            }

            health.maxHealth = 40;

            EditorUtility.SetDirty(health);

            // ==============================
            // 2. 動物碰撞體
            // ==============================

            if (animal.GetComponentInChildren<Collider>(true)
                == null)
            {
                Bounds bounds;

                if (TryGetVisualBounds(animal, out bounds))
                {
                    GameObject hitbox =
                        new GameObject("AnimalHitbox");

                    Undo.RegisterCreatedObjectUndo(
                        hitbox,
                        "Create AnimalHitbox"
                    );

                    hitbox.transform.SetParent(
                        animal.transform,
                        false
                    );

                    hitbox.transform.localPosition =
                        Vector3.zero;

                    hitbox.transform.localRotation =
                        Quaternion.identity;

                    hitbox.transform.localScale =
                        Vector3.one;

                    CapsuleCollider cc =
                        Undo.AddComponent<CapsuleCollider>(
                            hitbox
                        );

                    ApplyWorldBoundsToLocalCollider(
                        animal.transform,
                        bounds,
                        cc
                    );

                    cc.isTrigger = false;

                    addedCollider++;
                }
                else
                {
                    missingGeometry++;

                    Debug.LogWarning(
                        "[Level2Setup] " + animal.name +
                        " 無法建立 Collider",
                        animal
                    );
                }
            }

            // ==============================
            // 3. 死亡與寶石掉落
            // ==============================

            SceneAnimalDeathHandler death =
                animal.GetComponent<SceneAnimalDeathHandler>();

            if (death == null)
            {
                death =
                    Undo.AddComponent<SceneAnimalDeathHandler>(
                        animal
                    );

                addedDeath++;
            }

            if (death.gemPrefab == null)
            {
                Undo.RecordObject(
                    death,
                    "Assign GreenGem"
                );

                death.gemPrefab = gemPrefab;
                death.gemSpawnHeight = 0.5f;

                EditorUtility.SetDirty(death);

                assignedGems++;
            }

            // ==============================
            // 4. 動物 AI
            // ==============================

            EnemyAI ai = animal.GetComponent<EnemyAI>();

            if (ai == null)
            {
                ai = Undo.AddComponent<EnemyAI>(animal);
                addedAI++;
            }
            else
            {
                Undo.RecordObject(
                    ai,
                    "Update Animal AI"
                );

                updatedAI++;
            }

            // 每隻動物使用自己的初始位置
            ai.huntCentre = animal.transform.position;

            // 路線限制與行為設定
            if (IsKind(animal.name, "Deer_001"))
            {
                ai.behaviour = AnimalBehaviour.Flee;
                ai.speed = 2.5f;
                ai.detectionRange = 10f;
                ai.huntRadius = 8f;
            }
            else if (IsKind(animal.name, "Tiger_001"))
            {
                ai.behaviour = AnimalBehaviour.Approach;
                ai.speed = 3.5f;
                ai.detectionRange = 12f;
                ai.huntRadius = 10f;
            }
            else if (IsKind(animal.name, "Horse_001"))
            {
                ai.behaviour = AnimalBehaviour.Patrol;
                ai.speed = 2f;
                ai.detectionRange = 10f;
                ai.huntRadius = 12f;
            }

            EditorUtility.SetDirty(ai);
        }

        Undo.CollapseUndoOperations(group);

        EditorSceneManager.MarkSceneDirty(scene);

        string result =
            counts +
            "\n\n新增生命值元件：" + addedHealth +
            "\n更新生命值：" + updatedHealth +
            "\n新增死亡處理：" + addedDeath +
            "\n新增碰撞體：" + addedCollider +
            "\n指定寶石：" + assignedGems +
            "\n新增 AI：" + addedAI +
            "\n更新 AI：" + updatedAI +
            "\n無法建立碰撞體：" + missingGeometry +
            "\n\n請按 Ctrl+S 儲存場景。" +
            "\n正式遊戲中測試動物是否移動。";

        Debug.Log(
            "[Level2Setup] " +
            result.Replace("\n", " | ")
        );

        EditorUtility.DisplayDialog(
            "AI 整合完成",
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

    private static bool TryGetVisualBounds(
        GameObject animal,
        out Bounds bounds
    )
    {
        bounds = default;
        bool found = false;

        foreach (Renderer renderer in
            animal.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer)
                continue;

            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        return found;
    }

    private static void ApplyWorldBoundsToLocalCollider(
        Transform root,
        Bounds bounds,
        CapsuleCollider capsule
    )
    {
        Vector3 min = Vector3.positiveInfinity;
        Vector3 max = Vector3.negativeInfinity;

        for (int xi = -1; xi <= 1; xi += 2)
        for (int yi = -1; yi <= 1; yi += 2)
        for (int zi = -1; zi <= 1; zi += 2)
        {
            Vector3 corner =
                bounds.center +
                Vector3.Scale(
                    bounds.extents,
                    new Vector3(xi, yi, zi)
                );

            Vector3 local =
                root.InverseTransformPoint(corner);

            min = Vector3.Min(min, local);
            max = Vector3.Max(max, local);
        }

        Vector3 size = max - min;

        capsule.direction = 1;
        capsule.center = (min + max) * 0.5f;

        capsule.radius = Mathf.Max(
            0.1f,
            Mathf.Max(size.x, size.z) * 0.45f
        );

        capsule.height = Mathf.Max(
            capsule.radius * 2f,
            size.y * 0.9f
        );
    }
}
#endif
