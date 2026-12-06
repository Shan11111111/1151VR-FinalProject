
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

namespace ForestAdventure
{
    public enum CrosshairMode
    {
        Full,
        Simple,
        Off
    }

    public class AimFeedbackUI : MonoBehaviour
    {
        [Header("References")]
        public Camera aimCamera;
        public PlayerCombat combat;

        [Header("VR UI")]
        public bool vrMode = true;
        public TMP_Text vrInteractionText;

        [Header("Attack Result UI (HUDPanel)")]
        public TMP_Text attackFeedbackText;
        [Min(0.1f)] public float attackFeedbackSeconds = 1.2f;
        private float attackFeedbackHideAt;

        [Header("Detection")]
        public float senseRange = 80f;
        public float pickupRange = 3f;
        public float interactRange = 3f;

        [Header("Crosshair Settings")]
        public CrosshairMode crosshairMode =
            CrosshairMode.Full;

        public bool showDistance = true;

        [Header("Keyboard Shortcut")]
        public Key toggleCrosshairKey = Key.C;

        [Header("Gamepad Shortcut")]
        public bool enableGamepadShortcut = true;

        [Header("Visibility")]
        public bool showWhenPaused = false;

        private string statusText = "";
        private Color statusColor = Color.white;

        private string actionText = "";
        private float actionTimer = 0f;

        private AimState currentAimState = AimState.None;

        private enum AimState
        {
            None,
            EnemyInRange,
            EnemyTooFar,
            InteractionInRange,
            InteractionTooFar
        }

        private void Reset()
        {
            combat = GetComponent<PlayerCombat>();

            if (aimCamera == null)
                aimCamera = GetComponentInChildren<Camera>();
        }

        private void Awake()
        {
            if (combat == null)
                combat = GetComponent<PlayerCombat>();

            if (aimCamera == null)
                aimCamera = GetComponentInChildren<Camera>();
        }

        private void OnEnable()
        {
            if (combat == null)
                combat = GetComponent<PlayerCombat>();
            if (combat != null)
                combat.AttackFeedback += ShowAttackFeedback;
        }

        private void ShowAttackFeedback(string message)
        {
            if (attackFeedbackText == null)
                return;
            attackFeedbackText.text = message;
            attackFeedbackText.enabled = true;
            attackFeedbackText.gameObject.SetActive(true);
            attackFeedbackHideAt = Time.unscaledTime + attackFeedbackSeconds;
        }

        private void Start()
        {
            if (attackFeedbackText != null)
                attackFeedbackText.gameObject.SetActive(false);
            ClearStatus();
            UpdateVRText();
        }

        private void OnDisable()
        {
            if (combat != null)
                combat.AttackFeedback -= ShowAttackFeedback;
            if (attackFeedbackText != null)
                attackFeedbackText.gameObject.SetActive(false);
            if (vrInteractionText != null)
                vrInteractionText.enabled = false;
        }

        private void Update()
        {
            if (attackFeedbackText != null &&
                attackFeedbackText.gameObject.activeSelf &&
                Time.unscaledTime >= attackFeedbackHideAt)
            {
                attackFeedbackText.gameObject.SetActive(false);
            }

            if (Time.timeScale <= 0f)
            {
                if (!showWhenPaused)
                {
                    ClearStatus();
                    UpdateVRText();
                }

                return;
            }

            bool keyboardToggle = false;
            bool gamepadToggle = false;

            // C：切換準心模式
            if (Keyboard.current != null &&
                toggleCrosshairKey != Key.None)
            {
                keyboardToggle =
                    Keyboard.current[toggleCrosshairKey]
                        .wasPressedThisFrame;
            }

            // P201BK L3：切換準心模式
            if (enableGamepadShortcut &&
                Gamepad.current != null)
            {
                gamepadToggle =
                    Gamepad.current.leftStickButton
                        .wasPressedThisFrame;
            }

            if (keyboardToggle || gamepadToggle)
            {
                int nextMode =
                    ((int)crosshairMode + 1) % 3;

                SetCrosshairMode(nextMode);
            }

            UpdateAimState();
            // 攻擊提示由 PlayerCombat 真正的攻擊結果推送。

            if (actionTimer > 0f)
            {
                actionTimer -= Time.deltaTime;

                if (actionTimer <= 0f)
                {
                    actionText = "";
                    actionTimer = 0f;
                }
            }

            UpdateVRText();
        }

        private void ClearStatus()
        {
            currentAimState = AimState.None;
            statusText = "";
            statusColor = Color.white;
            actionText = "";
            actionTimer = 0f;
        }

        // 更新玩家目前注視的目標
        private void UpdateAimState()
        {
            currentAimState = AimState.None;
            statusText = "";
            statusColor = Color.white;

            if (aimCamera == null || combat == null)
                return;

            PlayerController movement =
                GetComponent<PlayerController>();

            // 開始選單或暫停期間不顯示互動提示
            if (movement != null && movement.Locked)
                return;

            // 1. 優先偵測可互動目標
            // 與 PlayerCombat 共用相同射線規則
            float hintRange = Mathf.Max(
                combat.interactionHintRange,
                combat.interactRange
            );

            if (combat.TryGetInteractionTarget(
                out Component target,
                out float distance,
                hintRange))
            {
                ShowInteractionTarget(target, distance);
                return;
            }

            // 2. 偵測可攻擊敵人
            Ray ray = new Ray(
                aimCamera.transform.position,
                aimCamera.transform.forward
            );

            if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                senseRange,
                ~0,
                QueryTriggerInteraction.Ignore))
            {
                return;
            }

            // 一般動物或 Boss
            EnemyHealth enemy =
                hit.collider.GetComponentInParent<EnemyHealth>();

            if (enemy == null)
                return;

            float attackRange = GetCurrentAttackRange();

            // Boss 需要特殊槍
            BossController boss =
                enemy.GetComponent<BossController>();

            if (boss != null &&
                !combat.specialGunEquipped)
            {
                currentAimState = AimState.EnemyTooFar;
                statusText =
                    "熊王\n需要特殊武器才能造成傷害";

                statusColor = Color.yellow;
                return;
            }

            if (hit.distance <= attackRange)
            {
                currentAimState = AimState.EnemyInRange;

                statusText = showDistance
                    ? $"R2 攻擊\n距離 {hit.distance:0.0} m"
                    : "R2 攻擊";

                statusColor = Color.green;
            }
            else
            {
                currentAimState = AimState.EnemyTooFar;

                statusText = showDistance
                    ? $"目標太遠\n距離 {hit.distance:0.0} m"
                    : "目標太遠";

                statusColor = Color.yellow;
            }
        }

        // NPC、道具、祭壇及傳送門
        private void ShowInteractionTarget(
            Component target,
            float distance)
        {
            string objectName = "";
            string action = "";

            if (target is ForestGuardianNPC)
            {
                objectName = "森林守護者";
                action = "對話";
            }
            else if (target is PickupItem pickup)
            {
                objectName = pickup.kind.ToString();
                action = "拾取";
            }
            else if (target is WeaponUnlockAltar)
            {
                objectName = "武器解鎖祭壇";
                action = "使用";
            }
            else if (target is BossPortal)
            {
                objectName = "Boss 傳送門";
                action = "進入";
            }
            else
            {
                return;
            }

            bool inRange =
                distance <= combat.interactRange;

            if (inRange)
            {
                currentAimState =
                    AimState.InteractionInRange;

                statusText =
                    objectName + "\n按 × " + action;

                statusColor = Color.cyan;
            }
            else
            {
                currentAimState =
                    AimState.InteractionTooFar;

                statusText = showDistance
                    ? objectName +
                      $"\n請再靠近（{distance:0.0} m）"
                    : objectName + "\n請再靠近";

                statusColor = Color.yellow;
            }
        }

        private float GetCurrentAttackRange()
        {
            if (combat == null)
                return 0f;

            if (combat.hasGun && combat.gunEquipped)
                return combat.shootRange;

            return combat.meleeRange;
        }

        // 更新 Cardboard VR 專用提示文字
        private void UpdateVRText()
        {
            if (!vrMode || vrInteractionText == null)
                return;

            bool canDisplay =
                crosshairMode != CrosshairMode.Off &&
                !string.IsNullOrEmpty(statusText);

            vrInteractionText.enabled = canDisplay;

            if (!canDisplay)
                return;

            string displayText = statusText;

            if (actionTimer > 0f &&
                !string.IsNullOrEmpty(actionText))
            {
                displayText += "\n" + actionText;
            }

            vrInteractionText.text = displayText;
            vrInteractionText.color = statusColor;
        }

        // Full → Simple → Off → Full
        public void SetCrosshairMode(int mode)
        {
            if (mode < 0 || mode > 2)
                return;

            crosshairMode = (CrosshairMode)mode;

            Debug.Log(
                "[AimFeedbackUI] 準心模式：" +
                crosshairMode
            );

            UpdateVRText();
        }

        // 桌面版顯示準心
        // VR 模式改用 World Space TextMeshPro
        private void OnGUI()
        {
            if (vrMode)
                return;

            if (crosshairMode == CrosshairMode.Off)
                return;

            if (!showWhenPaused &&
                Time.timeScale <= 0f)
                return;

            if (combat != null && !combat.enabled)
                return;

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;

            Color oldColor = GUI.color;
            GUI.color = statusColor;

            if (crosshairMode == CrosshairMode.Full)
            {
                GUI.DrawTexture(
                    new Rect(cx - 1f, cy - 10f, 2f, 20f),
                    Texture2D.whiteTexture
                );

                GUI.DrawTexture(
                    new Rect(cx - 10f, cy - 1f, 20f, 2f),
                    Texture2D.whiteTexture
                );
            }
            else if (crosshairMode ==
                CrosshairMode.Simple)
            {
                GUI.DrawTexture(
                    new Rect(cx - 3f, cy - 3f, 6f, 6f),
                    Texture2D.whiteTexture
                );
            }

            GUI.color = oldColor;

            if (crosshairMode == CrosshairMode.Full &&
                !string.IsNullOrEmpty(statusText))
            {
                GUIStyle style =
                    new GUIStyle(GUI.skin.box);

                style.alignment =
                    TextAnchor.MiddleCenter;

                style.fontSize = 18;
                style.wordWrap = true;

                style.normal.textColor =
                    Color.white;

                float width = 340f;
                float height = 65f;

                Rect rect = new Rect(
                    (Screen.width - width) * 0.5f,
                    Screen.height * 0.72f,
                    width,
                    height
                );

                GUI.color = new Color(
                    1f, 1f, 1f, 0.9f
                );

                GUI.Box(rect, statusText, style);

                GUI.color = oldColor;
            }
        }
    }
}
