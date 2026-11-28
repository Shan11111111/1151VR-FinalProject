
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

            // 電腦：滑鼠
            if (Mouse.current != null)
            {
                attack |= Mouse.current.leftButton.wasPressedThisFrame;
            }

            // 電腦：鍵盤
            if (Keyboard.current != null)
            {
                Keyboard keyboard = Keyboard.current;

                attack |= keyboard.spaceKey.wasPressedThisFrame;
                interact |= keyboard.eKey.wasPressedThisFrame;
                swap |= keyboard.qKey.wasPressedThisFrame;
                reload |= keyboard.rKey.wasPressedThisFrame;
            }

            // P201BK 藍牙手把（目前 Windows 辨識為 Xbox Controller）
            if (Gamepad.current != null)
            {
                Gamepad pad = Gamepad.current;

                // RT：射擊或拳擊
                attack |= pad.rightTrigger.wasPressedThisFrame;

                // A / Cross：拾取與互動
                interact |= pad.buttonSouth.wasPressedThisFrame;

                // Y / Triangle：切換武器
                swap |= pad.buttonNorth.wasPressedThisFrame;

                // X / Square：裝填子彈
                reload |= pad.buttonWest.wasPressedThisFrame;
            }

#else

            // 舊版 Input Manager 的鍵盤滑鼠操作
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

        // 解鎖特殊武器
        public void UnlockSpecialGun()
        {
            specialGunUnlocked = true;
            hasGun = true;
            gunEquipped = true;
            specialGunEquipped = true;
        }

        // 切換武器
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

        // 增加備用子彈
        public void AddReserveAmmo(int amount)
        {
            reserveAmmo += Mathf.Max(0, amount);
        }

        // 拾取普通槍
        public void EquipGun()
        {
            hasGun = true;
            gunEquipped = true;
            specialGunEquipped = false;
        }

        // 裝填子彈
        private void Reload()
        {
            if (!hasGun || reserveAmmo <= 0)
                return;

            int needed = magazineSize - magazine;
            int added = Mathf.Min(needed, reserveAmmo);

            magazine += added;
            reserveAmmo -= added;
        }

        // 攻擊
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

            if (!gun && AudioManager.Instance != null)
                AudioManager.Instance.Punch();

            float range = gun ? shootRange : meleeRange;

            RaycastHit hit;

            if (!Physics.Raycast(
                    aimCamera.transform.position,
                    aimCamera.transform.forward,
                    out hit,
                    range,
                    ~0,
                    QueryTriggerInteraction.Ignore))
                return;

            EnemyHealth enemy =
                hit.collider.GetComponentInParent<EnemyHealth>();

            if (enemy != null)
            {
                // 熊王只能使用特殊槍攻擊
                if (enemy.GetComponent<BossController>() != null &&
                    !specialGunEquipped)
                    return;

                int damage = gun
                    ? (specialGunEquipped ? specialGunDamage : gunDamage)
                    : punchDamage;

                enemy.TakeDamage(damage);
            }
        }

        // 拾取、NPC 對話、祭壇與傳送門互動
        private void Interact()
        {
            if (aimCamera == null)
                return;

            RaycastHit hit;

            if (!Physics.Raycast(
                    aimCamera.transform.position,
                    aimCamera.transform.forward,
                    out hit,
                    4f,
                    ~0,
                    QueryTriggerInteraction.Ignore))
                return;

            PickupItem pickup =
                hit.collider.GetComponentInParent<PickupItem>();

            if (pickup != null)
            {
                pickup.TryCollect(this);
                return;
            }

            ForestGuardianNPC npc =
                hit.collider.GetComponentInParent<ForestGuardianNPC>();

            if (npc != null)
            {
                npc.Interact();
                return;
            }

            WeaponUnlockAltar altar =
                hit.collider.GetComponentInParent<WeaponUnlockAltar>();

            if (altar != null)
            {
                altar.TryUse();
                return;
            }

            BossPortal portal =
                hit.collider.GetComponentInParent<BossPortal>();

            if (portal != null)
            {
                portal.TryEnter();
            }
        }
    }
}
