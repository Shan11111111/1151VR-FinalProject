
using System.Collections;
using UnityEngine;

namespace ForestAdventure
{
    public enum BossState
    {
        Idle,
        Chase,
        Prepare,
        Charge,
        Recover,
        Dead
    }

    [RequireComponent(typeof(EnemyHealth))]
    public class BossController : MonoBehaviour
    {
        [Header("Player")]
        public Transform player;

        [Header("Movement")]
        public float chaseSpeed = 3.7f;
        public float chargeSpeed = 13f;

        [Header("Attack")]
        public float prepareSeconds = 2.5f;
        public float chargeSeconds = 1.3f;
        public float recoverSeconds = 2f;
        public float attackDistance = 9f;
        public float hitDistance = 1.5f;

        [Header("Charge Warning")]
        [Min(1f)]
        public float minimumPrepareSeconds = 2.5f;

        [Min(0.1f)]
        public float turnSpeed = 5f;

        [Min(0.1f)]
        public float minimumEnragedPrepareSeconds = 2.2f;

        [Header("Enrage")]
        public float enragedHealthRatio = 0.35f;

        [Header("Boss Arena")]
        public bool limitToArena = true;
        public Vector3 arenaCenter = Vector3.zero;

        [Min(2f)]
        public float arenaRadius = 35f;

        [Header("Eat Sequence")]
        [Min(0.5f)]
        public float failSafeSeconds = 2.5f;

        [Header("Animations")]
        public Animator bossAnimator;

        [Range(0f, 0.5f)]
        public float animationBlendSeconds = 0.15f;

        [Min(0.1f)]
        public float deathAnimationSeconds = 3.2f;

        public BossState State { get; private set; }
            = BossState.Idle;

        public bool Enraged { get; private set; }

        public float PrepareTimeLeft
        {
            get
            {
                return State == BossState.Prepare
                    ? Mathf.Max(0f, stateTimer)
                    : 0f;
            }
        }

        private EnemyHealth health;
        private Collider bossCollider;

        private float stateTimer;
        private Vector3 lockedDirection;

        private bool alreadyHit;
        private bool eating;
        private bool victoryStarted;

        private string currentAnimation;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            bossCollider = GetComponent<Collider>();

            if (bossAnimator == null)
            {
                bossAnimator =
                    GetComponent<Animator>();
            }

            if (bossAnimator == null)
            {
                bossAnimator =
                    GetComponentInChildren<Animator>(true);
            }

            if (bossAnimator != null)
            {
                bossAnimator.applyRootMotion = false;
            }
        }

        private void OnEnable()
        {
            if (health == null)
                health = GetComponent<EnemyHealth>();

            health.Died += OnDied;
        }

        private void OnDisable()
        {
            if (health != null)
                health.Died -= OnDied;
        }

        private void Start()
        {
            FindPlayer();

            State = BossState.Chase;
            PlayAnimation("Chase");
        }

        private void FindPlayer()
        {
            if (player != null)
                return;

            PlayerController pc =
                FindFirstObjectByType<PlayerController>();

            if (pc != null)
                player = pc.transform;
        }

        private void Update()
        {
            GameManager gm = GameManager.Instance;

            if (gm == null ||
                gm.Phase != GamePhase.Boss ||
                health.IsDead ||
                eating)
            {
                return;
            }

            if (player == null)
                FindPlayer();

            if (player == null)
                return;

            if (!Enraged &&
                health.CurrentHealth <=
                health.maxHealth * enragedHealthRatio)
            {
                Enraged = true;

                Debug.Log(
                    "[Boss] 進入狂怒狀態"
                );
            }

            float factor =
                Enraged ? 1.45f : 1f;

            Vector3 towards =
                player.position - transform.position;

            towards.y = 0f;

            stateTimer -= Time.deltaTime;

            switch (State)
            {
                case BossState.Idle:
                    PlayAnimation("Idle");

                    if (stateTimer <= 0f)
                        StartChase();

                    break;

                case BossState.Chase:

                    PlayAnimation("Chase");

                    if (towards.magnitude <= attackDistance)
                    {
                        StartPreparing(factor);
                        break;
                    }

                    if (towards.sqrMagnitude > 0.01f)
                    {
                        TurnTowards(towards);

                        Vector3 step =
                            towards.normalized *
                            chaseSpeed *
                            factor *
                            Time.deltaTime;

                        MoveInsideArena(step);
                    }

                    break;

                case BossState.Prepare:

                    // 蓄力期間停止移動，但持續轉向玩家
                    TurnTowards(towards);

                    PlayAnimation("Prepare");

                    if (stateTimer <= 0f)
                    {
                        StartCharge();
                    }

                    break;

                case BossState.Charge:

                    PlayAnimation("Charge");

                    Vector3 displacement =
                        lockedDirection *
                        chargeSpeed *
                        factor *
                        Time.deltaTime;

                    // 先確認衝撞路線沒有障礙物
                    if (ObstacleAhead(displacement))
                    {
                        StartRecovery(factor);
                        break;
                    }

                    // 僅在正式衝撞時判定玩家被擊中
                    if (!alreadyHit &&
                        PlayerInChargePath(displacement))
                    {
                        alreadyHit = true;
                        BeginEatPlayer();
                        break;
                    }

                    Vector3 nextPosition =
                        transform.position + displacement;

                    if (limitToArena &&
                        !InsideArena(nextPosition))
                    {
                        StartRecovery(factor);
                        break;
                    }

                    // 衝撞只會沿著先前鎖定的方向前進
                    transform.position = nextPosition;

                    if (stateTimer <= 0f)
                        StartRecovery(factor);

                    break;

                case BossState.Recover:

                    PlayAnimation("Recover");

                    if (stateTimer <= 0f)
                        StartChase();

                    break;
            }
        }

        private void StartChase()
        {
            State = BossState.Chase;
            PlayAnimation("Chase");
        }

        private void StartPreparing(float factor)
        {
            State = BossState.Prepare;

            // 正常至少 2.5 秒
            // 狂怒時至少 2.2 秒
            float requestedTime =
                prepareSeconds / factor;

            float minimumTime =
                Enraged
                ? minimumEnragedPrepareSeconds
                : minimumPrepareSeconds;

            stateTimer = Mathf.Max(
                requestedTime,
                minimumTime
            );

            PlayAnimation("Prepare");

            if (AudioManager.Instance != null)
                AudioManager.Instance.Roar();

            Debug.Log(
                "[Boss] 正在蓄力，即將衝撞！" +
                " 倒數：" +
                stateTimer.ToString("0.0")
            );
        }

        private void StartCharge()
        {
            Vector3 direction =
                player.position - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude > 0.01f)
            {
                lockedDirection =
                    direction.normalized;
            }
            else
            {
                lockedDirection =
                    transform.forward;

                lockedDirection.y = 0f;
                lockedDirection.Normalize();
            }

            // 面向最後鎖定的衝刺方向
            if (lockedDirection.sqrMagnitude > 0.01f)
            {
                transform.rotation =
                    Quaternion.LookRotation(
                        lockedDirection
                    );
            }

            State = BossState.Charge;
            stateTimer = chargeSeconds;
            alreadyHit = false;

            PlayAnimation("Charge");

            Debug.Log(
                "[Boss] 開始衝撞，方向已鎖定"
            );
        }

        private void StartRecovery(float factor)
        {
            State = BossState.Recover;

            // 正常至少 2 秒硬直
            stateTimer = Mathf.Max(
                2f,
                recoverSeconds / factor
            );

            PlayAnimation("Recover");
        }

        private void TurnTowards(Vector3 direction)
        {
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.01f)
                return;

            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation =
                Quaternion.RotateTowards(
                    transform.rotation,
                    targetRotation,
                    turnSpeed * 90f * Time.deltaTime
                );
        }

        private void PlayAnimation(string stateName)
        {
            if (bossAnimator == null ||
                bossAnimator.runtimeAnimatorController == null)
            {
                return;
            }

            if (currentAnimation == stateName)
                return;

            int hash =
                Animator.StringToHash(stateName);

            if (!bossAnimator.HasState(0, hash))
            {
                Debug.LogWarning(
                    "[Boss] Animator 找不到狀態：" +
                    stateName
                );
                return;
            }

            currentAnimation = stateName;

            bossAnimator.CrossFade(
                hash,
                animationBlendSeconds,
                0
            );
        }

        private void MoveInsideArena(Vector3 displacement)
        {
            Vector3 next =
                transform.position + displacement;

            if (limitToArena)
            {
                Vector3 offset =
                    next - arenaCenter;

                offset.y = 0f;

                if (offset.magnitude > arenaRadius)
                {
                    offset =
                        offset.normalized * arenaRadius;

                    next.x =
                        arenaCenter.x + offset.x;

                    next.z =
                        arenaCenter.z + offset.z;
                }
            }

            transform.position = next;
        }

        private bool InsideArena(Vector3 position)
        {
            Vector3 difference =
                position - arenaCenter;

            difference.y = 0f;

            return difference.sqrMagnitude <=
                   arenaRadius * arenaRadius;
        }

        private bool ObstacleAhead(Vector3 displacement)
        {
            float distance =
                displacement.magnitude;

            if (distance <= 0.0001f)
                return false;

            Vector3 origin =
                transform.position +
                Vector3.up * 0.5f;

            RaycastHit[] hits =
                Physics.RaycastAll(
                    origin,
                    lockedDirection,
                    distance + 0.5f,
                    ~0,
                    QueryTriggerInteraction.Ignore
                );

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform == transform ||
                    hit.collider.GetComponentInParent<BossController>()
                    == this)
                {
                    continue;
                }

                if (hit.collider.GetComponentInParent<PlayerController>()
                    != null)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private float SafeHitDistance()
        {
            float bossRadius = 0.5f;

            if (bossCollider != null)
            {
                Vector3 extents =
                    bossCollider.bounds.extents;

                bossRadius =
                    Mathf.Max(extents.x, extents.z);
            }

            float playerRadius = 0.5f;

            CharacterController cc =
                player.GetComponent<CharacterController>();

            if (cc != null)
            {
                Vector3 extents =
                    cc.bounds.extents;

                playerRadius =
                    Mathf.Max(extents.x, extents.z);
            }

            return Mathf.Max(
                hitDistance,
                bossRadius + playerRadius + 0.4f
            );
        }

        private bool PlayerInChargePath(Vector3 displacement)
        {
            Vector3 start = transform.position;
            Vector3 end = start + displacement;
            Vector3 target = player.position;

            start.y = 0f;
            end.y = 0f;
            target.y = 0f;

            Vector3 segment = end - start;

            float lengthSquared =
                segment.sqrMagnitude;

            float t = 0f;

            if (lengthSquared > 0.0001f)
            {
                t = Mathf.Clamp01(
                    Vector3.Dot(
                        target - start,
                        segment
                    ) / lengthSquared
                );
            }

            Vector3 nearestPoint =
                start + segment * t;

            float distance =
                Vector3.Distance(
                    nearestPoint,
                    target
                );

            return distance <= SafeHitDistance();
        }

        private void BeginEatPlayer()
        {
            if (eating)
                return;

            eating = true;

            State = BossState.Recover;

            // 衝撞命中後播放吞食動畫
            PlayAnimation("Eat");

            Debug.Log(
                "[Boss] 衝撞命中，開始吞食玩家"
            );

            PlayerController pc =
                player.GetComponent<PlayerController>();

            if (pc == null)
            {
                pc =
                    player.GetComponentInParent<PlayerController>();
            }

            if (pc != null)
                pc.enabled = false;

            BossEatSequence sequence =
                GetComponent<BossEatSequence>();

            if (sequence == null)
            {
                sequence =
                    gameObject.AddComponent<BossEatSequence>();
            }

            sequence.BeginEat(pc);

            StartCoroutine(EnsureFailure());
        }

        private IEnumerator EnsureFailure()
        {
            yield return new WaitForSecondsRealtime(
                failSafeSeconds
            );

            GameManager gm = GameManager.Instance;

            if (gm != null &&
                gm.Phase == GamePhase.Boss)
            {
                gm.EatenByBoss();

                Debug.Log(
                    "[Boss] 玩家失敗，切換 Lost"
                );
            }
        }

        private void OnDied(EnemyHealth enemy)
        {
            if (victoryStarted)
                return;

            victoryStarted = true;

            State = BossState.Dead;

            PlayAnimation("Dead");

            Debug.Log(
                "[Boss] 熊王死亡，播放死亡動畫"
            );

            StartCoroutine(CompleteVictory());
        }

        private IEnumerator CompleteVictory()
        {
            yield return new WaitForSeconds(
                deathAnimationSeconds
            );

            GameManager gm = GameManager.Instance;

            if (gm != null &&
                gm.Phase == GamePhase.Boss)
            {
                gm.BossDefeated();
            }
        }
    }
}
