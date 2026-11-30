
using UnityEngine;
using TMPro;

namespace ForestAdventure
{
    public class ForestDialogueUI : MonoBehaviour
    {
        [Header("Dialogue UI")]
        public GameObject dialoguePanel;
        public TMP_Text speakerText;
        public TMP_Text dialogueText;
        public TMP_Text nextHintText;

        public void Show(string speaker, string content)
        {
            if (dialoguePanel == null)
                return;

            dialoguePanel.SetActive(true);

            if (speakerText != null)
                speakerText.text = speaker;

            if (dialogueText != null)
                dialogueText.text = content;

            if (nextHintText != null)
                nextHintText.text = "A / Enter 下一句";
        }

        public void Hide()
        {
            if (dialoguePanel != null)
                dialoguePanel.SetActive(false);
        }
    }
}
