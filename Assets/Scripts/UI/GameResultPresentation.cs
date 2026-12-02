
using System.Collections;
using TMPro;
using UnityEngine;

namespace ForestAdventure
{
    public class GameResultPresentation : MonoBehaviour
    {
        [Header("Existing Result Panel")]
        public GameObject resultPanel;
        public TMP_Text resultTitle;
        public TMP_Text resultReason;

        [Header("Boss Defeat Effect")]
        public GameObject bossCaughtPanel;
        public float bossCaughtSeconds = 1.2f;

        [Header("Stage Clear Notice")]
        public GameObject stageNoticePanel;
        public TMP_Text stageNoticeTitle;
        public TMP_Text stageNoticeText;
        public float stageNoticeSeconds = 3f;

        private GameManager gm;
        private LevelSceneManager sceneManager;

        private bool showingBossEffect;
        private bool allowResult;
        private bool pendingExploreClear;

        private Coroutine bossRoutine;
        private Coroutine noticeRoutine;

        private void Start()
        {
            gm = GameManager.Instance;

            sceneManager =
                FindFirstObjectByType<LevelSceneManager>();

            if (bossCaughtPanel != null)
                bossCaughtPanel.SetActive(false);

            if (stageNoticePanel != null)
                stageNoticePanel.SetActive(false);

            if (gm != null)
            {
                gm.PlayerEaten += OnPlayerEaten;
                gm.PhaseChanged += OnPhaseChanged;
            }

            if (sceneManager != null)
                sceneManager.LevelReady += OnLevelReady;
        }

        private void OnDestroy()
        {
            if (gm != null)
            {
                gm.PlayerEaten -= OnPlayerEaten;
                gm.PhaseChanged -= OnPhaseChanged;
            }

            if (sceneManager != null)
                sceneManager.LevelReady -= OnLevelReady;
        }

        private void LateUpdate()
        {
            if (gm == null)
                return;

            // 持續更新文字，避免原本 UI 腳本覆寫
            if (gm.Phase == GamePhase.Won ||
                gm.Phase == GamePhase.Lost)
            {
                UpdateResultText();
            }

            // 熊王受擊演出期間，暫時不顯示結算
            if (showingBossEffect &&
                !allowResult &&
                resultPanel != null &&
                resultPanel.activeSelf)
            {
                resultPanel.SetActive(false);
            }
        }

        private void OnPlayerEaten()
        {
            if (bossRoutine != null)
                StopCoroutine(bossRoutine);

            bossRoutine =
                StartCoroutine(ShowBossCaughtEffect());
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Hunting)
            {
                // 進入第二關代表第一關成功
                pendingExploreClear = true;
            }
            else if (phase == GamePhase.Boss)
            {
                // 第二關已有特殊槍解鎖通知
                pendingExploreClear = false;
                CloseStageNotice();
            }
            else if (phase == GamePhase.Won ||
                     phase == GamePhase.Lost)
            {
                pendingExploreClear = false;
                CloseStageNotice();

                UpdateResultText();
            }
            else if (phase == GamePhase.Explore)
            {
                pendingExploreClear = false;
                CloseStageNotice();
            }

            if (phase != GamePhase.Lost)
            {
                showingBossEffect = false;
                allowResult = false;

                if (bossRoutine != null)
                {
                    StopCoroutine(bossRoutine);
                    bossRoutine = null;
                }

                if (bossCaughtPanel != null)
                    bossCaughtPanel.SetActive(false);
            }
        }

        private void OnLevelReady(GamePhase phase)
        {
            // 等第二關載入完，再顯示第一關成功提示
            if (phase == GamePhase.Hunting &&
                pendingExploreClear)
            {
                pendingExploreClear = false;

                ShowStageNotice(
                    "第一關完成",
                    "你已完成森林探索，" +
                    "準備進入第二關森林狩獵。"
                );
            }
        }

        private IEnumerator ShowBossCaughtEffect()
        {
            showingBossEffect = true;
            allowResult = false;

            if (resultPanel != null)
                resultPanel.SetActive(false);

            if (bossCaughtPanel != null)
            {
                bossCaughtPanel.SetActive(true);
                bossCaughtPanel.transform.SetAsLastSibling();
            }

            // 遊戲結束可能 Time.timeScale = 0
            // 因此使用真實時間等待
            yield return new WaitForSecondsRealtime(
                bossCaughtSeconds
            );

            if (bossCaughtPanel != null)
                bossCaughtPanel.SetActive(false);

            showingBossEffect = false;
            allowResult = true;

            if (gm != null &&
                gm.Phase == GamePhase.Lost &&
                gm.LastFailReason == FailReason.BossCaught)
            {
                UpdateResultText();

                if (resultPanel != null)
                    resultPanel.SetActive(true);
            }

            bossRoutine = null;
        }

        private void UpdateResultText()
        {
            if (gm == null)
                return;

            string title = "";
            string reason = "";

            if (gm.Phase == GamePhase.Won)
            {
                title = "森林冒險成功";

                reason =
                    "恭喜擊敗熊王！\n" +
                    "你已完成森林冒險的所有挑戰。";
            }
            else if (gm.Phase == GamePhase.Lost)
            {
                if (gm.LastPlayablePhase ==
                    GamePhase.Explore)
                {
                    title = "第一關失敗";

                    reason =
                        "探索時間已結束。\n" +
                        "你未能在限制時間內" +
                        "完成森林探索。";
                }
                else if (gm.LastPlayablePhase ==
                         GamePhase.Hunting)
                {
                    title = "第二關失敗";

                    reason =
                        "狩獵時間已結束。\n" +
                        "未能完成動物擊殺及寶石收集目標。";
                }
                else if (gm.LastPlayablePhase ==
                         GamePhase.Boss)
                {
                    title = "第三關失敗";

                    if (gm.LastFailReason ==
                        FailReason.BossCaught)
                    {
                        reason =
                            "你被熊王撲倒了！\n" +
                            "請保持安全距離，" +
                            "使用特殊槍枝迎戰熊王。";
                    }
                    else
                    {
                        reason =
                            "Boss 挑戰時間已結束。\n" +
                            "你未能在限制時間內擊敗熊王。";
                    }
                }
            }

            if (resultTitle != null &&
                resultTitle.text != title)
            {
                resultTitle.text = title;
            }

            if (resultReason != null &&
                resultReason.text != reason)
            {
                resultReason.text = reason;
            }
        }

        private void ShowStageNotice(
            string title,
            string message)
        {
            if (stageNoticePanel == null)
                return;

            if (noticeRoutine != null)
                StopCoroutine(noticeRoutine);

            if (stageNoticeTitle != null)
                stageNoticeTitle.text = title;

            if (stageNoticeText != null)
                stageNoticeText.text = message;

            stageNoticePanel.SetActive(true);
            stageNoticePanel.transform.SetAsLastSibling();

            noticeRoutine =
                StartCoroutine(HideStageNoticeAfterDelay());
        }

        private IEnumerator HideStageNoticeAfterDelay()
        {
            yield return new WaitForSecondsRealtime(
                stageNoticeSeconds
            );

            if (stageNoticePanel != null)
                stageNoticePanel.SetActive(false);

            noticeRoutine = null;
        }

        public void CloseStageNotice()
        {
            if (noticeRoutine != null)
            {
                StopCoroutine(noticeRoutine);
                noticeRoutine = null;
            }

            if (stageNoticePanel != null)
                stageNoticePanel.SetActive(false);
        }
    }
}
