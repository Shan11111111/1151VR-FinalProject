using UnityEngine;

namespace ForestAdventure
{
    // Attach to the PortalTrigger child, which has a BoxCollider marked Is Trigger.
    public class Level2BossExitPortal : MonoBehaviour
    {
        [Header("Portal References")]
        public GameObject portalVisual;
        public Collider portalTrigger;

        private bool opened;
        private bool entered;

        private void Awake()
        {
            if (portalTrigger == null)
                portalTrigger = GetComponent<Collider>();
        }

        private void Start()
        {
            // Keep this script and GameObject active so Update can detect unlocking.
            SetPortalOpen(GameManager.Instance != null &&
                          GameManager.Instance.BossPortalActive);
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;
            bool shouldOpen = gm != null && gm.BossPortalActive;

            if (shouldOpen != opened)
                SetPortalOpen(shouldOpen);
        }

        private void SetPortalOpen(bool value)
        {
            opened = value;
            if (!value) entered = false;

            if (portalVisual != null)
                portalVisual.SetActive(value);

            if (portalTrigger != null)
                portalTrigger.enabled = value;

            if (value)
                Debug.Log("[Level2] Boss portal unlocked. Enter to load Level 3.");
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!opened || entered) return;

            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.BossPortalActive) return;

            // EnterBossPortal raises PhaseChanged; LevelSceneManager loads Level 3.
            if (gm.EnterBossPortal())
            {
                entered = true;
                Debug.Log("[Level2] Entered Boss portal; loading Level 3.");
            }
        }
    }
}
