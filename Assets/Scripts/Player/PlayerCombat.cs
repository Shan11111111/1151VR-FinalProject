
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ForestAdventure
{
    public class PlayerCombat : MonoBehaviour
    {
        [Header("References")]
        public Camera aimCamera;

        [Header("Weapon Settings")]
        public bool hasGun = false;
        public bool gunEquipped = false;

        public int magazineSize = 8;
        public int magazine = 8;
        public int reserveAmmo = 40;

        [Min(1)] public int gunDamage = 4;
        [Min(1)] public int punchDamage = 1;
        [Min(1)] public int specialGunDamage = 12;
        [Min(0)] public int specialUnlockAmmo = 80;

        public bool specialGunUnlocked;
        public bool specialGunEquipped;

        [Header("Attack Settings")]
        public float shootRange = 75f;
        public float meleeRange = 2.6f;
        public float attackCooldown = 0.35f;

        [Header("Interaction Settings")]
        [Min(0.5f)]
        public float interactRange = 4f;

        [Min(0f)]
        public float interactionHintRange = 8f;

        private float nextAttack;
        private PlayerController movement;

        public string ActiveWeaponName =>
            !hasGun || !gunEquipped
                ? "Fists"
                : specialGunEquipped
                    ? "Special Gun"
                    : "Basic Gun";

        private void Awake()
        {
            movement = GetComponent<PlayerController>();
        }

        private void Start()
        {
            if (aimCamera == null)
                aimCamera = GetComponentInChildren<Camera>();
        }

        private void Update()
        {
            if (movement != null && movement.Locked)
                return;

            GameManager gm = GameManager.Instance;

            if (gm == null ||
                (gm.Phase != GamePhase.Explore &&
                 gm.Phase != GamePhase.Hunting &&
                 gm.Phase != GamePhase.Boss))
                return;

            bool attack = false;
            bool interact = false;
            bool swap = false;
            bool reload = false;

#if ENABLE_INPUT_SYSTEM

            if (Mouse.current != null)
            {
                attack |= Mouse.current.leftButton
                    .wasPressedThisFrame;
            }

            if (Keyboard.current != null)
            {
                Keyboard keyboard = Keyboard.current;

                attack |= keyboard.spaceKey
                    .wasPressedThisFrame;

                interact |= keyboard.eKey
                    .wasPressedThisFrame;

                swap |= keyboard.qKey
                    .wasPressedThisFrame;

                reload |= keyboard.rKey
                    .wasPressedThisFrame;
            }

            if (Gamepad.current != null)
            {
                Gamepad pad = Gamepad.current;

                // R2：攻擊
                attack |= pad.rightTrigger
                    .wasPressedThisFrame;

                // ×：互動
                interact |= pad.buttonSouth
                    .wasPressedThisFrame;

                // △：切換武器
                swap |= pad.buttonNorth
                    .wasPressedThisFrame;

                // □：裝填
                reload |= pad.buttonWest
                    .wasPressedThisFrame;
            }

#else

            attack =
                Input.GetMouseButtonDown(0) ||
                Input.GetKeyDown(KeyCode.Space);

            interact = Input.GetKeyDown(KeyCode.E);
            swap = Input.GetKeyDown(KeyCode.Q);
            reload = Input.GetKeyDown(KeyCode.R);

#endif

            if (swap)
                SwitchWeapon();

            if (reload)
                Reload();

            if (interact)
                Interact();

            if (attack && Time.time >= nextAttack)
            {
                nextAttack = Time.time + attackCooldown;
                Attack();
            }
        }

        public void UnlockSpecialGun()
        {
            specialGunUnlocked = true;
            hasGun = true;
            gunEquipped = true;
            specialGunEquipped = true;
        }

        public void SwitchWeapon()
        {
            if (!hasGun)
                return;

            if (!specialGunUnlocked)
            {
                gunEquipped = !gunEquipped;
                return;
            }

            if (!gunEquipped)
            {
                gunEquipped = true;
                specialGunEquipped = false;
            }
            else if (!specialGunEquipped)
            {
                specialGunEquipped = true;
            }
            else
            {
                gunEquipped = false;
                specialGunEquipped = false;
            }
        }

        public void AddReserveAmmo(int amount)
        {
            reserveAmmo += Mathf.Max(0, amount);
        }

        public void EquipGun()
        {
            hasGun = true;
            gunEquipped = true;
            specialGunEquipped = false;
        }

        private void Reload()
        {
            if (!hasGun || reserveAmmo <= 0)
                return;

            int needed = magazineSize - magazine;
            int added = Mathf.Min(needed, reserveAmmo);

            magazine += added;
            reserveAmmo -= added;
        }

        private void Attack()
        {
            if (aimCamera == null)
                return;

            bool gun = hasGun && gunEquipped;

            if (gun)
            {
                if (magazine <= 0)
                {
                    Reload();
                    return;
                }

                magazine--;

                if (AudioManager.Instance != null)
                    AudioManager.Instance.Shoot();
            }
            else
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.Punch();
            }

            float range = gun ? shootRange : meleeRange;

            if (!Physics.Raycast(
                aimCamera.transform.position,
                aimCamera.transform.forward,
                out RaycastHit hit,
                range,
                ~0,
                QueryTriggerInteraction.Ignore))
            {
                return;
            }

            EnemyHealth enemy =
                hit.collider.GetComponentInParent<EnemyHealth>();

            if (enemy == null)
                return;

            if (enemy.GetComponent<BossController>() != null &&
                !specialGunEquipped)
            {
                return;
            }

            int damage = gun
                ? (specialGunEquipped
                    ? specialGunDamage
                    : gunDamage)
                : punchDamage;

            enemy.TakeDamage(damage);
        }

        // 共用的互動目標偵測
        public bool TryGetInteractionTarget(
            out Component target,
            out float distance,
            float maxDistance)
        {
            target = null;
            distance = 0f;

            if (aimCamera == null)
                return false;

            Ray ray = new Ray(
                aimCamera.transform.position,
                aimCamera.transform.forward
            );

            RaycastHit[] hits = Physics.RaycastAll(
                ray,
                maxDistance,
                ~0,
                QueryTriggerInteraction.Collide
            );

            System.Array.Sort(
                hits,
                (a, b) => a.distance.CompareTo(b.distance)
            );

            foreach (RaycastHit hit in hits)
            {
                Collider col = hit.collider;

                if (col == null)
                    continue;

                // 忽略玩家自己的碰撞體
                if (col.transform == transform ||
                    col.transform.IsChildOf(transform))
                    continue;

                Component found = null;

                PickupItem pickup =
                    col.GetComponentInParent<PickupItem>();

                ForestGuardianNPC npc =
                    col.GetComponentInParent<ForestGuardianNPC>();

                WeaponUnlockAltar altar =
                    col.GetComponentInParent<WeaponUnlockAltar>();

                BossPortal portal =
                    col.GetComponentInParent<BossPortal>();

                if (pickup != null)
                    found = pickup;
                else if (npc != null)
                    found = npc;
                else if (altar != null)
                    found = altar;
                else if (portal != null)
                    found = portal;

                if (found != null)
                {
                    target = found;
                    distance = hit.distance;
                    return true;
                }

                // 非互動用途的 Trigger 不阻擋
                if (col.isTrigger)
                    continue;

                // 實體牆壁或其他物件會遮擋視線
                return false;
            }

            return false;
        }

        // NPC、道具、祭壇及 Boss 傳送門
        private void Interact()
        {
            if (!TryGetInteractionTarget(
                out Component target,
                out float distance,
                interactRange))
            {
                Debug.Log(
                    "[PlayerCombat] 視線內沒有可互動目標"
                );
                return;
            }

            if (target is PickupItem pickup)
            {
                pickup.TryCollect(this);
            }
            else if (target is ForestGuardianNPC npc)
            {
                npc.Interact();
            }
            else if (target is WeaponUnlockAltar altar)
            {
                altar.TryUse();
            }
            else if (target is BossPortal portal)
            {
                portal.TryEnter();
            }

            Debug.Log(
                "[PlayerCombat] 互動目標：" +
                target.name +
                "，距離：" +
                distance.ToString("0.0")
            );
        }
    }
}
