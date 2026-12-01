
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

namespace ForestAdventure
{
    public class AmmoWarningUI : MonoBehaviour
    {
        [Header("References")]
        public PlayerCombat playerCombat;
        public GameObject warningPanel;
        public TMP_Text warningText;

        [Header("Settings")]
        public float displaySeconds = 2.5f;

        private float hideTime;

        private void Start()
        {
            if (playerCombat == null)
            {
                playerCombat =
                    FindFirstObjectByType<PlayerCombat>();
            }

            if (warningPanel != null)
                warningPanel.SetActive(false);
        }

        private void Update()
        {
            if (warningPanel != null &&
                warningPanel.activeSelf &&
                Time.unscaledTime >= hideTime)
            {
                warningPanel.SetActive(false);
            }

            if (playerCombat == null ||
                !playerCombat.enabled ||
                !playerCombat.hasGun ||
                !playerCombat.gunEquipped ||
                Time.timeScale <= 0f)
            {
                return;
            }

            bool shootPressed = false;

            // 電腦 Space
            if (Keyboard.current != null)
            {
                shootPressed =
                    Keyboard.current.spaceKey.wasPressedThisFrame;
            }

            // P201BK 手把 R2
            if (Gamepad.current != null)
            {
                shootPressed |=
                    Gamepad.current.rightTrigger.wasPressedThisFrame;
            }

            if (!shootPressed)
                return;

            // 彈匣仍有子彈，不顯示警告
            if (playerCombat.magazine > 0)
                return;

            // 彈匣空了，但還有備用子彈
            if (playerCombat.reserveAmmo > 0)
            {
                ShowWarning(
                    "彈匣已空！\n請重新裝填子彈");
            }
            else
            {
                // 彈匣及備用彈藥都耗盡
                ShowWarning(
                    "子彈已耗盡！\n請前往森林蒐集子彈");
            }
        }

        private void ShowWarning(string message)
        {
            if (warningText != null)
                warningText.text = message;

            if (warningPanel != null)
                warningPanel.SetActive(true);

            hideTime =
                Time.unscaledTime + displaySeconds;
        }
    }
}
