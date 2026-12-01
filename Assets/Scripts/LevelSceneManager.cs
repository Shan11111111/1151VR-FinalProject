
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForestAdventure
{
    public class LevelSceneManager : MonoBehaviour
    {
        [Header("Level Scenes")]
        public string level1 =
            "Assets/Level1/Level 1.unity";

        public string level2 =
            "Assets/Level2/Level 2.unity";

        public string level3 =
            "Assets/Level3/Level 3.unity";

        [Header("Loading UI")]
        public GameObject loadingPanel;
        public GameObject weaponVisualPivot;

        private GameManager gm;
        private Scene loadedLevel;
        private Coroutine switching;
        private bool started;

        // 預留給下一步的開場動畫及 NPC 對話
        public event Action<GamePhase> LevelReady;

        private void Start()
        {
            gm = GameManager.Instance;

            if (gm != null)
                gm.PhaseChanged += OnPhaseChanged;

            if (loadingPanel != null)
                loadingPanel.SetActive(false);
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
                    "[LevelSceneManager] 正在切換場景");
                return;
            }

            switching = StartCoroutine(
                LoadLevel(scenePath));
        }

        private IEnumerator LoadLevel(string scenePath)
        {
            PlayerController player =
                FindFirstObjectByType<PlayerController>();

            bool previouslyLocked =
                player != null && player.Locked;

            bool weaponWasActive =
                weaponVisualPivot != null &&
                weaponVisualPivot.activeSelf;

            // 先顯示遮罩，避免看見白色測試場景
            if (loadingPanel != null)
            {
                loadingPanel.SetActive(true);
                loadingPanel.transform.SetAsLastSibling();
            }

            // 載入期間隱藏手部、槍枝
            if (weaponVisualPivot != null)
                weaponVisualPivot.SetActive(false);

            if (player != null)
                player.SetLocked(true);

            // 至少讓 Unity 有機會先渲染 Loading UI
            yield return null;

            // 卸載舊關卡
            if (loadedLevel.IsValid() && loadedLevel.isLoaded)
            {
                AsyncOperation unload =
                    SceneManager.UnloadSceneAsync(loadedLevel);

                if (unload != null)
                    yield return unload;
            }

            loadedLevel = default;

            // 非同步載入新關卡
            AsyncOperation load =
                SceneManager.LoadSceneAsync(
                    scenePath,
                    LoadSceneMode.Additive);

            if (load == null)
            {
                Debug.LogError(
                    "[LevelSceneManager] 無法載入：" + scenePath);

                RestorePlayer(
                    player,
                    previouslyLocked,
                    weaponWasActive);

                switching = null;
                yield break;
            }

            yield return load;

            loadedLevel =
                SceneManager.GetSceneByPath(scenePath);

            if (!loadedLevel.IsValid() ||
                !loadedLevel.isLoaded)
            {
                Debug.LogError(
                    "[LevelSceneManager] 場景載入失敗：" +
                    scenePath);

                RestorePlayer(
                    player,
                    previouslyLocked,
                    weaponWasActive);

                switching = null;
                yield break;
            }

            Debug.Log(
                "[LevelSceneManager] 已載入：" + scenePath);

            // 傳送玩家到新場景的 PlayerSpawn
            Transform spawn = null;

            foreach (GameObject root
                     in loadedLevel.GetRootGameObjects())
            {
                spawn = FindSpawn(root.transform);

                if (spawn != null)
                    break;
            }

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

                Debug.Log(
                    "[LevelSceneManager] 已傳送玩家至 PlayerSpawn");
            }
            else
            {
                Debug.LogWarning(
                    "[LevelSceneManager] 找不到 PlayerSpawn 或 Player");
            }

            // 等待下一影格，讓場景初始化
            yield return null;

            RestorePlayer(
                player,
                previouslyLocked,
                weaponWasActive);

            switching = null;

            // 通知其他系統：這一關已載入
            if (gm != null)
                LevelReady?.Invoke(gm.Phase);
        }

        private void RestorePlayer(
            PlayerController player,
            bool previouslyLocked,
            bool weaponWasActive)
        {
            if (weaponVisualPivot != null)
                weaponVisualPivot.SetActive(weaponWasActive);

            if (loadingPanel != null)
                loadingPanel.SetActive(false);

            if (player != null)
                player.SetLocked(previouslyLocked);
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
