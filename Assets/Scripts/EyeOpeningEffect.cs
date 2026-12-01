
using System.Collections;
using UnityEngine;

namespace ForestAdventure
{
    public class EyeOpeningEffect : MonoBehaviour
    {
        [Header("UI References")]
        public GameObject eyeOpeningPanel;
        public RectTransform topEyelid;
        public RectTransform bottomEyelid;

        [Header("Animation Settings")]
        [Min(0.1f)]
        public float openingDuration = 1.8f;

        // 先完全閉眼，避免載入畫面切換時閃出場景
        public void PrepareClosed()
        {
            if (eyeOpeningPanel == null ||
                topEyelid == null ||
                bottomEyelid == null)
            {
                Debug.LogWarning(
                    "[EyeOpening] 眼皮 UI 尚未設定完成");
                return;
            }

            eyeOpeningPanel.SetActive(true);

            // 確保顯示在其他 UI 上方
            eyeOpeningPanel.transform.SetAsLastSibling();

            SetEyeOpenness(0f);
        }

        // 由 OpeningSequenceController 呼叫
        public IEnumerator OpenEyes()
        {
            if (eyeOpeningPanel == null ||
                topEyelid == null ||
                bottomEyelid == null)
            {
                yield break;
            }

            PrepareClosed();

            float elapsed = 0f;

            while (elapsed < openingDuration)
            {
                elapsed += Time.unscaledDeltaTime;

                float progress = Mathf.Clamp01(
                    elapsed / openingDuration);

                // 平滑的睜眼速度
                float smooth = Mathf.SmoothStep(
                    0f, 1f, progress);

                SetEyeOpenness(smooth);

                yield return null;
            }

            SetEyeOpenness(1f);

            eyeOpeningPanel.SetActive(false);

            Debug.Log("[EyeOpening] 玩家已睜開眼睛");
        }

        private void SetEyeOpenness(float openness)
        {
            float remaining = 1f - openness;

            // 上眼皮往上收、下眼皮往下收
            // 需要上眼皮 Pivot Y=1、下眼皮 Pivot Y=0
            topEyelid.localScale = new Vector3(
                1f, remaining, 1f);

            bottomEyelid.localScale = new Vector3(
                1f, remaining, 1f);
        }
    }
}
