using System;
using UnityEngine;

namespace PesonShooting.SFX
{
    // 2026-11-30: VFX처럼 상황별 설정을 한 에셋에서 관리합니다. 자동 로드 경로는 Resources/SFX/SfxConfig입니다.
    [CreateAssetMenu(fileName = "SfxConfig", menuName = "SFX/효과음 설정")]
    public sealed class SfxConfig : ScriptableObject
    {
        // 2026-11-30: 한 상황에 여러 클립을 넣으면 비어 있지 않은 클립 중 하나를 무작위로 선택합니다.
        [Serializable]
        public sealed class Entry
        {
            [Header("재생 여부와 효과음 파일")]
            [InspectorName("효과음 사용"), Tooltip("끄면 이 상황의 효과음 요청을 건너뜁니다.")]
            public bool enabled = true;
            [InspectorName("효과음 후보 목록"), Tooltip("AudioClip을 넣으세요. 여러 개면 무작위 재생하며, 빈 칸과 빈 목록은 건너뜁니다.")]
            public AudioClip[] clips = Array.Empty<AudioClip>();

            [Header("소리 크기와 높낮이")]
            [InspectorName("음량"), Tooltip("이 상황의 기본 음량입니다. 게임의 기존 전체 음량 설정도 함께 적용됩니다."), Range(0f, 1f)]
            public float volume = 1f;
            [InspectorName("재생 음높이"), Tooltip("1은 원본 속도와 높이입니다. 값을 올리면 빠르고 높게 재생됩니다."), Range(0.1f, 3f)]
            public float pitch = 1f;

            [Header("위치를 전달한 호출의 공간음 설정")]
            [InspectorName("공간음 비율"), Tooltip("위치를 전달한 Play 호출에 적용합니다. 0은 2D, 1은 완전한 3D입니다. 위치 없는 호출은 항상 2D입니다."), Range(0f, 1f)]
            public float spatialBlend = 1f;
            [InspectorName("최대 음량 거리"), Tooltip("이 거리 안에서는 거리로 인한 감쇠 없이 들립니다. 월드 단위입니다."), Min(0.01f)]
            public float minDistance = 1f;
            [InspectorName("들리는 최대 거리"), Tooltip("선형 감쇠로 이 거리에서 음량이 0이 됩니다. 최대 음량 거리보다 크게 설정하세요."), Min(0.02f)]
            public float maxDistance = 30f;

            // 2026-11-30: 빈 칸이 섞여 있어도 유효한 후보를 같은 확률로 뽑으며, 재생마다 목록을 할당하지 않습니다.
            public bool TryGetRandomClip(out AudioClip clip)
            {
                clip = null;
                if (!enabled || clips == null) return false;
                int count = 0;
                foreach (AudioClip candidate in clips)
                {
                    if (candidate != null && UnityEngine.Random.Range(0, ++count) == 0)
                        clip = candidate;
                }
                return clip != null;
            }
        }

        // 2026-11-30: 기본 상황을 고정된 한국어 그룹으로 제공해 ID를 따로 외우지 않고 설정할 수 있게 합니다.
        // 2026-11-30: 기존 발사 설정을 일반탄용으로 안내하며 저장 필드와 상황 ID는 유지합니다.
        [Header("무기 / 일반탄 발사와 재장전")]
        [SerializeField, InspectorName("일반탄 발사 순간"), Tooltip("일반탄이 발사되는 순간 총구에서 사용할 소리입니다. 특수탄 발사음은 탄종별 항목에서 지정합니다.")]
        private Entry weaponFire = new Entry();
        [SerializeField, InspectorName("재장전 완료"), Tooltip("탄약 보충이 끝났을 때 사용할 소리입니다.")]
        private Entry weaponReload = new Entry();

        [Header("플레이어 / 피해와 사망")]
        [SerializeField, InspectorName("플레이어 피격"), Tooltip("플레이어가 피해를 받았을 때 사용할 소리입니다.")]
        private Entry playerHit = new Entry { spatialBlend = 0f };
        [SerializeField, InspectorName("플레이어 사망"), Tooltip("플레이어 사망 처리 시 사용할 소리입니다.")]
        private Entry playerDeath = new Entry { spatialBlend = 0f };

        // 2026-11-30: 기존 공통 설정도 보존합니다. 종류별 설정과 자동 동시 재생하거나 빈 설정의 대체음으로 쓰지 않습니다.
        [Header("적 / 공통 명중과 처치")]
        [SerializeField, InspectorName("공통 적 피격"), Tooltip("기존 EnemyHit ID로 직접 요청할 때 쓰는 공통음입니다. 종류별 피격음과 자동으로 겹쳐 재생하거나 대체하지 않습니다.")]
        private Entry enemyHit = new Entry();
        [SerializeField, InspectorName("적 사망"), Tooltip("적을 처치한 위치에서 사용할 소리입니다.")]
        private Entry enemyDeath = new Entry();

        [Header("전투 / 폭발")]
        [SerializeField, InspectorName("공통 폭발"), Tooltip("폭발이 발생한 위치에서 사용할 공통 효과음입니다.")]
        private Entry explosion = new Entry();

        [Header("성장 / 카드 흡수")]
        [SerializeField, InspectorName("카드 흡수 완료"), Tooltip("카드가 흡수되어 강화가 적용되는 순간에 사용할 소리입니다.")]
        private Entry perkAbsorb = new Entry { spatialBlend = 0f };

        [Header("UI / 버튼 조작")]
        // 2026-11-30: 기존 카드 선택음과 새 메뉴 클릭음의 사용 위치를 구분합니다.
        [SerializeField, InspectorName("버튼 클릭"), Tooltip("현재 카드 선택 버튼에서 사용하는 소리입니다. 타이틀·설정 조작음은 메뉴 / 타이틀과 설정 버튼의 전용 항목에서 지정합니다.")]
        private Entry uiClick = new Entry { spatialBlend = 0f };

        // 2026-11-30: 타이틀·설정 조작음을 카드 선택음과 분리하고 Inspector에서 사용 위치를 바로 확인합니다.
        [Header("메뉴 / 타이틀과 설정 버튼")]
        [SerializeField, InspectorName("메뉴 버튼 클릭"), Tooltip("타이틀의 시작·설정·종료, 타이틀 설정창의 ESC 닫기, 공용 설정창의 닫기·전체화면 토글에 사용합니다. 시작음은 씬 전환 후에도 이어지고 종료는 이 소리가 끝난 뒤 처리합니다. 카드 선택음은 UI / 버튼 조작에서 별도 지정합니다.")]
        private Entry menuClick = new Entry { spatialBlend = 0f };

        // 2026-11-30: 플레이어 / 이동의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("플레이어 / 이동")]
        [SerializeField, InspectorName("플레이어 발걸음"), Tooltip("플레이어의 발이 바닥에 닿는 순간 한 번 재생할 이동음입니다. Update에서 매 프레임 호출하지 않습니다.")]
        private Entry playerMove = new Entry { spatialBlend = 0f };

        // 2026-11-30: 일반 적 / 근접형 (Walker)의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("일반 적 / 근접형 (Walker)")]
        // 2026-11-30: 레퍼런스 이동음과 지네형 다리 마찰 후보를 Inspector에서 구분할 수 있게 안내합니다.
        [SerializeField, InspectorName("근접형 기어가는 이동음"), Tooltip("근접형 적의 이동 거리에 따라 적 위치에서 재생합니다. WalkerMove는 레퍼런스 기반, WalkerMove_Centipede는 여러 다리의 접촉을 겹친 지네형 편집 후보입니다. 후보 중 하나를 무작위로 재생합니다.")]
        private Entry walkerMove = new Entry();
        [SerializeField, InspectorName("근접형 피격"), Tooltip("근접형 적이 피해를 받는 순간 사용할 소리입니다.")]
        private Entry walkerHit = new Entry();
        [SerializeField, InspectorName("근접형 공격"), Tooltip("근접형 적이 근접 공격을 실행하는 순간 사용할 소리입니다.")]
        private Entry walkerAttack = new Entry();

        // 2026-11-30: 일반 적 / 원거리형 (Spitter)의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("일반 적 / 원거리형 (Spitter)")]
        [SerializeField, InspectorName("원거리형 발걸음"), Tooltip("원거리형 적의 발걸음마다 적 위치에서 재생할 소리입니다.")]
        private Entry spitterMove = new Entry();
        [SerializeField, InspectorName("원거리형 피격"), Tooltip("원거리형 적이 피해를 받는 순간 사용할 소리입니다.")]
        private Entry spitterHit = new Entry();
        [SerializeField, InspectorName("원거리형 공격 발사"), Tooltip("원거리형 적이 투사체를 발사하는 순간 사용할 소리입니다.")]
        private Entry spitterAttack = new Entry();

        // 2026-11-30: 일반 적 / 자폭형 (Bomber)의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("일반 적 / 자폭형 (Bomber)")]
        [SerializeField, InspectorName("자폭형 발걸음"), Tooltip("자폭형 적이 이동할 때 발걸음마다 재생할 소리입니다.")]
        private Entry bomberMove = new Entry();
        [SerializeField, InspectorName("자폭형 피격"), Tooltip("자폭형 적이 피해를 받는 순간 사용할 소리입니다.")]
        private Entry bomberHit = new Entry();
        [SerializeField, InspectorName("자폭형 자폭 공격"), Tooltip("자폭형 적이 폭발하는 순간 사용할 전용 소리입니다.")]
        private Entry bomberAttack = new Entry();

        // 2026-11-30: 보스 / 이동과 피격의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("보스 / 이동과 피격")]
        [SerializeField, InspectorName("보스 발걸음"), Tooltip("보스 추적 중 발걸음마다 보스 위치에서 재생할 소리입니다.")]
        private Entry bossMove = new Entry();
        [SerializeField, InspectorName("보스 피격"), Tooltip("보스가 피해를 받는 순간 사용할 소리입니다.")]
        private Entry bossHit = new Entry();

        // 2026-11-30: 플레이어 공격 / 일반탄 충돌의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("플레이어 공격 / 일반탄 충돌")]
        [SerializeField, InspectorName("일반탄 충돌"), Tooltip("일반탄이 적이나 벽에 충돌하는 순간 사용할 소리입니다. 일반탄 발사음은 기존 발사 순간 항목에서 지정합니다.")]
        private Entry normalBulletImpact = new Entry();

        // 2026-11-30: 플레이어 공격 / 중력탄의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("플레이어 공격 / 중력탄")]
        [SerializeField, InspectorName("중력탄 발사"), Tooltip("중력탄이 생성되는 순간 총구에서 사용할 소리입니다.")]
        private Entry gravitonFire = new Entry();
        [SerializeField, InspectorName("중력탄 충돌"), Tooltip("중력탄이 충돌하고 중력장이 생성되는 순간 사용할 단발음입니다. 중력장 유지 반복음은 포함하지 않습니다.")]
        private Entry gravitonImpact = new Entry();

        // 2026-11-30: 플레이어 공격 / 유탄의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("플레이어 공격 / 유탄")]
        [SerializeField, InspectorName("유탄 발사"), Tooltip("유탄이 발사되는 순간 총구에서 사용할 소리입니다.")]
        private Entry grenadeFire = new Entry();
        [SerializeField, InspectorName("유탄 충돌과 폭발"), Tooltip("유탄이 충돌하거나 수명이 끝나 폭발하는 순간 사용할 소리입니다.")]
        private Entry grenadeImpact = new Entry();

        // 2026-11-30: 플레이어 공격 / 폭발탄의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("플레이어 공격 / 폭발탄")]
        [SerializeField, InspectorName("폭발탄 발사"), Tooltip("폭발탄이 발사되는 순간 총구에서 사용할 소리입니다.")]
        private Entry explosiveFire = new Entry();
        [SerializeField, InspectorName("폭발탄 충돌과 폭발"), Tooltip("폭발탄이 충돌해 폭발하는 순간 사용할 소리입니다.")]
        private Entry explosiveImpact = new Entry();

        // 2026-11-30: 플레이어 공격 / 관통탄의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("플레이어 공격 / 관통탄")]
        [SerializeField, InspectorName("관통탄 발사"), Tooltip("관통탄이 발사되는 순간 총구에서 사용할 소리입니다.")]
        private Entry piercingFire = new Entry();
        [SerializeField, InspectorName("관통탄 명중"), Tooltip("관통탄이 적 하나에 명중할 때마다 사용할 소리입니다. 여러 적을 관통하면 여러 번 요청할 수 있습니다.")]
        private Entry piercingImpact = new Entry();

        // 2026-11-30: 플레이어 공격 / 유도탄의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("플레이어 공격 / 유도탄")]
        [SerializeField, InspectorName("유도탄 발사"), Tooltip("유도탄이 발사되는 순간 총구에서 사용할 소리입니다.")]
        private Entry homingFire = new Entry();
        [SerializeField, InspectorName("유도탄 충돌"), Tooltip("유도탄이 적이나 벽에 충돌하는 순간 사용할 소리입니다.")]
        private Entry homingImpact = new Entry();

        // 2026-11-30: 플레이어 특수 공격 / 화염의 고리의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("플레이어 특수 공격 / 화염의 고리")]
        [SerializeField, InspectorName("화염의 고리 생성"), Tooltip("탄환 형태가 아닌 화염의 고리가 생성되는 순간 사용할 단발음입니다.")]
        private Entry fireRingActivate = new Entry();
        [SerializeField, InspectorName("화염의 고리 명중"), Tooltip("공전하는 화염의 고리가 적에게 피해를 주는 순간 사용할 단발음입니다.")]
        private Entry fireRingHit = new Entry();

        // 2026-11-30: 보스 패턴 1 / 장판의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("보스 패턴 1 / 장판")]
        [SerializeField, InspectorName("장판 시전 준비"), Tooltip("보스가 장판 시전을 시작하는 순간 보스 위치에서 사용할 소리입니다.")]
        private Entry bossZoneCast = new Entry();
        [SerializeField, InspectorName("장판 위치 경고"), Tooltip("개별 장판의 경고가 시작되는 순간 장판 위치에서 사용할 소리입니다.")]
        private Entry bossZoneWarning = new Entry();
        [SerializeField, InspectorName("장판 분출"), Tooltip("개별 장판이 분출해 피해 판정이 활성화되는 순간 사용할 소리입니다.")]
        private Entry bossZoneErupt = new Entry();

        // 2026-11-30: 보스 패턴 2 / 돌진의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("보스 패턴 2 / 돌진")]
        [SerializeField, InspectorName("돌진 준비"), Tooltip("보스가 돌진을 준비하는 순간 사용할 소리입니다.")]
        private Entry bossDashWindup = new Entry();
        [SerializeField, InspectorName("돌진 시작"), Tooltip("보스가 실제 돌진을 시작하는 순간 사용할 단발음입니다. 보스를 따라가는 지속음은 포함하지 않습니다.")]
        private Entry bossDashStart = new Entry();
        [SerializeField, InspectorName("돌진 벽 충돌"), Tooltip("돌진 중 벽에 부딪혀 경직되는 순간 사용할 소리입니다.")]
        private Entry bossDashWallImpact = new Entry();

        // 2026-11-30: 보스 패턴 3 / 투사체의 상황을 개별 클립 설정으로 분리합니다. 게임의 해당 동작에서 전용 ID로 호출합니다.
        [Header("보스 패턴 3 / 투사체")]
        [SerializeField, InspectorName("투사체 발사 준비"), Tooltip("보스가 투사체 공격을 준비하는 순간 사용할 소리입니다.")]
        private Entry bossProjectileWindup = new Entry();
        [SerializeField, InspectorName("투사체 일제 발사"), Tooltip("보스의 부채꼴 투사체 한 묶음을 발사할 때 사용할 소리입니다. 투사체 한 발마다 호출할지는 연결 단계에서 결정합니다.")]
        private Entry bossProjectileFire = new Entry();
        [SerializeField, InspectorName("투사체 충돌"), Tooltip("보스 투사체가 충돌하는 순간 해당 위치에서 사용할 소리입니다.")]
        private Entry bossProjectileImpact = new Entry();


        // 2026-11-30: BGM은 단발 효과음과 분리된 한 개의 반복 재생기로 재생하며, 클립을 넣기 전에는 시작하지 않습니다.
        [Header("BGM / 씬 전환에도 이어지는 배경음악")]
        [SerializeField, InspectorName("배경음악 파일"), Tooltip("BgmService.Play()로 시작할 반복 음악입니다. 비워 두면 재생하지 않으며 자동 시작도 하지 않습니다.")]
        private AudioClip bgmClip;
        [SerializeField, InspectorName("배경음악 음량"), Tooltip("효과음과 별개로 조절하는 BGM 기본 음량입니다. 기존 전체 음량 설정도 적용됩니다."), Range(0f, 1f)]
        private float bgmVolume = 0.5f;

        // 2026-11-30: BGM 재생 창구에는 필요한 클립과 음량만 읽기 전용으로 제공합니다.
        public AudioClip BgmClip => bgmClip;
        public float BgmVolume => bgmVolume;

        // 2026-11-30: 알 수 없는 ID와 비어 있는 설정은 호출자가 안전하게 건너뛸 수 있도록 실패로 반환합니다.
        public bool TryGetEntry(SfxId id, out Entry entry)
        {
            switch (id)
            {
                case SfxId.WeaponFire: entry = weaponFire; break;
                case SfxId.WeaponReload: entry = weaponReload; break;
                case SfxId.PlayerHit: entry = playerHit; break;
                case SfxId.PlayerDeath: entry = playerDeath; break;
                case SfxId.EnemyHit: entry = enemyHit; break;
                case SfxId.EnemyDeath: entry = enemyDeath; break;
                case SfxId.Explosion: entry = explosion; break;
                case SfxId.PerkAbsorb: entry = perkAbsorb; break;
                case SfxId.UiClick: entry = uiClick; break;
                // 2026-11-30: 메뉴 요청은 독립된 2D 클릭 설정을 사용합니다.
                case SfxId.MenuClick: entry = menuClick; break;
                // 2026-11-30: 각 상황 ID를 전용 설정으로 연결하며 공통음과 자동으로 중복 재생하지 않습니다.
                case SfxId.PlayerMove: entry = playerMove; break;
                case SfxId.WalkerMove: entry = walkerMove; break;
                case SfxId.WalkerHit: entry = walkerHit; break;
                case SfxId.WalkerAttack: entry = walkerAttack; break;
                case SfxId.SpitterMove: entry = spitterMove; break;
                case SfxId.SpitterHit: entry = spitterHit; break;
                case SfxId.SpitterAttack: entry = spitterAttack; break;
                case SfxId.BomberMove: entry = bomberMove; break;
                case SfxId.BomberHit: entry = bomberHit; break;
                case SfxId.BomberAttack: entry = bomberAttack; break;
                case SfxId.BossMove: entry = bossMove; break;
                case SfxId.BossHit: entry = bossHit; break;
                case SfxId.NormalBulletImpact: entry = normalBulletImpact; break;
                case SfxId.GravitonFire: entry = gravitonFire; break;
                case SfxId.GravitonImpact: entry = gravitonImpact; break;
                case SfxId.GrenadeFire: entry = grenadeFire; break;
                case SfxId.GrenadeImpact: entry = grenadeImpact; break;
                case SfxId.ExplosiveFire: entry = explosiveFire; break;
                case SfxId.ExplosiveImpact: entry = explosiveImpact; break;
                case SfxId.PiercingFire: entry = piercingFire; break;
                case SfxId.PiercingImpact: entry = piercingImpact; break;
                case SfxId.HomingFire: entry = homingFire; break;
                case SfxId.HomingImpact: entry = homingImpact; break;
                case SfxId.FireRingActivate: entry = fireRingActivate; break;
                case SfxId.FireRingHit: entry = fireRingHit; break;
                case SfxId.BossZoneCast: entry = bossZoneCast; break;
                case SfxId.BossZoneWarning: entry = bossZoneWarning; break;
                case SfxId.BossZoneErupt: entry = bossZoneErupt; break;
                case SfxId.BossDashWindup: entry = bossDashWindup; break;
                case SfxId.BossDashStart: entry = bossDashStart; break;
                case SfxId.BossDashWallImpact: entry = bossDashWallImpact; break;
                case SfxId.BossProjectileWindup: entry = bossProjectileWindup; break;
                case SfxId.BossProjectileFire: entry = bossProjectileFire; break;
                case SfxId.BossProjectileImpact: entry = bossProjectileImpact; break;
                default: entry = null; break;
            }
            return entry != null;
        }
    }
}
