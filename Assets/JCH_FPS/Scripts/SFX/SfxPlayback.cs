using UnityEngine;

namespace PesonShooting.SFX
{
    // 2026-11-30: 단발음의 임시 오브젝트를 재생 종료 후 정리합니다. 수동으로 씬에 붙이지 않습니다.
    [AddComponentMenu("")]
    [RequireComponent(typeof(AudioSource))]
    public sealed class SfxPlayback : MonoBehaviour
    {
        private AudioSource source;

        // 2026-11-30: Service에서 생성한 재생기를 전달받아 실제 재생 상태를 추적합니다.
        internal void Initialize(AudioSource audioSource)
        {
            source = audioSource;
        }

        // 2026-11-30: timeScale 기반 예약 삭제를 피하고, 리스너 일시정지와 비동기 로딩 중에는 소리를 보존합니다.
        private void Update()
        {
            if (source == null || source.clip == null)
            {
                Destroy(gameObject);
                return;
            }
            if (AudioListener.pause || source.clip.loadState == AudioDataLoadState.Loading) return;
            if (!source.isPlaying) Destroy(gameObject);
        }
    }
}
