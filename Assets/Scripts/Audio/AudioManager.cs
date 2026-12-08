
using UnityEngine;

namespace ForestAdventure
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Sources")]
        public AudioSource source;
        public AudioSource bgmSource;

        [Header("Volume Settings")]
        [Range(0f, 1f)]
        public float sfxVolume = 0.8f;

        [Range(0f, 1f)]
        public float bgmVolume = 0.4f;

        [Header("Background Music")]
        public AudioClip exploreBGM;
        public AudioClip huntingBGM;
        public AudioClip bossBGM;
        public AudioClip victoryBGM;
        public AudioClip defeatBGM;

        [Header("Combat Sounds")]
        public AudioClip shotClip;
        public AudioClip specialShotClip;
        public AudioClip punchClip;
        public AudioClip reloadClip;
        public AudioClip hitClip;

        [Header("Pickup Sounds")]
        public AudioClip gemPickupClip;
        public AudioClip ammoPickupClip;
        public AudioClip gunPickupClip;

        [Header("Enemy Sounds")]
        public AudioClip enemyHurtClip;
        public AudioClip enemyDeathClip;

        [Header("Boss Sounds")]
        public AudioClip bossRoarClip;
        public AudioClip bossChargeClip;
        public AudioClip bossHurtClip;
        public AudioClip bossDeathClip;
        public AudioClip eatenClip;

        [Header("UI Sounds")]
        public AudioClip buttonClickClip;
        public AudioClip stageClearClip;
        public AudioClip specialUnlockClip;

        private GameManager gm;
        private AudioClip currentBGM;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            // 原本的音效播放器
            if (source == null)
                source = GetComponent<AudioSource>();

            if (source == null)
                source = gameObject.AddComponent<AudioSource>();

            // 新增背景音樂播放器
            if (bgmSource == null || bgmSource == source)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
            }

            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;

            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f;

            source.volume = 1f;
            bgmSource.volume = bgmVolume;
        }

        private void Start()
        {
            gm = GameManager.Instance;

            if (gm != null)
            {
                gm.PhaseChanged += OnPhaseChanged;
                OnPhaseChanged(gm.Phase);
            }
        }

        private void Update()
        {
            if (source != null)
                source.volume = 1f;

            if (bgmSource != null)
                bgmSource.volume = bgmVolume;

            // 如果 GameManager 較晚初始化，重新連接
            if (gm == null && GameManager.Instance != null)
            {
                gm = GameManager.Instance;
                gm.PhaseChanged += OnPhaseChanged;
                OnPhaseChanged(gm.Phase);
            }
        }

        private void OnDestroy()
        {
            if (gm != null)
                gm.PhaseChanged -= OnPhaseChanged;

            if (Instance == this)
                Instance = null;
        }

        // ===========================
        // 一般音效
        // ===========================

        public void Play(AudioClip clip)
        {
            if (clip == null || source == null)
                return;

            source.PlayOneShot(clip, sfxVolume);
        }

        // ===========================
        // 背景音樂
        // ===========================

        public void PlayBGM(AudioClip clip, bool loop = true)
        {
            if (bgmSource == null)
                return;

            if (clip == null)
            {
                StopBGM();
                return;
            }

            // 相同音樂不重複重新播放
            if (currentBGM == clip && bgmSource.isPlaying)
                return;

            bgmSource.Stop();

            currentBGM = clip;

            bgmSource.clip = clip;
            bgmSource.loop = loop;
            bgmSource.volume = bgmVolume;

            bgmSource.Play();
        }

        public void StopBGM()
        {
            if (bgmSource == null)
                return;

            bgmSource.Stop();
            bgmSource.clip = null;

            currentBGM = null;
        }

        // ===========================
        // 關卡音樂自動切換
        // ===========================

        private void OnPhaseChanged(GamePhase phase)
        {
            switch (phase)
            {
                case GamePhase.Explore:
                    PlayBGM(exploreBGM);
                    break;

                case GamePhase.Hunting:
                    PlayBGM(huntingBGM);
                    break;

                case GamePhase.Boss:
                    PlayBGM(bossBGM);
                    break;

                case GamePhase.Won:
                    PlayBGM(victoryBGM, false);
                    break;

                case GamePhase.Lost:
                    PlayBGM(defeatBGM, false);
                    break;
            }
        }

        // ===========================
        // 武器音效
        // ===========================

        public void Shoot()
        {
            Play(shotClip);
        }

        public void SpecialShoot()
        {
            Play(specialShotClip != null
                ? specialShotClip
                : shotClip);
        }

        public void Punch()
        {
            Play(punchClip);
        }

        public void ReloadSound()
        {
            Play(reloadClip);
        }

        public void Hit()
        {
            Play(hitClip);
        }

        // ===========================
        // 道具音效
        // ===========================

        public void GemCollected()
        {
            Play(gemPickupClip);
        }

        public void AmmoCollected()
        {
            Play(ammoPickupClip);
        }

        public void GunCollected()
        {
            Play(gunPickupClip);
        }

        // ===========================
        // 動物音效
        // ===========================

        public void EnemyHurt()
        {
            Play(enemyHurtClip);
        }

        public void EnemyDied()
        {
            Play(enemyDeathClip);
        }

        // ===========================
        // 熊王音效
        // ===========================

        public void Roar()
        {
            Play(bossRoarClip);
        }

        public void BossCharge()
        {
            Play(bossChargeClip);
        }

        public void BossHurt()
        {
            Play(bossHurtClip);
        }

        public void BossDied()
        {
            Play(bossDeathClip);
        }

        public void Eaten()
        {
            Play(eatenClip);
        }

        // ===========================
        // UI 音效
        // ===========================

        public void ButtonClick()
        {
            Play(buttonClickClip);
        }

        public void StageClear()
        {
            Play(stageClearClip);
        }

        public void SpecialUnlocked()
        {
            Play(specialUnlockClip);
        }
    }
}
