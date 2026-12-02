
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
        public GameObject specialGunModel;

        private void Start()
        {
            if (playerCombat == null)
            {
                playerCombat =
                    GetComponent<PlayerCombat>();
            }

            if (playerCombat == null)
            {
                playerCombat =
                    GetComponentInParent<PlayerCombat>();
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

            // 優先判斷是否裝備特殊槍
            bool showSpecialGun =
                playerCombat.specialGunUnlocked &&
                playerCombat.specialGunEquipped;

            // 裝備普通槍時，才顯示普通槍模型
            bool showGun =
                playerCombat.hasGun &&
                playerCombat.gunEquipped &&
                !showSpecialGun;

            // 沒有裝備任何槍枝時顯示拳頭
            bool showFist =
                !showGun && !showSpecialGun;

            if (fistModel != null &&
                fistModel.activeSelf != showFist)
            {
                fistModel.SetActive(showFist);
            }

            if (gunModel != null &&
                gunModel.activeSelf != showGun)
            {
                gunModel.SetActive(showGun);
            }

            if (specialGunModel != null &&
                specialGunModel.activeSelf != showSpecialGun)
            {
                specialGunModel.SetActive(showSpecialGun);
            }
        }
    }
}
