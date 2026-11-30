using UnityEngine;

namespace PesonShooting.SFX
{
    // 2026-11-30: 씬에 매니저를 배치하지 않고 VfxService처럼 상황 ID로 호출하는 단발 효과음 창구입니다.
    public static class SfxService
    {
        private const string ConfigPath = "SFX/SfxConfig";
        private static SfxConfig config;
        private static bool configLoaded;

        // 2026-11-30: 도메인 재로드를 꺼도 이전 플레이의 에셋 캐시와 누락 상태를 다음 플레이로 넘기지 않습니다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            config = null;
            configLoaded = false;
        }

        // 2026-11-30: UI와 플레이어 알림처럼 발생 위치에 관계없이 들려야 하는 소리를 2D로 재생합니다.
        public static void Play(SfxId id)
        {
            PlayInternal(id, Vector3.zero, false);
        }

        // 2026-11-30: 적 피격과 폭발처럼 발생 위치가 있는 소리는 Config의 공간음 설정을 사용합니다.
        public static void Play(SfxId id, Vector3 position)
        {
            PlayInternal(id, position, true);
        }

        // 2026-11-30: 씬을 바꾸는 알림·시작 클릭은 끝까지 유지합니다. 종료 버튼은 반환된 실시간 길이만큼 기다릴 수 있습니다.
        public static float PlayPersistent(SfxId id)
        {
            return PlayInternal(id, Vector3.zero, false, true);
        }

        // 2026-11-30: 게임에서 요청한 상황에 유효한 클립이 있을 때만 임시 재생기를 만듭니다.
        private static float PlayInternal(SfxId id, Vector3 position, bool usePosition, bool persistAcrossScenes = false)
        {
            if (!Application.isPlaying || !LoadConfig()
                || !config.TryGetEntry(id, out SfxConfig.Entry entry)
                || !entry.TryGetRandomClip(out AudioClip clip)) return 0f;

            // 2026-11-30: 호출마다 독립 재생기를 만들어 같은 ID도 겹쳐 재생합니다. 대기열과 중복 억제는 사용하지 않습니다.
            var instance = new GameObject($"SFX - {id}");
            // 2026-11-30: 지정한 알림음만 씬 전환에서 보호하고 재생 종료 후에는 기존 SfxPlayback이 정리합니다.
            if (persistAcrossScenes) Object.DontDestroyOnLoad(instance);
            instance.transform.position = position;
            AudioSource source = instance.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.clip = clip;
            source.volume = Mathf.Clamp01(entry.volume);
            source.pitch = Mathf.Clamp(entry.pitch, 0.1f, 3f);
            source.spatialBlend = usePosition ? Mathf.Clamp01(entry.spatialBlend) : 0f;
            source.minDistance = Mathf.Max(0.01f, entry.minDistance);
            source.maxDistance = Mathf.Max(source.minDistance + 0.01f, entry.maxDistance);
            source.rolloffMode = AudioRolloffMode.Linear;
            // 2026-11-30: 고정 위치의 단발음이므로 이동에 따른 도플러 음높이 변화는 사용하지 않습니다.
            source.dopplerLevel = 0f;
            source.Play();
            instance.AddComponent<SfxPlayback>().Initialize(source);
            // 2026-11-30: 음높이 설정에 따른 실제 재생 길이를 반환하며 설정 누락·비활성화는 위에서 0을 반환합니다.
            return clip.length / source.pitch;
        }

        // 2026-11-30: Resources의 기본 Config를 한 번만 읽으며 에셋 자체가 없을 때만 한 번 경고합니다.
        private static bool LoadConfig()
        {
            if (!configLoaded)
            {
                config = Resources.Load<SfxConfig>(ConfigPath);
                configLoaded = true;
                if (config == null)
                    Debug.LogWarning("[SFX] Resources/SFX/SfxConfig.asset을 찾지 못했습니다.");
            }
            return config != null;
        }
    }
}
