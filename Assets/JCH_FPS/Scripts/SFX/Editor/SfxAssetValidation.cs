using System;
using UnityEditor;
using UnityEngine;

namespace PesonShooting.SFX.Editor
{
    // 2026-11-30: Unity에서 실제로 임포트한 클립과 Resources 설정을 검사하는 재사용 가능한 도구입니다.
    public static class SfxAssetValidation
    {
        [MenuItem("Tools/SFX/제작 효과음 설정 검사")]
        public static void Validate()
        {
            SfxConfig config = Resources.Load<SfxConfig>("SFX/SfxConfig");
            if (config == null) throw new InvalidOperationException("SFX Config를 불러오지 못했습니다.");
            int clipCount = 0;
            UnityEngine.Random.State previousRandom = UnityEngine.Random.state;
            try
            {
                // 2026-11-30: 모든 ID가 실제 오디오 에셋으로 연결됐는지와 기본 포맷·길이·재생 가능 상태를 확인합니다.
                foreach (SfxId id in Enum.GetValues(typeof(SfxId)))
                {
                    if (!config.TryGetEntry(id, out SfxConfig.Entry entry) || !entry.TryGetRandomClip(out _))
                        throw new InvalidOperationException($"효과음 설정 누락: {id}");
                    foreach (AudioClip clip in entry.clips)
                    {
                        if (clip == null || clip.channels != 1 || clip.frequency != 48000 || clip.length <= 0f)
                            throw new InvalidOperationException($"잘못된 오디오 임포트: {id}");
                        clipCount++;
                    }
                }
                if (config.TryGetEntry((SfxId)(-1), out _))
                    throw new InvalidOperationException("미등록 ID가 설정으로 연결됐습니다.");

                // 2026-11-30: 빈 목록·비활성화·빈 후보가 섞인 목록의 안전한 선택 동작을 검증합니다.
                var testEntry = new SfxConfig.Entry();
                if (testEntry.TryGetRandomClip(out _)) throw new InvalidOperationException("빈 목록 재생 오류");
                config.TryGetEntry(SfxId.WeaponFire, out SfxConfig.Entry fire);
                testEntry.clips = new[] { null, fire.clips[0], null };
                if (!testEntry.TryGetRandomClip(out AudioClip selected) || selected != fire.clips[0])
                    throw new InvalidOperationException("빈 후보 제외 선택 오류");
                testEntry.enabled = false;
                if (testEntry.TryGetRandomClip(out _)) throw new InvalidOperationException("비활성화 재생 오류");
                testEntry.clips = null;
                testEntry.enabled = true;
                if (testEntry.TryGetRandomClip(out _)) throw new InvalidOperationException("null 목록 처리 오류");
                if (config.BgmClip != null) throw new InvalidOperationException("시험 적용에 BGM이 지정됐습니다.");
                Debug.Log($"[SFX 검증 통과] {Enum.GetValues(typeof(SfxId)).Length}개 상황 / {clipCount}개 임포트 클립, 선택 경계 조건 정상, BGM 미지정");
            }
            finally
            {
                UnityEngine.Random.state = previousRandom;
            }
        }

        // 2026-11-30: 배치 검증은 성공/실패 종료 코드를 반환해 자동 검사에서도 누락을 감지할 수 있게 합니다.
        public static void RunBatch()
        {
            try
            {
                Validate();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }
    }
}
