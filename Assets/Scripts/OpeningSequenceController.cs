
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestAdventure
{
    public class OpeningSequenceController : MonoBehaviour
    {
        [Header("References")]
        public LevelSceneManager levelSceneManager;
        public PlayerController player;
        public PlayerCombat playerCombat;

        public GameObject weaponVisualPivot;
        public GameObject interactionPrompt;

        [Header("Eye Opening")]
        public EyeOpeningEffect eyeOpeningEffect;

        [Header("Opening Settings")]
        public float wakeUpDelay = 0.5f;

        private bool openingStarted;

        private void Start()
        {
            if (levelSceneManager == null)
            {
                levelSceneManager =
                    FindFirstObjectByType<LevelSceneManager>();
            }

            if (player == null)
            {
                player =
                    FindFirstObjectByType<PlayerController>();
            }

            if (playerCombat == null)
            {
                playerCombat =
                    FindFirstObjectByType<PlayerCombat>();
            }

            if (levelSceneManager != null)
            {
                levelSceneManager.LevelReady += OnLevelReady;
            }
        }

        private void OnDestroy()
        {
            if (levelSceneManager != null)
            {
                levelSceneManager.LevelReady -= OnLevelReady;
            }
        }

        private void OnLevelReady(GamePhase phase)
        {
            if (phase != GamePhase.Explore ||
                openingStarted)
            {
                return;
            }

            openingStarted = true;

            // 立即用眼皮遮住新場景
            // 避免 LoadingPanel 關閉時閃出木屋畫面
            if (eyeOpeningEffect != null)
            {
                eyeOpeningEffect.PrepareClosed();
            }

            StartCoroutine(PlayOpening());
        }

        private IEnumerator PlayOpening()
        {
            bool combatWasEnabled =
                playerCombat != null &&
                playerCombat.enabled;

            bool weaponWasActive =
                weaponVisualPivot != null &&
                weaponVisualPivot.activeSelf;

            // 起床及對話期間暫時禁止操作
            if (player != null)
                player.SetLocked(true);

            if (playerCombat != null)
                playerCombat.enabled = false;

            if (weaponVisualPivot != null)
                weaponVisualPivot.SetActive(false);

            if (interactionPrompt != null)
                interactionPrompt.SetActive(false);

            Debug.Log("[Opening] 開始起床演出");

            // 載入後短暫維持閉眼
            yield return new WaitForSecondsRealtime(
                wakeUpDelay);

            // 睜眼動畫
            if (eyeOpeningEffect != null)
            {
                yield return StartCoroutine(
                    eyeOpeningEffect.OpenEyes());
            }

            // 找到第一關 NPC
            ForestGuardianNPC npc = FindLevel1NPC();

            if (npc != null)
            {
                // 自動開始第一句對話
                npc.Interact();

                Debug.Log("[Opening] NPC 自動開始對話");

                // 等待所有對話結束
                while (npc != null && npc.IsTalking)
                {
                    yield return null;
                }
            }
            else
            {
                Debug.LogWarning(
                    "[Opening] 找不到第一關 NPC");
            }

            // 對話結束後恢復原本操作
            if (weaponVisualPivot != null)
            {
                weaponVisualPivot.SetActive(
                    weaponWasActive);
            }

            if (playerCombat != null)
            {
                playerCombat.enabled =
                    combatWasEnabled;
            }

            if (player != null)
            {
                player.SetLocked(false);
            }

            Debug.Log("[Opening] 起床流程完成");
        }

        private ForestGuardianNPC FindLevel1NPC()
        {
            if (levelSceneManager == null)
                return null;

            Scene scene = SceneManager.GetSceneByPath(
                levelSceneManager.level1);

            if (!scene.IsValid() || !scene.isLoaded)
                return null;

            foreach (GameObject root
                     in scene.GetRootGameObjects())
            {
                ForestGuardianNPC npc =
                    root.GetComponentInChildren<
                        ForestGuardianNPC>(true);

                if (npc != null)
                    return npc;
            }

            return null;
        }
    }
}
