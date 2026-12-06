
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ForestAdventure
{
    public class ManualLevelTester : MonoBehaviour
    {
        [Header("Test Shortcuts")]
        public bool enableTestKeys = true;

#if UNITY_EDITOR
        [Header("Inspector Quick Test")]
        [Tooltip("Play Mode 勾選後，直接速通第三關")]
        public bool skipToBossNow = false;
#endif

        private bool isSkipping = false;

        private void Update()
        {
#if UNITY_EDITOR
            // Inspector 勾選：立即執行一次
            if (skipToBossNow)
            {
                skipToBossNow = false;
                SkipToBoss();
            }
#endif

            if (!enableTestKeys ||
                Keyboard.current == null)
                return;

            if (Keyboard.current.f1Key.wasPressedThisFrame)
                SkipExploration();

            if (Keyboard.current.f2Key.wasPressedThisFrame)
                PrintStatus();

            if (Keyboard.current.f3Key.wasPressedThisFrame)
                CompleteHuntingTest();

            if (Keyboard.current.f4Key.wasPressedThisFrame)
                SkipToBoss();
        }

        // F1：進入第二關
        private void SkipExploration()
        {
            GameManager gm = GameManager.Instance;

            if (gm == null || isSkipping)
                return;

            if (gm.Phase != GamePhase.Explore)
                return;

            gm.AcceptQuest();
            gm.CompleteExploration();

            Debug.Log("[Tester] 已要求進入第二關");
        }

        // F2：顯示狀態
        private void PrintStatus()
        {
            GameManager gm = GameManager.Instance;

            if (gm == null)
                return;

            Debug.Log(
                "[Tester] Phase=" + gm.Phase +
                " | Kills=" + gm.Kills +
                " | Gems=" + gm.GemsCollectedTotal +
                " | SpecialGun=" + gm.SpecialGunUnlocked +
                " | Time=" + gm.TimeLeft.ToString("0.0")
            );
        }

        // F3：完成第二關條件
        private void CompleteHuntingTest()
        {
            GameManager gm = GameManager.Instance;

            if (gm == null ||
                gm.Phase != GamePhase.Hunting)
                return;

            CompleteHuntingConditions(gm);

            Debug.Log("[Tester] 第二關條件已完成");
            PrintStatus();
        }

        // F4 / Inspector：速通第三關
        public void SkipToBoss()
        {
            if (isSkipping)
                return;

            StartCoroutine(SkipToBossRoutine());
        }

        private IEnumerator SkipToBossRoutine()
        {
            isSkipping = true;

            GameManager gm = GameManager.Instance;

            LevelSceneManager sceneManager =
                FindFirstObjectByType<LevelSceneManager>();

            if (gm == null || sceneManager == null)
            {
                Debug.LogError(
                    "[Tester] 找不到 GameManager " +
                    "或 LevelSceneManager"
                );

                isSkipping = false;
                yield break;
            }

            if (gm.Phase == GamePhase.Boss)
            {
                Debug.Log("[Tester] 目前已在第三關");

                isSkipping = false;
                yield break;
            }

            if (gm.Phase == GamePhase.Won ||
                gm.Phase == GamePhase.Lost)
            {
                Debug.LogWarning(
                    "[Tester] 請先重新開始遊戲"
                );

                isSkipping = false;
                yield break;
            }

            // 先確認遊戲已經開始載入正式關卡
            bool level1Loaded =
                SceneManager.GetSceneByPath(
                    sceneManager.level1
                ).isLoaded;

            bool level2Loaded =
                SceneManager.GetSceneByPath(
                    sceneManager.level2
                ).isLoaded;

            if (!level1Loaded && !level2Loaded)
            {
                Debug.LogWarning(
                    "[Tester] 請先點開始遊戲，" +
                    "等待第一關載入後再勾選"
                );

                isSkipping = false;
                yield break;
            }

            Debug.Log(
                "[Tester] 開始速通第三關"
            );

            // 如果在第一關，先正常進入第二關
            if (gm.Phase == GamePhase.Explore)
            {
                gm.AcceptQuest();
                gm.CompleteExploration();
            }

            // 等待第二關場景真正載入完成
            float startTime = Time.realtimeSinceStartup;

            while (true)
            {
                bool ready =
                    gm.Phase == GamePhase.Hunting &&
                    SceneManager.GetSceneByPath(
                        sceneManager.level2
                    ).isLoaded;

                if (ready)
                    break;

                if (Time.realtimeSinceStartup -
                    startTime > 20f)
                {
                    Debug.LogError(
                        "[Tester] 第二關載入逾時，" +
                        "請檢查 LevelSceneManager"
                    );

                    isSkipping = false;
                    yield break;
                }

                yield return null;
            }

            // 等待場景初始化
            yield return null;

            CompleteHuntingConditions(gm);

            if (!gm.SpecialGunUnlocked)
            {
                Debug.LogError(
                    "[Tester] 特殊槍解鎖失敗"
                );

                isSkipping = false;
                yield break;
            }

            // 等待第二關的場景切換流程完成
            // 避免前一次載入尚未結束就切換 Boss
            yield return new WaitForSecondsRealtime(0.5f);

            // 使用既有的第三關進入程序
            bool success = gm.EnterBossPortal();

            if (success)
            {
                Debug.Log(
                    "[Tester] 已切換至 Boss 階段，" +
                    "正在載入第三關"
                );
            }
            else
            {
                Debug.LogError(
                    "[Tester] 無法進入第三關"
                );
            }

            PrintStatus();

            isSkipping = false;
        }

        private void CompleteHuntingConditions(
            GameManager gm)
        {
            if (gm.Phase != GamePhase.Hunting)
                return;

            while (gm.Kills < gm.requiredKills)
            {
                gm.RegisterKill();
            }

            int missingGems =
                gm.requiredCollectedGems -
                gm.GemsCollectedTotal;

            if (missingGems > 0)
            {
                gm.AddGems(missingGems);
            }

            gm.TryUnlockSpecialGun();
        }
    }
}
