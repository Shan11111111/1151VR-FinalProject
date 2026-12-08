
using UnityEngine;
using UnityEngine.AI;

namespace ForestAdventure
{
    public enum AnimalBehaviour
    {
        Patrol,
        Flee,
        Approach
    }

    public enum AnimalHitReaction
    {
        Auto,
        Flee,
        Chase
    }

    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyAI : MonoBehaviour
    {
        [Header("AI Settings")]
        public AnimalBehaviour behaviour;
        public Transform target;
        public Vector3 huntCentre;

        [Min(1f)]
        public float huntRadius = 24f;

        [Min(0.1f)]
        public float speed = 2f;

        [Min(1f)]
        public float detectionRange = 12f;

        [Header("Damaged Reaction")]
        public AnimalHitReaction hitReaction =
            AnimalHitReaction.Auto;

        [Min(0.1f)]
        public float reactionSeconds = 5f;

        [Min(0.1f)]
        public float fleeSpeed = 5f;

        [Min(0.1f)]
        public float chaseSpeed = 6f;

        [Min(1f)]
        public float escapeDistance = 10f;

        private NavMeshAgent agent;
        private EnemyHealth health;

        private Vector3 destination;
        private Vector3 lastPosition;

        private float refresh;
        private float stuckTimer;
        private float reactionTimer;

        private bool reactingToDamage;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<EnemyHealth>();

            lastPosition = transform.position;
        }

        private void OnEnable()
        {
            if (health != null)
                health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            if (health != null)
                health.Damaged -= OnDamaged;
        }

        private void Start()
        {
            FindPlayer();
            PickPatrolDestination();
        }

        private void Update()
        {
            if (health.IsDead ||
                GameManager.Instance == null ||
                GameManager.Instance.Phase != GamePhase.Hunting)
            {
                return;
            }

            if (target == null)
                FindPlayer();

            // 受傷反應倒數
            if (reactingToDamage)
            {
                reactionTimer -= Time.deltaTime;

                if (reactionTimer <= 0f)
                {
                    reactingToDamage = false;
                    reactionTimer = 0f;

                    Debug.Log(
                        "[EnemyAI] 恢復一般行為：" +
                        gameObject.name
                    );

                    PickPatrolDestination();
                }
            }

            // 定期更新移動目標
            refresh -= Time.deltaTime;

            if (refresh <= 0f)
            {
                refresh = 0.7f;
                DecideDestination();
            }

            Move();

            // 卡住偵測
            Vector3 movement =
                transform.position - lastPosition;

            movement.y = 0f;

            if (movement.sqrMagnitude < 0.01f)
            {
                stuckTimer += Time.deltaTime;
            }
            else
            {
                stuckTimer = 0f;
                lastPosition = transform.position;
            }

            if (stuckTimer > 3f)
            {
                DecideDestination();
                stuckTimer = 0f;
            }
        }

        private void FindPlayer()
        {
            PlayerController player =
                FindFirstObjectByType<PlayerController>();

            if (player != null)
                target = player.transform;
        }

        // =============================
        // 受到攻擊
        // =============================

        private void OnDamaged(EnemyHealth enemy)
        {
            if (GameManager.Instance == null ||
                GameManager.Instance.Phase != GamePhase.Hunting)
            {
                return;
            }

            if (target == null)
                FindPlayer();

            reactingToDamage = true;
            reactionTimer = reactionSeconds;

            // 立即更新目的地，不等 0.7 秒
            refresh = 0f;

            DecideDestination();

            Debug.Log(
                "[EnemyAI] 動物受傷：" +
                gameObject.name +
                "，反應：" +
                GetReaction() +
                "，持續 " +
                reactionSeconds + " 秒"
            );
        }

        private AnimalHitReaction GetReaction()
        {
            if (hitReaction != AnimalHitReaction.Auto)
                return hitReaction;

            // Approach 型動物受傷後反擊
            if (behaviour == AnimalBehaviour.Approach)
                return AnimalHitReaction.Chase;

            // Patrol / Flee 型動物受傷後逃跑
            return AnimalHitReaction.Flee;
        }

        // =============================
        // 決定移動方向
        // =============================

        private void DecideDestination()
        {
            if (reactingToDamage && target != null)
            {
                AnimalHitReaction reaction =
                    GetReaction();

                if (reaction == AnimalHitReaction.Flee)
                {
                    FleeFromPlayer();
                }
                else if (reaction == AnimalHitReaction.Chase)
                {
                    SetDestination(target.position);
                }

                return;
            }

            if (target == null)
            {
                PickPatrolDestination();
                return;
            }

            Vector3 delta =
                transform.position - target.position;

            delta.y = 0f;

            float distance = delta.magnitude;

            if (behaviour == AnimalBehaviour.Flee &&
                distance < detectionRange)
            {
                FleeFromPlayer();
            }
            else if (
                behaviour == AnimalBehaviour.Approach &&
                distance < detectionRange)
            {
                SetDestination(target.position);
            }
            else if (
                (transform.position - destination)
                .sqrMagnitude < 3f)
            {
                PickPatrolDestination();
            }
        }

        private void FleeFromPlayer()
        {
            if (target == null)
            {
                PickPatrolDestination();
                return;
            }

            Vector3 direction =
                transform.position - target.position;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.01f)
            {
                Vector2 randomDirection =
                    Random.insideUnitCircle.normalized;

                direction = new Vector3(
                    randomDirection.x,
                    0f,
                    randomDirection.y
                );
            }

            direction.Normalize();

            Vector3 escapePoint =
                transform.position +
                direction * escapeDistance;

            SetDestination(escapePoint);
        }

        public void ForceNewDestination()
        {
            if (reactingToDamage)
                DecideDestination();
            else
                PickPatrolDestination();
        }

        private void PickPatrolDestination()
        {
            Vector2 p =
                Random.insideUnitCircle * huntRadius;

            SetDestination(
                huntCentre +
                new Vector3(p.x, 0f, p.y)
            );
        }

        // =============================
        // 限制活動範圍
        // =============================

        private void SetDestination(Vector3 point)
        {
            Vector3 flat = point - huntCentre;
            flat.y = 0f;

            if (flat.magnitude > huntRadius)
            {
                Vector3 clamped =
                    flat.normalized * huntRadius;

                point = huntCentre +
                    new Vector3(
                        clamped.x,
                        point.y - huntCentre.y,
                        clamped.z
                    );
            }

            destination = point;

            if (agent != null &&
                agent.enabled &&
                agent.isOnNavMesh)
            {
                NavMeshHit hit;

                if (NavMesh.SamplePosition(
                    point,
                    out hit,
                    4f,
                    NavMesh.AllAreas))
                {
                    destination = hit.position;
                    agent.SetDestination(destination);
                }
            }
        }

        // =============================
        // 移動與加速
        // =============================

        private float GetCurrentSpeed()
        {
            if (!reactingToDamage)
                return speed;

            AnimalHitReaction reaction =
                GetReaction();

            if (reaction == AnimalHitReaction.Flee)
                return Mathf.Max(speed, fleeSpeed);

            if (reaction == AnimalHitReaction.Chase)
                return Mathf.Max(speed, chaseSpeed);

            return speed;
        }

        private void Move()
        {
            float currentSpeed = GetCurrentSpeed();

            if (agent != null &&
                agent.enabled &&
                agent.isOnNavMesh)
            {
                agent.speed = currentSpeed;
                return;
            }

            // 沒有 NavMesh 時，使用原本的直接移動
            Vector3 direction =
                destination - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.15f)
                return;

            Vector3 step =
                direction.normalized *
                currentSpeed *
                Time.deltaTime;

            transform.position += step;

            transform.rotation =
                Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.LookRotation(
                        direction.normalized
                    ),
                    Time.deltaTime * 5f
                );
        }
    }
}
