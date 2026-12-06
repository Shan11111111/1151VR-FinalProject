
using UnityEngine;
using TMPro;

namespace ForestAdventure
{
    public class AmmoCountUI : MonoBehaviour
    {
        public PlayerCombat playerCombat;
        public TMP_Text ammoCountText;

        private void Awake()
        {
            if (playerCombat == null)
            {
                playerCombat =
                    FindFirstObjectByType<PlayerCombat>();
            }
        }

        private void Update()
        {
            if (playerCombat == null || ammoCountText == null)
                return;

            if (!playerCombat.hasGun)
            {
                ammoCountText.text = "尚未取得槍枝";
                return;
            }

            if (!playerCombat.gunEquipped)
            {
                ammoCountText.text = "目前使用：拳頭";
                return;
            }

            ammoCountText.text =
                "彈匣：" + playerCombat.magazine +
                " / " + playerCombat.magazineSize +
                "\n備用子彈：" + playerCombat.reserveAmmo;
        }
    }
}
