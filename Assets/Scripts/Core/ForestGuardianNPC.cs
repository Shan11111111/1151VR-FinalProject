
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ForestAdventure
{
    public class ForestGuardianNPC : MonoBehaviour
    {
        [Header("Dialogue")]
        [TextArea(2, 4)]
        public string[] dialogueLines =
        {
            "你終於醒來了。歡迎來到這片森林。",
            "沿路探索並留意地上的槍枝與子彈。沒有槍也能使用拳頭。",
            "走到前方的傳送門，開始第二關的狩獵挑戰。"
        };

        [Header("NPC Settings")]
        public string speakerName = "森林守護者";

        private ForestDialogueUI dialogueUI;
        private bool talking;
        private int index;
        private int lastAdvanceFrame = -1;

        public bool IsTalking => talking;

        private void Start()
        {
            dialogueUI =
                FindFirstObjectByType<ForestDialogueUI>();
        }

        public void Interact()
        {
            GameManager gm = GameManager.Instance;

            if (gm == null ||
                gm.Phase != GamePhase.Explore ||
                gm.QuestAccepted)
            {
                return;
            }

            // 避免同一影格的輸入重複跳句
            if (lastAdvanceFrame == Time.frameCount)
                return;

            if (!talking)
            {
                StartDialogue();
            }
            else
            {
                NextLine();
            }
        }

        private void StartDialogue()
        {
            if (dialogueLines == null ||
                dialogueLines.Length == 0)
            {
                return;
            }

            if (dialogueUI == null)
            {
                dialogueUI =
                    FindFirstObjectByType<ForestDialogueUI>();
            }

            if (dialogueUI == null)
            {
                Debug.LogWarning(
                    "[NPC] 找不到 ForestDialogueUI");
                return;
            }

            talking = true;
            index = 0;
            lastAdvanceFrame = Time.frameCount;

            ShowCurrentLine();
        }

        private void Update()
        {
            if (!talking)
                return;

            bool next = false;

#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                next =
                    Keyboard.current.eKey.wasPressedThisFrame ||
                    Keyboard.current.enterKey.wasPressedThisFrame;
            }

            if (Gamepad.current != null)
            {
                next |=
                    Gamepad.current.buttonSouth.wasPressedThisFrame;
            }
#else
            next =
                Input.GetKeyDown(KeyCode.E) ||
                Input.GetKeyDown(KeyCode.Return);
#endif

            if (next)
                NextLine();
        }

        public void NextLine()
        {
            if (!talking)
                return;

            if (lastAdvanceFrame == Time.frameCount)
                return;

            lastAdvanceFrame = Time.frameCount;
            index++;

            if (index >= dialogueLines.Length)
            {
                FinishDialogue();
                return;
            }

            ShowCurrentLine();
        }

        private void ShowCurrentLine()
        {
            if (dialogueUI != null)
            {
                dialogueUI.Show(
                    speakerName,
                    dialogueLines[index]
                );
            }
        }

        private void FinishDialogue()
        {
            talking = false;

            if (dialogueUI != null)
                dialogueUI.Hide();

            GameManager gm = GameManager.Instance;

            if (gm != null && !gm.QuestAccepted)
            {
                gm.AcceptQuest();
                Debug.Log("[NPC] 對話完成，已接受任務");
            }
        }

        private void OnDisable()
        {
            if (talking && dialogueUI != null)
                dialogueUI.Hide();

            talking = false;
        }
    }
}
