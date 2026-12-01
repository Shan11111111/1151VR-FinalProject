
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

            GameManager gm = GameManager.Instance;

            if (gm != null &&
                gm.Phase == GamePhase.Hunting)
            {
                gm.RegisterKill();

                Debug.Log(
                    "[Animal] 擊殺成功：" + gameObject.name
                    + "，目前 " + gm.Kills
                    + "/" + gm.requiredKills
                );
            }

            // 產生一顆可以拾取的寶石
            if (gemPrefab != null)
            {
                Vector3 spawnPosition =
                    transform.position +
                    Vector3.up * gemSpawnHeight;

                Instantiate(
                    gemPrefab,
                    spawnPosition,
                    Quaternion.identity
                );

                Debug.Log(
                    "[Animal] 已產生寶石：" + gameObject.name
                );
            }
            else
            {
                Debug.LogWarning(
                    "[Animal] 尚未指定 Gem Prefab"
                );
            }

            // 暫時直接移除動物
            // 後續可改成死亡動畫結束後才移除
            Destroy(gameObject, destroyDelay);
        }
    }
}
