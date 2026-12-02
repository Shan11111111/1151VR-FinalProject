
using System;
using UnityEngine;

namespace ForestAdventure
{
    public enum GamePhase
    {
        Explore,
        Hunting,
        Boss,
        Won,
        Lost
    }

    public enum FailReason
    {
        None,
        TimeUp,
        BossCaught
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Inspector Adjustable Rules")]
        [Min(1)] public int requiredKills = 30;
        [Min(1)] public int requiredCollectedGems = 30;

        [Min(10)] public float explorationSeconds = 180f;
        [Min(10)] public float huntingSeconds = 240f;
        [Min(10)] public float bossSeconds = 120f;

        public bool persistAcrossScenes;

        public GamePhase Phase { get; private set; }
            = GamePhase.Explore;

        public GamePhase LastPlayablePhase { get; private set; }
            = GamePhase.Explore;

        public FailReason LastFailReason { get; private set; }
            = FailReason.None;

        public bool QuestAccepted { get; private set; }
        public bool SpecialGunUnlocked { get; private set; }

        public bool BossPortalActive =>
            Phase == GamePhase.Hunting && SpecialGunUnlocked;

        public int Kills { get; private set; }
        public int Gems { get; private set; }
        public int GemsCollectedTotal { get; private set; }
        public float TimeLeft { get; private set; }

        public bool HuntingComplete => Kills >= requiredKills;

        public bool ExplorationStarted =>
            Phase == GamePhase.Explore && QuestAccepted;

        public bool IsTimerRunning
        {
            get
            {
                if (Phase == GamePhase.Explore)
                    return QuestAccepted;

                if (Phase == GamePhase.Hunting)
                    return !SpecialGunUnlocked;

                return Phase == GamePhase.Boss;
            }
        }

        public PlayerProgressData Progress { get; private set; }
            = new PlayerProgressData();

        public event Action Changed;
        public event Action<GamePhase> PhaseChanged;
        public event Action PlayerEaten;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            TimeLeft = explorationSeconds;

            if (persistAcrossScenes)
                DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            if (!IsTimerRunning)
                return;

            TimeLeft = Mathf.Max(
                0f,
                TimeLeft - Time.deltaTime
            );

            if (TimeLeft <= 0f)
            {
                LastFailReason = FailReason.TimeUp;

                Debug.Log(
                    "[GameManager] 時間結束，挑戰失敗"
                );

                ChangePhase(GamePhase.Lost);
            }
        }

        public void CapturePlayer()
        {
            PlayerCombat combat =
                FindFirstObjectByType<PlayerCombat>();

            Progress.Capture(combat, this);
        }

        public void AcceptQuest()
        {
            if (Phase != GamePhase.Explore || QuestAccepted)
                return;

            QuestAccepted = true;
            TimeLeft = explorationSeconds;

            Debug.Log(
                "[GameManager] 已接受第一關任務"
            );

            NotifyChanged();
        }

        public void CompleteExploration()
        {
            if (Phase != GamePhase.Explore || !QuestAccepted)
                return;

            CapturePlayer();

            TimeLeft = huntingSeconds;
            LastFailReason = FailReason.None;

            ChangePhase(GamePhase.Hunting);

            Debug.Log(
                "[GameManager] 第一關完成，進入第二關"
            );
        }

        public void RegisterKill()
        {
            if (Phase != GamePhase.Hunting || HuntingComplete)
                return;

            Kills++;

            Debug.Log(
                "[GameManager] 擊殺動物：" +
                Kills + "/" + requiredKills
            );

            NotifyChanged();
            CheckHuntingCompletion();
        }

        public void AddGems(int amount)
        {
            if (Phase != GamePhase.Hunting || amount <= 0)
                return;

            Gems += amount;
            GemsCollectedTotal += amount;

            NotifyChanged();
            CheckHuntingCompletion();
        }

        private void CheckHuntingCompletion()
        {
            if (Phase == GamePhase.Hunting &&
                HuntingComplete &&
                GemsCollectedTotal >= requiredCollectedGems)
            {
                TryUnlockSpecialGun();
            }
        }

        public bool TryUnlockSpecialGun()
        {
            if (Phase != GamePhase.Hunting ||
                !HuntingComplete ||
                GemsCollectedTotal < requiredCollectedGems)
            {
                return false;
            }

            if (SpecialGunUnlocked)
                return true;

            SpecialGunUnlocked = true;

            PlayerCombat combat =
                FindFirstObjectByType<PlayerCombat>();

            if (combat != null)
            {
                combat.UnlockSpecialGun();
                combat.AddReserveAmmo(
                    combat.specialUnlockAmmo
                );
            }

            CapturePlayer();
            NotifyChanged();

            Debug.Log(
                "[GameManager] 第二關完成，" +
                "特殊槍已解鎖，Boss 傳送門開啟"
            );

            return true;
        }

        public bool EnterBossPortal()
        {
            if (!BossPortalActive)
                return false;

            CapturePlayer();

            TimeLeft = bossSeconds;
            LastFailReason = FailReason.None;

            ChangePhase(GamePhase.Boss);

            Debug.Log(
                "[GameManager] 進入第三關 Boss 戰"
            );

            return true;
        }

        public bool TryUnlockBoss()
        {
            return TryUnlockSpecialGun() &&
                   EnterBossPortal();
        }

        public void BossDefeated()
        {
            if (Phase != GamePhase.Boss)
                return;

            LastFailReason = FailReason.None;

            Debug.Log(
                "[GameManager] 熊王已被擊敗"
            );

            ChangePhase(GamePhase.Won);
        }

        public void EatenByBoss()
        {
            if (Phase != GamePhase.Boss)
                return;

            LastFailReason = FailReason.BossCaught;

            // 通知受擊演出系統
            PlayerEaten?.Invoke();

            Debug.Log(
                "[GameManager] 玩家被熊王擊倒"
            );

            ChangePhase(GamePhase.Lost);
        }

        public void RestartPhase()
        {
            GamePhase restart = LastPlayablePhase;

            Phase = restart;
            LastFailReason = FailReason.None;

            TimeLeft =
                restart == GamePhase.Explore
                    ? explorationSeconds
                    : restart == GamePhase.Hunting
                        ? huntingSeconds
                        : bossSeconds;

            if (restart == GamePhase.Explore)
            {
                QuestAccepted = false;
            }

            if (restart == GamePhase.Hunting)
            {
                Kills = 0;
                Gems = 0;
                GemsCollectedTotal = 0;
                SpecialGunUnlocked = false;
            }

            NotifyChanged();
            PhaseChanged?.Invoke(Phase);
        }

        public void ResetRun()
        {
            Phase = GamePhase.Explore;
            LastPlayablePhase = GamePhase.Explore;

            QuestAccepted = false;
            Kills = 0;
            Gems = 0;
            GemsCollectedTotal = 0;

            SpecialGunUnlocked = false;
            LastFailReason = FailReason.None;

            TimeLeft = explorationSeconds;
            Progress = new PlayerProgressData();

            NotifyChanged();
            PhaseChanged?.Invoke(Phase);
        }

        public void NotifyChanged()
        {
            Changed?.Invoke();
        }

        private void ChangePhase(GamePhase phase)
        {
            if (phase == Phase)
                return;

            Phase = phase;

            if (phase == GamePhase.Explore ||
                phase == GamePhase.Hunting ||
                phase == GamePhase.Boss)
            {
                LastPlayablePhase = phase;
            }

            NotifyChanged();
            PhaseChanged?.Invoke(phase);
        }
    }
}
