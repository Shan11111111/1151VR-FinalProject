
using UnityEngine;

namespace ForestAdventure
{
    [RequireComponent(typeof(EnemyAI))]
    public class AnimalAnimationController : MonoBehaviour
    {
        [Header("References")]
        public Animator animator;

        [Header("Animation States")]
        public string idleState = "Idle";
        public string walkState = "Walk";
        public string runState = "Run";

        [Header("Movement Settings")]
        [Min(0.01f)]
        public float movingThreshold = 0.08f;

        [Min(0.1f)]
        public float runThreshold = 3f;

        [Range(0f, 0.5f)]
        public float transitionDuration = 0.15f;

        private EnemyHealth health;
        private Vector3 lastPosition;
        private string currentState;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>(true);

            lastPosition = transform.position;
        }

        private void Start()
        {
            if (animator == null)
            {
                Debug.LogWarning(
                    "[AnimalAnimation] 找不到 Animator：" +
                    gameObject.name
                );

                return;
            }

            animator.applyRootMotion = false;
            PlayState(idleState);
        }

        private void LateUpdate()
        {
            Vector3 currentPosition = transform.position;

            Vector3 movement =
                currentPosition - lastPosition;

            movement.y = 0f;

            lastPosition = currentPosition;

            if (animator == null ||
                animator.runtimeAnimatorController == null)
                return;

            if (health != null && health.IsDead)
                return;

            if (GameManager.Instance == null ||
                GameManager.Instance.Phase != GamePhase.Hunting)
            {
                PlayState(idleState);
                return;
            }

            float speed = movement.magnitude /
                          Mathf.Max(Time.deltaTime, 0.0001f);

            if (speed < movingThreshold)
            {
                PlayState(idleState);
            }
            else if (speed < runThreshold)
            {
                PlayState(walkState);
            }
            else
            {
                PlayState(runState);
            }
        }

        private void PlayState(string stateName)
        {
            if (animator == null ||
                animator.runtimeAnimatorController == null)
                return;

            if (currentState == stateName)
                return;

            if (!animator.HasState(
                0,
                Animator.StringToHash(stateName)))
            {
                Debug.LogWarning(
                    "[AnimalAnimation] 找不到動畫 State：" +
                    stateName + "，物件：" + gameObject.name
                );

                return;
            }

            currentState = stateName;

            animator.CrossFade(
                stateName,
                transitionDuration,
                0
            );
        }
    }
}
