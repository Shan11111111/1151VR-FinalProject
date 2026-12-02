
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

    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyAI : MonoBehaviour
    {
        [Header("AI Settings")]
        public AnimalBehaviour behaviour;
        public Transform target;

        [Header("Movement Area")]
        public Vector3 huntCentre;

        [Min(1)]
        public float huntRadius = 24f;

        [Min(0.1f)]
        public float speed = 2f;

        [Min(1)]
        public float detectionRange = 12f;

        private NavMeshAgent agent;
        private EnemyHealth health;

        private Vector3 destination;
        private float refresh;
        private float stuckTimer;
        private Vector3 lastPosition;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<EnemyHealth>();

            lastPosition = transform.position;
        }

        private void Start()
        {
            FindPlayer();
            PickPatrolDestination();
        }

        private void Update()
        {
            if (health.IsDead)
                return;

            if (GameManager.Instance == null ||
                GameManager.Instance.Phase != GamePhase.Hunting)
            {
                return;
            }

            // 找不到玩家時，重新尋找
            if (target == null)
                FindPlayer();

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
                PickPatrolDestination();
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

        private void DecideDestination()
        {
            Vector3 currentDirection =
                destination - transform.position;

            currentDirection.y = 0f;

            // 沒有玩家時，維持巡邏
            if (target == null)
            {
                if (currentDirection.sqrMagnitude < 3f)
                    PickPatrolDestination();

                return;
            }

            Vector3 delta =
                transform.position - target.position;

            delta.y = 0f;

            float distance = delta.magnitude;

            // 鹿等動物：玩家靠近時逃跑
            if (behaviour == AnimalBehaviour.Flee &&
                distance < detectionRange)
            {
                if (delta.sqrMagnitude > 0.001f)
                {
                    Vector3 fleeDirection =
                        delta.normalized;

                    SetDestination(
                        transform.position +
                        fleeDirection * 8f
                    );
                }
            }

            // 老虎等動物：玩家靠近時追蹤
            else if (behaviour == AnimalBehaviour.Approach &&
                     distance < detectionRange)
            {
                SetDestination(target.position);
            }

            // 巡邏：接近目的地才選擇新位置
            else if (currentDirection.sqrMagnitude < 3f)
            {
                PickPatrolDestination();
            }
        }

        public void ForceNewDestination()
        {
            PickPatrolDestination();
        }

        private void PickPatrolDestination()
        {
            Vector2 p =
                Random.insideUnitCircle * huntRadius;

            Vector3 point =
                huntCentre +
                new Vector3(p.x, 0f, p.y);

            SetDestination(point);
        }

        private void SetDestination(Vector3 point)
        {
            Vector3 flat =
                point - huntCentre;

            flat.y = 0f;

            // 不讓目的地超出活動範圍
            if (flat.magnitude > huntRadius)
            {
                point =
                    huntCentre +
                    flat.normalized * huntRadius;
            }

            destination = point;

            // 如果已有可用的 NavMeshAgent，就使用導航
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

        private void Move()
        {
            // NavMesh 模式
            if (agent != null &&
                agent.enabled &&
                agent.isOnNavMesh)
            {
                agent.speed = speed;
                return;
            }

            // 尚未建立 NavMesh 時的測試移動
            Vector3 direction =
                destination - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.15f)
                return;

            Vector3 step =
                direction.normalized *
                speed *
                Time.deltaTime;

            transform.position += step;

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(
                    direction.normalized
                ),
                Time.deltaTime * 5f
            );
        }
    }
}
