using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestAdventure
{
    // Attach this to an always-active object in the persistent core scene (e.g. HUDPanel).
    public class QuestHUDController : MonoBehaviour
    {
        [Header("HUD Objects")]
        public GameObject questCard;
        public TMP_Text questTitle;
        public TMP_Text questDetails;
        public GameObject questToast;
        public TMP_Text toastText;

        [Header("Display")]
        [Min(0.5f)] public float toastSeconds = 2.2f;

        private GameManager gm;
        private PlayerCombat combat;
        private Coroutine toastRoutine;
        private bool previouslyAccepted;
        private bool awaitingNewScene;
        private bool lastGunState;

        private void OnEnable()
        {
            gm = GameManager.Instance;
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (gm != null)
            {
                gm.Changed += Refresh;
                gm.PhaseChanged += OnPhaseChanged;
                previouslyAccepted = gm.QuestAccepted;
            }
            if (questToast != null) questToast.SetActive(false);
            Refresh();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (gm != null)
            {
                gm.Changed -= Refresh;
                gm.PhaseChanged -= OnPhaseChanged;
            }
            if (toastRoutine != null) StopCoroutine(toastRoutine);
        }

        private void Update()
        {
            // The original PlayerCombat does not notify GameManager when a weapon/ammo changes.
            // Refresh these particular task rows without requiring changes to PlayerCombat.
            if (gm != null && gm.Phase == GamePhase.Explore && gm.QuestAccepted && !awaitingNewScene)
            {
                bool gun = combat != null && combat.hasGun;
                if (gun != lastGunState) Refresh();
            }
        }

        private void Refresh()
        {
            if (gm == null) gm = GameManager.Instance;
            if (gm == null) return;

            if (!previouslyAccepted && gm.QuestAccepted && gm.Phase == GamePhase.Explore)
                ShowToast("已接受任務｜森林探索與裝備蒐集");
            previouslyAccepted = gm.QuestAccepted;

            bool visible = !awaitingNewScene &&
                (gm.Phase == GamePhase.Explore && gm.QuestAccepted ||
                 gm.Phase == GamePhase.Hunting || gm.Phase == GamePhase.Boss);
            if (questCard != null) questCard.SetActive(visible);
            if (!visible) return;

            if (combat == null) combat = FindFirstObjectByType<PlayerCombat>();

            if (gm.Phase == GamePhase.Explore)
            {
                if (questTitle != null) questTitle.text = "第一關｜森林探索";
                if (questDetails != null)
                {
                    bool gun = combat != null && combat.hasGun;
                    lastGunState = gun;
                    // ReserveAmmo is only a rough indicator; inventory pickup tracking
                    // should be added later if starting ammo is nonzero.
                    questDetails.text = "✓ 與森林守護者對話\n" +
                                        (gun ? "✓" : "○") + " 拾取槍枝\n" +
                                        "○ 尋找子彈與裝備\n" +
                                        "○ 前往傳送門（木屋外）";
                }
            }
            else if (gm.Phase == GamePhase.Hunting)
            {
                if (questTitle != null) questTitle.text = "第二關｜森林狩獵";
                if (questDetails != null)
                    questDetails.text = "擊敗動物 " + gm.Kills + "/" + gm.requiredKills +
                        "\n收集寶石 " + gm.GemsCollectedTotal + "/" + gm.requiredCollectedGems +
                        "\n" + (gm.SpecialGunUnlocked ? "✓ 特殊槍枝已解鎖" : "○ 解鎖特殊槍枝") +
                        "\n○ 前往 Boss 傳送門";
            }
            else if (gm.Phase == GamePhase.Boss)
            {
                if (questTitle != null) questTitle.text = "第三關｜熊王決戰";
                if (questDetails != null) questDetails.text = "擊敗熊王\n使用特殊槍枝\n注意閃避衝撞";
            }
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Hunting || phase == GamePhase.Boss)
            {
                awaitingNewScene = true;
                if (questCard != null) questCard.SetActive(false);
                ShowToast(phase == GamePhase.Hunting ? "第一關完成｜前往森林狩獵" : "第二關完成｜熊王即將出現");
            }
            else if (phase == GamePhase.Won || phase == GamePhase.Lost)
            {
                awaitingNewScene = false;
                if (questCard != null) questCard.SetActive(false);
            }
            else if (phase == GamePhase.Explore)
            {
                awaitingNewScene = false;
                previouslyAccepted = gm != null && gm.QuestAccepted;
                Refresh();
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (gm == null || !awaitingNewScene) return;
            if ((gm.Phase == GamePhase.Hunting && scene.name == "Level 2") ||
                (gm.Phase == GamePhase.Boss && scene.name == "Level 3"))
            {
                awaitingNewScene = false;
                Refresh();
                ShowToast(gm.Phase == GamePhase.Hunting ? "新任務｜擊敗 30 隻動物並收集寶石" : "新任務｜擊敗熊王");
            }
        }

        private void ShowToast(string message)
        {
            if (questToast == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        private IEnumerator ToastRoutine(string message)
        {
            if (toastText != null) toastText.text = message;
            questToast.SetActive(true);
            yield return new WaitForSecondsRealtime(toastSeconds);
            questToast.SetActive(false);
            toastRoutine = null;
        }
    }
}
