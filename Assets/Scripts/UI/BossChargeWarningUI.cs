
using TMPro;
using UnityEngine;

namespace ForestAdventure
{
    public class BossChargeWarningUI : MonoBehaviour
    {
        [Header("UI")]
        public TMP_Text warningText;

        [Header("Boss")]
        public BossController boss;

        private void Start()
        {
            if (warningText != null)
                warningText.enabled = false;
        }

        private void Update()
        {
            if (warningText == null)
                return;

            GameManager gm = GameManager.Instance;

            if (gm == null ||
                gm.Phase != GamePhase.Boss)
            {
                warningText.enabled = false;
                boss = null;
                return;
            }

            // 第三關是 Additive 載入，
            // 因此不能只在 Start 尋找熊王
            if (boss == null)
            {
                boss =
                    FindFirstObjectByType<BossController>();
            }

            if (boss == null)
            {
                warningText.enabled = false;
                return;
            }

            if (boss.State == BossState.Prepare)
            {
                warningText.enabled = true;

                warningText.text =
                    "熊王正在蓄力！\n" +
                    "即將衝撞，請向左右閃避！\n" +
                    boss.PrepareTimeLeft.ToString("0.0") +
                    " 秒";
            }
            else if (boss.State == BossState.Charge)
            {
                warningText.enabled = true;
                warningText.text =
                    "熊王衝撞中！快閃開！";
            }
            else
            {
                warningText.enabled = false;
            }
        }
    }
}
