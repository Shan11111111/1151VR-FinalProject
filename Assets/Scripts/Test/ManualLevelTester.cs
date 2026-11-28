
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestAdventure
{
    public class ManualLevelTester : MonoBehaviour
    {
        [Header("Test Shortcuts")]
        public bool enableTestKeys = true;

        private void Update()
        {
            if (!enableTestKeys)
                return;

            if (Keyboard.current == null)
                return;

            // F1：第一關直接進入第二關
            if (Keyboard.current.f1Key.wasPressedThisFrame)
            {
                SkipExploration();
            }

            // F2：印出目前遊戲狀態
            if (Keyboard.current.f2Key.wasPressedThisFrame)
            {
                PrintStatus();
            }

            // F3：模擬完成第二關條件
            if (Keyboard.current.f3Key.wasPressedThisFrame)
            {
                CompleteHuntingTest();
            }
        }

        private void SkipExploration()
        {
            GameManager gm = GameManager.Instance;

            if (gm == null)
                return;

            if (gm.Phase != GamePhase.Explore)
                return;

            gm.AcceptQuest();
            gm.CompleteExploration();

            Debug.Log(
                "[ManualTester] F1：進入第二關 Hunting"
            );
        }

        private void PrintStatus()
        {
            GameManager gm = GameManager.Instance;

            if (gm == null)
                return;

            Debug.Log(
                "[ManualTester] Phase: " + gm.Phase +
                " | Kills: " + gm.Kills +
                " | Gems: " + gm.Gems +
                " | GemsCollectedTotal: " +
                gm.GemsCollectedTotal +
                " | TimeLeft: " +
                gm.TimeLeft.ToString("0.0") +
                " | SpecialGunUnlocked: " +
                gm.SpecialGunUnlocked
            );
        }

        private void CompleteHuntingTest()
        {
            GameManager gm = GameManager.Instance;

            if (gm == null)
                return;

            if (gm.Phase != GamePhase.Hunting)
            {
                Debug.LogWarning(
                    "[ManualTester] 請先進入 Hunting"
                );
                return;
            }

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

            Debug.Log(
                "[ManualTester] F3：已模擬完成狩獵條件"
            );

            PrintStatus();
        }
    }
}
