
using System.Collections;
using UnityEngine;

namespace ForestAdventure
{
    [RequireComponent(typeof(EnemyHealth))]
    public class SceneAnimalDeathHandler : MonoBehaviour
    {
        [Header("Gem Drop")]
        public GameObject gemPrefab;

        [Min(0f)]
        public float gemSpawnHeight = 0.5f;

        [Header("Death")]
        [Min(0f)]
        public float destroyDelay = 0.2f;

        [Header("Death Animation")]
        [Min(0.1f)]
        public float deathAnimationSeconds = 1f;

        [Min(0.1f)]
        public float gemAppearSeconds = 0.3f;

        public float deathRotateAngle = 90f;

        private EnemyHealth health;
        private bool deathHandled;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
        }

        private void OnEnable()
        {
            if (health != null)
                health.Died += OnAnimalDied;
        }

        private void OnDisable()
        {
            if (health != null)
                health.Died -= OnAnimalDied;
        }

        private void OnAnimalDied(EnemyHealth deadEnemy)
        {
            if (deathHandled)
                return;

            deathHandled = true;

            // 1. 播放死亡音效
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.EnemyDied();
            }

            // 2. 更新擊殺計數
            GameManager gm = GameManager.Instance;

            if (gm != null &&
                gm.Phase == GamePhase.Hunting)
            {
                gm.RegisterKill();

                Debug.Log(
                    "[Animal] 擊殺成功：" +
                    gameObject.name +
                    "，目前 " +
                    gm.Kills + "/" +
                    gm.requiredKills
                );
            }

            // 3. 停止移動
            EnemyAI ai = GetComponent<EnemyAI>();

            if (ai != null)
                ai.enabled = false;

            // 4. 關閉碰撞，避免死亡期間再次被攻擊
            Collider[] colliders =
                GetComponentsInChildren<Collider>(true);

            foreach (Collider col in colliders)
            {
                col.enabled = false;
            }

            // 5. 隱藏頭頂血條
            Transform healthBar =
                transform.Find("HealthBarCanvas");

            if (healthBar != null)
                healthBar.gameObject.SetActive(false);

            // 6. 開始死亡轉寶石演出
            StartCoroutine(DeathSequence());
        }

        private IEnumerator DeathSequence()
        {
            Vector3 originalScale =
                transform.localScale;

            Quaternion originalRotation =
                transform.localRotation;

            Vector3 gemPosition =
                transform.position +
                Vector3.up * gemSpawnHeight;

            float duration =
                Mathf.Max(0.1f, deathAnimationSeconds);

            float elapsed = 0f;

            // 動物縮小並旋轉，形成消失效果
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;

                float t = Mathf.Clamp01(
                    elapsed / duration
                );

                // 先慢後快的縮小效果
                float smoothT = t * t * (3f - 2f * t);

                transform.localScale =
                    Vector3.Lerp(
                        originalScale,
                        Vector3.zero,
                        smoothT
                    );

                transform.localRotation =
                    originalRotation *
                    Quaternion.Euler(
                        0f,
                        deathRotateAngle * smoothT,
                        0f
                    );

                yield return null;
            }

            transform.localScale = Vector3.zero;

            // 動物消失後才生成寶石
            if (gemPrefab != null)
            {
                GameObject gem = Instantiate(
                    gemPrefab,
                    gemPosition,
                    Quaternion.identity
                );

                Vector3 targetScale =
                    gem.transform.localScale;

                gem.transform.localScale =
                    Vector3.zero;

                float gemElapsed = 0f;

                float appearDuration =
                    Mathf.Max(0.1f, gemAppearSeconds);

                // 寶石從小變大
                while (gemElapsed < appearDuration)
                {
                    if (gem == null)
                        break;

                    gemElapsed += Time.deltaTime;

                    float t = Mathf.Clamp01(
                        gemElapsed / appearDuration
                    );

                    float smoothT =
                        t * t * (3f - 2f * t);

                    gem.transform.localScale =
                        Vector3.Lerp(
                            Vector3.zero,
                            targetScale,
                            smoothT
                        );

                    yield return null;
                }

                if (gem != null)
                {
                    gem.transform.localScale =
                        targetScale;
                }

                Debug.Log(
                    "[Animal] 死亡動畫完成，產生寶石：" +
                    gameObject.name
                );
            }
            else
            {
                Debug.LogWarning(
                    "[Animal] 尚未指定 Gem Prefab"
                );
            }

            // 清除死亡動物
            Destroy(gameObject, destroyDelay);
        }
    }
}
