using UnityEngine;

namespace PesonShooting.SFX
{
    // 2026-11-30: 효과음과 독립된 2D 배경음악 창구입니다. 명시적으로 Play를 호출해야 시작합니다.
    public static class BgmService
    {
        private static AudioSource source;

        // 2026-11-30: 도메인 재로드를 꺼도 이전 플레이의 재생기 참조를 재사용하지 않습니다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState()
        {
            source = null;
        }

        // 2026-11-30: 같은 곡의 중복 요청은 재생 위치를 유지하고, 다른 곡으로 설정을 바꾸면 새 곡을 시작합니다.
        public static void Play()
        {
            if (!Application.isPlaying) return;
            SfxConfig config = Resources.Load<SfxConfig>("SFX/SfxConfig");
            if (config == null || config.BgmClip == null) return;

            if (source == null)
            {
                var instance = new GameObject("BGM - Persistent Player");
                Object.DontDestroyOnLoad(instance);
                source = instance.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 0f;
                // 2026-11-30: 동시 재생 한도에 도달해도 일반 효과음보다 배경음악을 우선하도록 설정합니다.
                source.priority = 0;
            }

            source.volume = Mathf.Clamp01(config.BgmVolume);
            if (source.clip == config.BgmClip && (source.isPlaying || AudioListener.pause
                || source.clip.loadState == AudioDataLoadState.Loading)) return;
            source.clip = config.BgmClip;
            source.Play();
        }

        // 2026-11-30: 호출자가 배경음악을 끝낼 때만 정지하고 영속 오브젝트까지 정리합니다.
        public static void Stop()
        {
            if (source == null) return;
            source.Stop();
            Object.Destroy(source.gameObject);
            source = null;
        }
    }
}
