
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ForestAdventure
{
    public class BossHealthBarUI : MonoBehaviour
    {
        [Header("Boss Health UI")]
        public GameObject bossHealthPanel;
        public Slider bossHealthSlider;
        public TMP_Text bossHealthText;

        [Header("Settings")]
        public string bossDisplayName = "熊王 BOSS";
        public float searchInterval = 0.5f;

        private GameManager gm;
        private EnemyHealth bossHealth;
        private float nextSearchTime;

        private void Start()
        {
            gm = GameManager.Instance;

            if (bossHealthPanel != null)
                bossHealthPanel.SetActive(false);

            if (bossHealthSlider != null)
            {
                bossHealthSlider.interactable = false;
                bossHealthSlider.minValue = 0f;
                bossHealthSlider.wholeNumbers = true;
            }
        }

        private void Update()
        {
            if (gm == null)
                gm = GameManager.Instance;

            if (gm == null)
            {
                HideBossHealth();
                return;
            }

            // 只有第三關 Boss 戰才顯示
            if (gm.Phase != GamePhase.Boss)
            {
                HideBossHealth();
                bossHealth = null;
                return;
            }

            // 熊王可能在 Additive Scene 載入後才出現
            if (bossHealth == null)
            {
                if (Time.unscaledTime < nextSearchTime)
                    return;

                nextSearchTime =
                    Time.unscaledTime + searchInterval;

                FindBossHealth();
            }

            if (bossHealth == null)
            {
                HideBossHealth();
                return;
            }

            // 熊王死亡時隱藏血條
            if (bossHealth.IsDead)
            {
                HideBossHealth();
                return;
            }

            UpdateHealthDisplay();

            if (bossHealthPanel != null &&
                !bossHealthPanel.activeSelf)
            {
                bossHealthPanel.SetActive(true);
            }
        }

        private void FindBossHealth()
        {
            BossController boss =
                FindFirstObjectByType<BossController>();

            if (boss == null)
                return;

            bossHealth =
                boss.GetComponent<EnemyHealth>();

            if (bossHealth != null)
            {
                Debug.Log(
                    "[BossHealthBar] 已找到熊王：" +
                    boss.name
                );

                UpdateHealthDisplay();
            }
        }

        private void UpdateHealthDisplay()
        {
            if (bossHealth == null)
                return;

            int maxHP =
                Mathf.Max(1, bossHealth.maxHealth);

            int currentHP =
                Mathf.Clamp(
                    bossHealth.CurrentHealth,
                    0,
                    maxHP
                );

            if (bossHealthSlider != null)
            {
                bossHealthSlider.minValue = 0;
                bossHealthSlider.maxValue = maxHP;
                bossHealthSlider.value = currentHP;
            }

            if (bossHealthText != null)
            {
                string display =
                    bossDisplayName + "  " +
                    currentHP + " / " +
                    maxHP + " HP";

                if (bossHealthText.text != display)
                    bossHealthText.text = display;
            }
        }

        private void HideBossHealth()
        {
            if (bossHealthPanel != null &&
                bossHealthPanel.activeSelf)
            {
                bossHealthPanel.SetActive(false);
            }
        }
    }
}
