
using UnityEngine;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ForestAdventure
{
    public class SpecialGunNoticeUI : MonoBehaviour
    {
        [Header("UI References")]
        public GameObject noticePanel;
        public Button closeButton;

        [Header("Notice Settings")]
        [Min(1f)]
        public float displaySeconds = 7f;

        private bool hasShown = false;
        private bool showing = false;
        private float remainingTime = 0f;

        private void Start()
        {
            // 遊戲開始時隱藏通知
            if (noticePanel != null)
                noticePanel.SetActive(false);

            // 註冊 X 按鈕
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseNotice);
        }

        private void OnDestroy()
        {
            // 避免重複註冊按鈕事件
            if (closeButton != null)
                closeButton.onClick.RemoveListener(CloseNotice);
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;

            if (gm == null)
                return;

            // 新的一局遊戲才允許再次顯示
            if (gm.Phase == GamePhase.Explore &&
                !gm.SpecialGunUnlocked)
            {
                hasShown = false;
            }

            // 第二關完成後，僅顯示一次
            if (!hasShown &&
                gm.Phase == GamePhase.Hunting &&
                gm.SpecialGunUnlocked)
            {
                ShowNotice();
            }

            if (!showing)
                return;

            bool closePressed = false;

#if ENABLE_INPUT_SYSTEM
            // 電腦：Esc
            if (Keyboard.current != null &&
                Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                closePressed = true;
            }

            // P201BK 手把：B / ○
            if (Gamepad.current != null &&
                Gamepad.current.buttonEast.wasPressedThisFrame)
            {
                closePressed = true;
            }
#else
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                closePressed = true;
            }
#endif

            // 玩家主動關閉
            if (closePressed)
            {
                CloseNotice();
                return;
            }

            // 倒數期間不受 Time.timeScale 影響
            remainingTime -= Time.unscaledDeltaTime;

            if (remainingTime <= 0f)
            {
                CloseNotice();
            }
        }

        private void ShowNotice()
        {
            hasShown = true;
            showing = true;
            remainingTime = displaySeconds;

            if (noticePanel != null)
                noticePanel.SetActive(true);

            Debug.Log(
                "[SpecialGun] 特殊槍已解鎖，顯示通知"
            );
        }

        public void CloseNotice()
        {
            showing = false;
            remainingTime = 0f;

            if (noticePanel != null)
                noticePanel.SetActive(false);

            Debug.Log(
                "[SpecialGun] 特殊槍通知已關閉"
            );
        }
    }
}
