
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ForestAdventure
{
    public class AnimalHealthBar : MonoBehaviour
    {
        [Header("References")]
        public EnemyHealth health;
        public Slider healthSlider;
        public TMP_Text healthText;

        [Header("Display Settings")]
        public float visibleDistance = 15f;
        public float displaySeconds = 3f;

        private Canvas barCanvas;
        private Camera playerCamera;

        private float previousHealth;
        private float showTimer;
        private bool initialized;

        private void Awake()
        {
            barCanvas = GetComponent<Canvas>();

            if (health == null)
                health = GetComponentInParent<EnemyHealth>();

            if (healthSlider == null)
                healthSlider = GetComponentInChildren<Slider>(true);

            if (healthText == null)
                healthText = GetComponentInChildren<TMP_Text>(true);
        }

        private void Start()
        {
            FindPlayerCamera();

            if (health != null)
            {
                previousHealth = health.CurrentHealth;
                initialized = true;
            }

            UpdateHealthBar();

            if (barCanvas != null)
                barCanvas.enabled = false;
        }

        private void Update()
        {
            if (health == null)
                return;

            float currentHealth = health.CurrentHealth;

            if (!initialized)
            {
                previousHealth = currentHealth;
                initialized = true;
            }

            // 偵測是否受到攻擊
            if (currentHealth < previousHealth)
            {
                showTimer = displaySeconds;
                UpdateHealthBar();
            }
            else if (currentHealth != previousHealth)
            {
                UpdateHealthBar();
            }

            previousHealth = currentHealth;

            if (health.IsDead)
            {
                showTimer = 0f;

                if (barCanvas != null)
                    barCanvas.enabled = false;

                return;
            }

            if (showTimer > 0f)
                showTimer -= Time.deltaTime;
        }

        private void LateUpdate()
        {
            if (barCanvas == null || health == null)
                return;

            if (playerCamera == null)
                FindPlayerCamera();

            if (playerCamera == null)
            {
                barCanvas.enabled = false;
                return;
            }

            // 血條與攝影機平行，始終正面朝向玩家
            transform.rotation = playerCamera.transform.rotation;

            float distance = Vector3.Distance(
                transform.position,
                playerCamera.transform.position
            );

            bool shouldShow =
                !health.IsDead &&
                showTimer > 0f &&
                distance <= visibleDistance;

            barCanvas.enabled = shouldShow;
        }

        private void FindPlayerCamera()
        {
            PlayerController player =
                FindFirstObjectByType<PlayerController>();

            if (player != null && player.playerCamera != null)
            {
                playerCamera = player.playerCamera;
                return;
            }

            playerCamera = Camera.main;
        }

        private void UpdateHealthBar()
        {
            if (health == null)
                return;

            float maxHP = Mathf.Max(1f, health.maxHealth);
            float currentHP = Mathf.Clamp(
                health.CurrentHealth,
                0f,
                maxHP
            );

            if (healthSlider != null)
            {
                healthSlider.minValue = 0f;
                healthSlider.maxValue = maxHP;
                healthSlider.value = currentHP;
            }

            if (healthText != null)
            {
                healthText.text =
                    Mathf.CeilToInt(currentHP) +
                    " / " +
                    Mathf.CeilToInt(maxHP) +
                    " HP";
            }
        }
    }
}
