using UnityEngine;
using System.Collections;
using TMPro;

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
        public int magazine = 0; // 開始沒有裝填子彈
        public int reserveAmmo = 0; // 需透過拾取子彈補充

        [Min(1)] public int gunDamage = 10; // 40 HP 動物：4 發
        [Min(1)] public int punchDamage = 7; // 40 HP 動物：6 下
        [Min(1)] public int specialGunDamage = 12;
        [Min(0)] public int specialUnlockAmmo = 80;

        public bool specialGunUnlocked;
        public bool specialGunEquipped;
        public bool infiniteSpecialAmmo = true;

        [Header("Attack Settings")]
        public float shootRange = 75f;
        public float meleeRange = 2.6f;
        public float attackCooldown = 0.35f;

        [Header("Interaction Settings")]
        [Min(0.5f)]
        public float interactRange = 4f;

        [Min(0f)]
        public float interactionHintRange = 8f;

        [Header("Interaction UI (VRCanvas / HUDPanel)")]
        public TMP_Text interactionPrompt;

        [Header("Gun VFX (Optional)")]
        public ParticleSystem muzzleFlash;

        [Header("Bullet Tracer (Optional)")]
        [Tooltip("Line Renderer on MuzzlePoint/BulletTracer. Can be disabled in Inspector at startup.")]
        public LineRenderer bulletTracer;
        [Tooltip("The muzzle transform used as the visual start point.")]
        public Transform muzzlePoint;
        [Min(0.01f)] public float tracerDuration = 0.10f;

        [Header("Visible Projectile & Impact (Optional)")]
        [Tooltip("A visual-only prefab without Rigidbody or active Collider.")]
        public GameObject bulletProjectilePrefab;
        [Tooltip("Particle System prefab for impact feedback.")]
        public ParticleSystem hitEffectPrefab;
        [Min(1f)] public float projectileSpeed = 90f;
        [Min(0.1f)] public float projectileMaxLifetime = 2f;
        [Min(0.1f)] public float hitEffectLifetime = 2f;

        [Header("Player Animation (Optional)")]
        public Animator handsAnimator;
        public string punchTrigger = "Punch";
        public string shootTrigger = "Shoot";
        public string reloadTrigger = "Reload";
        public string gunEquippedBool = "GunEquipped";

        [Header("Visible Swing / Recoil (Optional)")]
        [Tooltip("A separate pivot holding the hand/weapon mesh. Keep it below the VR camera, NOT the tracked Main Camera itself.")]
        public Transform weaponVisualPivot;
        public float punchSwingAngle = 55f;
        public float punchSwingDuration = 0.28f;
        public float shootRecoilAngle = 9f;
        public float shootRecoilDuration = 0.13f;

        [Header("Reload Animation")]
        [Min(0.1f)] public float reloadDuration = 1.2f;
        public float reloadTiltAngle = 55f;
        public bool isReloading = false;

        private Coroutine reloadRoutine;
        private Coroutine visualMotion;
        private Coroutine tracerRoutine;
        private Quaternion visualRestRotation;
        private float nextAttack;
        private PlayerController movement;

        // 由實際攻擊結果發出提示，避免 UI 自己判斷出假命中。
        public event System.Action<string> AttackFeedback;

        private void ReportAttackFeedback(string message)
        {
            AttackFeedback?.Invoke(message);
        }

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

            if (weaponVisualPivot != null)
                visualRestRotation = weaponVisualPivot.localRotation;

            HideInteractionPrompt();
            if (bulletTracer != null)
                bulletTracer.enabled = false;
            UpdateWeaponAnimationState();
        }

        private void OnDisable()
        {
            if (reloadRoutine != null)
            {
                StopCoroutine(reloadRoutine);
                reloadRoutine = null;
            }
            isReloading = false;
            if (visualMotion != null)
            {
                StopCoroutine(visualMotion);
                visualMotion = null;
            }
            if (weaponVisualPivot != null)
                weaponVisualPivot.localRotation = visualRestRotation;

            HideInteractionPrompt();
            if (tracerRoutine != null)
            {
                StopCoroutine(tracerRoutine);
                tracerRoutine = null;
            }
            if (bulletTracer != null)
                bulletTracer.enabled = false;
        }

        private void Update()
        {
            if (movement != null && movement.Locked)
            {
                HideInteractionPrompt();
                return;
            }

            GameManager gm = GameManager.Instance;

            if (gm == null ||
                (gm.Phase != GamePhase.Explore &&
                 gm.Phase != GamePhase.Hunting &&
                 gm.Phase != GamePhase.Boss))
            {
                HideInteractionPrompt();
                return;
            }

            UpdateInteractionPrompt();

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
            UpdateWeaponAnimationState();
        }

        public void SwitchWeapon()
        {
            if (isReloading)
                return;

            if (!hasGun)
                return;

            if (!specialGunUnlocked)
            {
                gunEquipped = !gunEquipped;
                UpdateWeaponAnimationState();
                PlayWeaponSwitchSound();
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

            UpdateWeaponAnimationState();
            PlayWeaponSwitchSound();
        }

        private void PlayWeaponSwitchSound()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.ButtonClick();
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
            UpdateWeaponAnimationState();
        }

        private void Reload()
        {
            if (specialGunUnlocked && specialGunEquipped && infiniteSpecialAmmo)
                return;

            if (!hasGun || !gunEquipped || isReloading || reserveAmmo <= 0)
                return;

            if (magazine >= magazineSize)
                return;

            reloadRoutine = StartCoroutine(ReloadAnimation());
        }

        private IEnumerator ReloadAnimation()
        {
            isReloading = true;

            // 只有真正開始裝填時播放一次音效
            if (AudioManager.Instance != null)
                AudioManager.Instance.ReloadSound();

            // 避免與上一個拳擊或後座力動作同時控制槍枝。
            if (visualMotion != null)
            {
                StopCoroutine(visualMotion);
                visualMotion = null;
            }

            TrySetAnimatorTrigger(reloadTrigger);
            Quaternion rest = visualRestRotation;
            Quaternion lowered = rest * Quaternion.Euler(reloadTiltAngle, 0f, 0f);
            float duration = Mathf.Max(0.1f, reloadDuration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                // 0 -> 1 -> 0，槍枝下壓後回到原位。
                float dip = Mathf.Sin(progress * Mathf.PI);
                if (weaponVisualPivot != null)
                    weaponVisualPivot.localRotation = Quaternion.Slerp(rest, lowered, dip);
                yield return null;
            }

            if (weaponVisualPivot != null)
                weaponVisualPivot.localRotation = rest;

            // 動畫結束後才扣備用彈藥並補入彈匣。
            int needed = Mathf.Max(0, magazineSize - magazine);
            int added = Mathf.Min(needed, reserveAmmo);
            magazine += added;
            reserveAmmo -= added;

            isReloading = false;
            reloadRoutine = null;
            Debug.Log($"[Reload] 裝填完成：{magazine}/{magazineSize}，備用 {reserveAmmo}");
        }

        private void Attack()
        {
            if (isReloading || aimCamera == null)
                return;

            bool gun = hasGun && gunEquipped;
            bool usingSpecialGun = gun && specialGunUnlocked && specialGunEquipped;
            bool consumeMagazine = gun && !(usingSpecialGun && infiniteSpecialAmmo);

            if (gun)
            {
                // 特殊槍可無限射擊；普通槍維持彈匣與手動裝填機制。
                if (consumeMagazine)
                {
                    if (magazine <= 0)
                        return;

                    magazine--;
                }

                if (muzzleFlash != null)
                    muzzleFlash.Play(true);

                TrySetAnimatorTrigger(shootTrigger);
                StartWeaponMotion(shootRecoilAngle, shootRecoilDuration);

                if (AudioManager.Instance != null)
                {
                    if (usingSpecialGun)
                        AudioManager.Instance.SpecialShoot();
                    else
                        AudioManager.Instance.Shoot();
                }
            }
            else
            {
                TrySetAnimatorTrigger(punchTrigger);
                StartWeaponMotion(punchSwingAngle, punchSwingDuration);

                if (AudioManager.Instance != null)
                    AudioManager.Instance.Punch();
            }

            float range = gun ? shootRange : meleeRange;
            Ray ray = new Ray(aimCamera.transform.position, aimCamera.transform.forward);

            // 排除玩家自己的 Collider，避免攝影機或手部攔截射線。
            // 但不穿透其他場景障礙物。
            RaycastHit[] hits = Physics.RaycastAll(
                ray, range, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            RaycastHit hit = default;
            bool didHit = false;

            foreach (RaycastHit candidate in hits)
            {
                Collider col = candidate.collider;
                if (col == null)
                    continue;
                if (col.transform == transform || col.transform.IsChildOf(transform))
                    continue;

                hit = candidate;
                didHit = true;
                break;
            }

            if (gun)
            {
                Vector3 endPoint = didHit ? hit.point : ray.GetPoint(range);
                ShowBulletTracer(endPoint);
                SpawnVisualProjectile(endPoint, didHit, didHit ? hit.normal : Vector3.up);
            }

            if (!didHit)
            {
                // 只判斷距離提示，不能跨越射程造成實際傷害。
                RaycastHit[] distantHits = Physics.RaycastAll(
                    ray, Mathf.Max(range + 1f, 100f), ~0,
                    QueryTriggerInteraction.Ignore);
                System.Array.Sort(distantHits, (a, b) => a.distance.CompareTo(b.distance));

                foreach (RaycastHit distantHit in distantHits)
                {
                    Collider col = distantHit.collider;
                    if (col == null || col.transform == transform ||
                        col.transform.IsChildOf(transform))
                        continue;

                    EnemyHealth farEnemy = col.GetComponentInParent<EnemyHealth>();
                    ReportAttackFeedback(farEnemy != null
                        ? "距離太遠，無法攻擊"
                        : "這不是敵人");
                    return;
                }

                ReportAttackFeedback("未瞄準目標");
                return;
            }

            EnemyHealth enemy = hit.collider.GetComponentInParent<EnemyHealth>();

            if (enemy == null)
            {
                Debug.Log("[CombatDebug] 射線命中：" + hit.collider.name +
                    " | 所屬物件：" + hit.collider.transform.root.name +
                    " | 距離：" + hit.distance.ToString("0.0"));
                ReportAttackFeedback("這不是敵人");
                return;
            }

            if (enemy.GetComponent<BossController>() != null && !usingSpecialGun)
            {
                ReportAttackFeedback("需要特殊槍枝才能攻擊熊王");
                return;
            }

            int damage = gun
                ? (usingSpecialGun ? specialGunDamage : gunDamage)
                : punchDamage;

            enemy.TakeDamage(damage);
            Debug.Log("[CombatDebug] 命中：" + enemy.name +
                " | 傷害：" + damage +
                " | 剩餘 HP：" + enemy.CurrentHealth + "/" + enemy.maxHealth);
            ReportAttackFeedback("命中敵人！");
        }

        // Visual bullet and impact are presentation only. Raycast above is the
        // single source of truth for damage, so no double hit/damage occurs.
        private void SpawnVisualProjectile(Vector3 endPoint, bool didHit, Vector3 hitNormal)
        {
            Vector3 startPoint = muzzlePoint != null
                ? muzzlePoint.position
                : aimCamera.transform.position;

            if (bulletProjectilePrefab != null)
            {
                GameObject bullet = Instantiate(
                    bulletProjectilePrefab,
                    startPoint,
                    Quaternion.identity);

                Vector3 direction = endPoint - startPoint;
                if (direction.sqrMagnitude > 0.0001f)
                    bullet.transform.rotation = Quaternion.LookRotation(direction);

                // Prevent visual-only bullets from interfering with future raycasts.
                foreach (Collider collider in bullet.GetComponentsInChildren<Collider>())
                    collider.enabled = false;

                StartCoroutine(MoveVisualProjectile(bullet, endPoint, didHit, hitNormal));
            }
            else if (didHit)
            {
                // Even without a bullet prefab, impact effects still work.
                SpawnHitEffect(endPoint, hitNormal);
            }
        }

        private IEnumerator MoveVisualProjectile(
            GameObject bullet, Vector3 endPoint, bool didHit, Vector3 hitNormal)
        {
            float elapsed = 0f;
            float speed = Mathf.Max(1f, projectileSpeed);
            float maxLifetime = Mathf.Max(0.1f, projectileMaxLifetime);
            bool arrived = false;

            while (bullet != null && elapsed < maxLifetime)
            {
                elapsed += Time.deltaTime;
                bullet.transform.position = Vector3.MoveTowards(
                    bullet.transform.position, endPoint, speed * Time.deltaTime);

                if ((bullet.transform.position - endPoint).sqrMagnitude <= 0.0001f)
                {
                    arrived = true;
                    break;
                }
                yield return null;
            }

            if (bullet != null)
                Destroy(bullet);

            if (arrived && didHit)
                SpawnHitEffect(endPoint, hitNormal);
        }

        private void SpawnHitEffect(Vector3 point, Vector3 normal)
        {
            if (hitEffectPrefab == null)
                return;

            Quaternion rotation = normal.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(normal)
                : Quaternion.identity;
            ParticleSystem effect = Instantiate(
                hitEffectPrefab, point + normal * 0.01f, rotation);
            effect.Play(true);
            Destroy(effect.gameObject, Mathf.Max(0.1f, hitEffectLifetime));
        }

        private void ShowBulletTracer(Vector3 endPoint)
        {
            if (bulletTracer == null)
                return;

            // Reuse the same two-point renderer on every shot.
            // Prior shots never leave an additional line in the scene.
            if (tracerRoutine != null)
                StopCoroutine(tracerRoutine);

            Vector3 startPoint = muzzlePoint != null
                ? muzzlePoint.position
                : (bulletTracer.transform != null
                    ? bulletTracer.transform.position
                    : aimCamera.transform.position);

            bulletTracer.useWorldSpace = true;
            bulletTracer.positionCount = 2;
            bulletTracer.SetPosition(0, startPoint);
            bulletTracer.SetPosition(1, endPoint);
            bulletTracer.enabled = true;
            tracerRoutine = StartCoroutine(HideTracerAfterDelay());
        }

        private IEnumerator HideTracerAfterDelay()
        {
            yield return new WaitForSeconds(tracerDuration);
            if (bulletTracer != null)
                bulletTracer.enabled = false;
            tracerRoutine = null;
        }

        private void UpdateInteractionPrompt()
        {
            if (interactionPrompt == null)
                return;

            if (!TryGetInteractionTarget(
                out Component target,
                out float distance,
                interactionHintRange))
            {
                HideInteractionPrompt();
                return;
            }

            bool canInteract = distance <= interactRange;
            string action = "互動";

            if (target is ForestGuardianNPC)
                action = "與森林守護者對話";
            else if (target is PickupItem)
                action = "拾取道具";
            else if (target is WeaponUnlockAltar)
                action = "使用祭壇";
            else if (target is BossPortal)
                action = "進入傳送門";

            interactionPrompt.text = canInteract
                ? "A | " + action
                : "靠近目標";

            if (!interactionPrompt.gameObject.activeSelf)
                interactionPrompt.gameObject.SetActive(true);
        }

        private void HideInteractionPrompt()
        {
            if (interactionPrompt != null && interactionPrompt.gameObject.activeSelf)
                interactionPrompt.gameObject.SetActive(false);
        }

        private void UpdateWeaponAnimationState()
        {
            if (handsAnimator == null || string.IsNullOrEmpty(gunEquippedBool))
                return;

            if (HasAnimatorParameter(gunEquippedBool, AnimatorControllerParameterType.Bool))
                handsAnimator.SetBool(gunEquippedBool, hasGun && gunEquipped);
        }

        private void TrySetAnimatorTrigger(string parameter)
        {
            if (handsAnimator == null || string.IsNullOrEmpty(parameter))
                return;

            if (HasAnimatorParameter(parameter, AnimatorControllerParameterType.Trigger))
                handsAnimator.SetTrigger(parameter);
        }

        private bool HasAnimatorParameter(string name, AnimatorControllerParameterType type)
        {
            foreach (AnimatorControllerParameter item in handsAnimator.parameters)
            {
                if (item.name == name && item.type == type)
                    return true;
            }
            return false;
        }

        private void StartWeaponMotion(float angle, float duration)
        {
            if (weaponVisualPivot == null || duration <= 0f)
                return;

            if (visualMotion != null)
                StopCoroutine(visualMotion);

            weaponVisualPivot.localRotation = visualRestRotation;
            visualMotion = StartCoroutine(AnimateWeaponMotion(angle, duration));
        }

        private IEnumerator AnimateWeaponMotion(float angle, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Swing forward and return. Only the VISUAL pivot rotates; XR tracking is untouched.
                float rotation = Mathf.Sin(t * Mathf.PI) * angle;
                weaponVisualPivot.localRotation = visualRestRotation *
                    Quaternion.Euler(-rotation, 0f, 0f);
                yield return null;
            }

            if (weaponVisualPivot != null)
                weaponVisualPivot.localRotation = visualRestRotation;

            visualMotion = null;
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
