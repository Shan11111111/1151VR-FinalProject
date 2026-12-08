
using UnityEngine;

namespace ForestAdventure
{
    public enum PickupKind
    {
        Gem,
        Ammo,
        Gun
    }

    public class PickupItem : MonoBehaviour
    {
        public PickupKind kind;

        [Min(1)]
        public int amount = 1;

        public bool TryCollect(PlayerCombat player)
        {
            if (player == null)
                return false;

            switch (kind)
            {
                // =========================
                // 寶石拾取
                // =========================
                case PickupKind.Gem:

                    if (GameManager.Instance == null)
                        return false;

                    int before = GameManager.Instance.Gems;

                    GameManager.Instance.AddGems(amount);

                    int after = GameManager.Instance.Gems;

                    Debug.Log(
                        "[寶石拾取] Gems: " +
                        before + " → " + after +
                        " | Phase: " +
                        GameManager.Instance.Phase
                    );

                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.GemCollected();
                    }

                    break;

                // =========================
                // 子彈拾取
                // =========================
                case PickupKind.Ammo:

                    player.AddReserveAmmo(amount);

                    Debug.Log(
                        "[子彈拾取] 增加：" + amount
                    );

                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.AmmoCollected();
                    }

                    break;

                // =========================
                // 槍枝拾取
                // =========================
                case PickupKind.Gun:

                    player.EquipGun();

                    Debug.Log(
                        "[槍枝拾取] 已取得普通槍"
                    );

                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.GunCollected();
                    }

                    break;

                default:
                    return false;
            }

            Destroy(gameObject);

            return true;
        }
    }
}
