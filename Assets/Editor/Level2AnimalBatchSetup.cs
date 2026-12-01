#if UNITY_EDITOR
using System.Collections.Generic;
using ForestAdventure;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One-time editor utility for scene-placed Level 2 animals.
/// This does not edit prefab assets or spawn new animals.
/// </summary>
public static class Level2AnimalBatchSetup
{
    private const string MenuPath = "Tools/Forest Adventure/Setup Level 2 Animals";

    [MenuItem(MenuPath)]
    private static void Setup()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("無法操作", "請先停止 Play Mode。", "確定");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded || scene.name != "Level 2")
        {
            EditorUtility.DisplayDialog("場景不正確",
                "請先開啟 Assets/Level2/Level 2.unity，且將 Level 2 設為 Active Scene。", "確定");
            return;
        }

        GameObject gemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GreenGem.prefab");
        if (gemPrefab == null)
        {
            EditorUtility.DisplayDialog("缺少 GreenGem Prefab",
                "找不到 Assets/Prefabs/GreenGem.prefab。請先確認寶石 Prefab 路徑，避免批次建立無法掉寶的動物。", "確定");
            return;
        }

        List<GameObject> animals = new List<GameObject>();
        int deer = 0, tiger = 0, horse = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            string name = root.name;
            if (IsKind(name, "Deer_001")) { animals.Add(root); deer++; }
            else if (IsKind(name, "Tiger_001")) { animals.Add(root); tiger++; }
            else if (IsKind(name, "Horse_001")) { animals.Add(root); horse++; }
        }

        if (animals.Count == 0)
        {
            EditorUtility.DisplayDialog("未找到動物", "找不到 Level 2 根物件名稱為 Deer_001、Tiger_001、Horse_001 或帶有 (數字) 後綴的動物。請先確認 Hierarchy 名稱。", "確定");
            return;
        }

        string counts = $"找到鹿 {deer}、老虎 {tiger}、馬 {horse}；共 {animals.Count} 隻。";
        if (!EditorUtility.DisplayDialog("Level 2 動物批次整合",
            counts + "\n\n將補上缺少的 EnemyHealth、SceneAnimalDeathHandler 和碰撞體，並指定 GreenGem。\n已存在的元件會保留；不會改原始 Prefab 資產，也不會更動動物位置。\n\n確定執行？", "開始整合", "取消"))
            return;

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Setup Level 2 Animals");
        int addedHealth = 0, addedDeath = 0, addedCollider = 0, assignedGems = 0;
        int missingGeometry = 0;

        foreach (GameObject animal in animals)
        {
            EnemyHealth health = animal.GetComponent<EnemyHealth>();
            if (health == null)
            {
                health = Undo.AddComponent<EnemyHealth>(animal);
                health.maxHealth = 40;
                EditorUtility.SetDirty(health);
                addedHealth++;
            }

            // Only add if no colliders exist under this specific animal.
            if (animal.GetComponentInChildren<Collider>(true) == null)
            {
                Bounds bounds;
                if (TryGetVisualBounds(animal, out bounds))
                {
                    // Use a separate collider child to avoid scale and prefab hierarchy surprises.
                    GameObject hitbox = new GameObject("AnimalHitbox");
                    Undo.RegisterCreatedObjectUndo(hitbox, "Create AnimalHitbox");
                    hitbox.transform.SetParent(animal.transform, false);
                    hitbox.transform.localPosition = Vector3.zero;
                    hitbox.transform.localRotation = Quaternion.identity;
                    hitbox.transform.localScale = Vector3.one;
                    CapsuleCollider cc = Undo.AddComponent<CapsuleCollider>(hitbox);
                    ApplyWorldBoundsToLocalCollider(animal.transform, bounds, cc);
                    cc.isTrigger = false;
                    addedCollider++;
                }
                else
                {
                    missingGeometry++;
                    Debug.LogWarning($"[Level2Setup] {animal.name} 沒有可用 Renderer，請手動調整 Collider。", animal);
                }
            }

            SceneAnimalDeathHandler death = animal.GetComponent<SceneAnimalDeathHandler>();
            if (death == null)
            {
                death = Undo.AddComponent<SceneAnimalDeathHandler>(animal);
                addedDeath++;
            }
            if (death.gemPrefab == null)
            {
                Undo.RecordObject(death, "Assign GreenGem");
                death.gemPrefab = gemPrefab;
                death.gemSpawnHeight = 0.5f;
                EditorUtility.SetDirty(death);
                assignedGems++;
            }
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        string result = counts + $"\n新增生命值：{addedHealth}\n新增死亡處理：{addedDeath}\n新增碰撞體：{addedCollider}\n指定寶石：{assignedGems}\n無法自動建立碰撞體：{missingGeometry}\n\n請確認位置、保存場景，再用 1 隻鹿和 1 隻老虎實測。";
        Debug.Log("[Level2Setup] " + result.Replace("\n", " | "));
        EditorUtility.DisplayDialog("整合完成", result, "確定");
    }

    [MenuItem(MenuPath, true)]
    private static bool ValidateSetup() => !Application.isPlaying;

    private static bool IsKind(string name, string prefix)
    {
        if (name == prefix) return true;
        if (!name.StartsWith(prefix + " (" ) || !name.EndsWith(")")) return false;
        string number = name.Substring(prefix.Length + 2, name.Length - prefix.Length - 3);
        return int.TryParse(number, out _);
    }

    private static bool TryGetVisualBounds(GameObject animal, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (Renderer renderer in animal.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        return found;
    }

    private static void ApplyWorldBoundsToLocalCollider(Transform root, Bounds bounds, CapsuleCollider capsule)
    {
        // Compute local extents using all corners, correctly handling parent rotation.
        Vector3 min = Vector3.positiveInfinity;
        Vector3 max = Vector3.negativeInfinity;
        for (int xi = -1; xi <= 1; xi += 2)
        for (int yi = -1; yi <= 1; yi += 2)
        for (int zi = -1; zi <= 1; zi += 2)
        {
            Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(xi, yi, zi));
            Vector3 local = root.InverseTransformPoint(corner);
            min = Vector3.Min(min, local);
            max = Vector3.Max(max, local);
        }
        Vector3 size = max - min;
        capsule.direction = 1;
        capsule.center = (min + max) * 0.5f;
        capsule.radius = Mathf.Max(0.1f, Mathf.Max(size.x, size.z) * 0.45f);
        capsule.height = Mathf.Max(capsule.radius * 2f, size.y * 0.9f);
    }
}
#endif
