
using UnityEngine;

namespace ForestAdventure
{
    public class Level1ExitPortal : MonoBehaviour
    {
        private bool entered = false;

        private void OnTriggerEnter(Collider other)
        {
            if (entered)
                return;

            // 確認進入傳送門的是玩家
            PlayerController player =
                other.GetComponentInParent<PlayerController>();

            if (player == null)
                return;

            GameManager gm = GameManager.Instance;

            if (gm == null)
                return;

            // 只有第一關能使用這個傳送門
            if (gm.Phase != GamePhase.Explore)
                return;

            // 尚未與 NPC 完成對話
            if (!gm.QuestAccepted)
            {
                Debug.Log(
                    "[Portal] 請先完成森林守護者的任務說明");
                return;
            }

            entered = true;

            Debug.Log(
                "[Portal] 第一關完成，準備傳送至 Level 2");

            // 交給原本的 GameManager 處理
            gm.CompleteExploration();
        }
    }
}
