
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestAdventure
{
    public class LevelSceneManager : MonoBehaviour
    {
        [Header("Level Scenes")]
        public string level1 = "Assets/Level1/Level 1.unity";
        public string level2 = "Assets/Level2/Level 2.unity";
        public string level3 = "Assets/Level3/Level 3.unity";

        private GameManager gm;
        private Scene loadedLevel;
        private Coroutine switching;
        private bool started;

        private void Start()
        {
            gm = GameManager.Instance;

            if (gm != null)
                gm.PhaseChanged += OnPhaseChanged;
        }

        private void OnDestroy()
        {
            if (gm != null)
                gm.PhaseChanged -= OnPhaseChanged;
        }

        public void BeginGame()
        {
            if (started)
                return;

            started = true;
            SwitchLevel(level1);
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (!started)
                return;

            switch (phase)
            {
                case GamePhase.Explore:
                    SwitchLevel(level1);
                    break;

                case GamePhase.Hunting:
                    SwitchLevel(level2);
                    break;

                case GamePhase.Boss:
                    SwitchLevel(level3);
                    break;
            }
        }

        private void SwitchLevel(string scenePath)
        {
            if (switching != null)
            {
                Debug.LogWarning(
                    "[LevelSceneManager] 場景切換尚未完成");
                return;
            }

            switching = StartCoroutine(
                LoadLevel(scenePath));
        }

        private IEnumerator LoadLevel(string scenePath)
        {
            // 暫時禁止玩家在切換期間移動
            PlayerController player =
                FindFirstObjectByType<PlayerController>();

            bool previouslyLocked =
                player != null && player.Locked;

            if (player != null)
                player.SetLocked(true);

            if (loadedLevel.IsValid() && loadedLevel.isLoaded)
            {
                AsyncOperation unload =
                    SceneManager.UnloadSceneAsync(loadedLevel);

                if (unload != null)
                    yield return unload;
            }

            loadedLevel = default;

            AsyncOperation load =
                SceneManager.LoadSceneAsync(
                    scenePath,
                    LoadSceneMode.Additive);

            if (load == null)
            {
                Debug.LogError(
                    "[LevelSceneManager] 無法載入：" + scenePath);

                if (player != null)
                    player.SetLocked(previouslyLocked);

                switching = null;
                yield break;
            }

            yield return load;

            loadedLevel = SceneManager.GetSceneByPath(scenePath);

            Debug.Log(
                "[LevelSceneManager] 已載入：" + scenePath);

            // 如果組員放置 PlayerSpawn，玩家移到出生點
            if (loadedLevel.IsValid() && loadedLevel.isLoaded)
            {
                foreach (GameObject root in loadedLevel.GetRootGameObjects())
                {
                    Transform spawn = FindSpawn(root.transform);

                    if (spawn != null && player != null)
                    {
                        CharacterController cc =
                            player.GetComponent<CharacterController>();

                        if (cc != null)
                            cc.enabled = false;

                        player.transform.SetPositionAndRotation(
                            spawn.position,
                            spawn.rotation);

                        if (cc != null)
                            cc.enabled = true;

                        break;
                    }
                }
            }

            if (player != null)
                player.SetLocked(previouslyLocked);

            switching = null;
        }

        private Transform FindSpawn(Transform parent)
        {
            if (parent.name == "PlayerSpawn")
                return parent;

            foreach (Transform child in parent)
            {
                Transform result = FindSpawn(child);

                if (result != null)
                    return result;
            }

            return null;
        }
    }
}
