
using UnityEngine;

namespace ForestAdventure
{
    public class WeaponVisualController : MonoBehaviour
    {
        [Header("References")]
        public PlayerCombat playerCombat;

        [Header("Weapon Models")]
        public GameObject fistModel;
        public GameObject gunModel;

        private void Start()
        {
            if (playerCombat == null)
            {
                playerCombat =
                    GetComponent<PlayerCombat>();
            }

            UpdateWeaponVisual();
        }

        private void Update()
        {
            UpdateWeaponVisual();
        }

        private void UpdateWeaponVisual()
        {
            if (playerCombat == null)
                return;

            bool showGun =
                playerCombat.hasGun &&
                playerCombat.gunEquipped;

            if (fistModel != null &&
                fistModel.activeSelf == showGun)
            {
                fistModel.SetActive(!showGun);
            }

            if (gunModel != null &&
                gunModel.activeSelf != showGun)
            {
                gunModel.SetActive(showGun);
            }
        }
    }
}
