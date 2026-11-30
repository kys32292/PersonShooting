namespace PesonShooting.SFX
{
    // 2026-11-30: 게임 로직에서는 클립 대신 상황 ID로 요청합니다. 저장 호환성을 위해 기존 번호를 바꾸지 않습니다.
    public enum SfxId
    {
        // 2026-11-30: 기존 WeaponFire ID는 일반탄 발사음으로 사용하며 번호는 유지합니다.
        [UnityEngine.InspectorName("무기 / 일반탄 발사")] WeaponFire = 0,
        [UnityEngine.InspectorName("무기 / 재장전 완료")] WeaponReload = 1,
        [UnityEngine.InspectorName("플레이어 / 피격")] PlayerHit = 2,
        [UnityEngine.InspectorName("플레이어 / 사망")] PlayerDeath = 3,
        [UnityEngine.InspectorName("적 / 피격")] EnemyHit = 4,
        [UnityEngine.InspectorName("적 / 사망")] EnemyDeath = 5,
        [UnityEngine.InspectorName("전투 / 폭발")] Explosion = 6,
        [UnityEngine.InspectorName("카드 / 흡수 완료")] PerkAbsorb = 7,
        [UnityEngine.InspectorName("UI / 버튼 클릭")] UiClick = 8,

        // 2026-11-30: 이동·적 종류·탄종·보스 패턴별 상황을 추가합니다. 기존 0~8 번호는 유지합니다.
        [UnityEngine.InspectorName("플레이어 / 이동 / 플레이어 발걸음")] PlayerMove = 9,
        [UnityEngine.InspectorName("일반 적 / 근접형 (Walker) / 근접형 발걸음")] WalkerMove = 10,
        [UnityEngine.InspectorName("일반 적 / 근접형 (Walker) / 근접형 피격")] WalkerHit = 11,
        [UnityEngine.InspectorName("일반 적 / 근접형 (Walker) / 근접형 공격")] WalkerAttack = 12,
        [UnityEngine.InspectorName("일반 적 / 원거리형 (Spitter) / 원거리형 발걸음")] SpitterMove = 13,
        [UnityEngine.InspectorName("일반 적 / 원거리형 (Spitter) / 원거리형 피격")] SpitterHit = 14,
        [UnityEngine.InspectorName("일반 적 / 원거리형 (Spitter) / 원거리형 공격 발사")] SpitterAttack = 15,
        [UnityEngine.InspectorName("일반 적 / 자폭형 (Bomber) / 자폭형 발걸음")] BomberMove = 16,
        [UnityEngine.InspectorName("일반 적 / 자폭형 (Bomber) / 자폭형 피격")] BomberHit = 17,
        [UnityEngine.InspectorName("일반 적 / 자폭형 (Bomber) / 자폭형 자폭 공격")] BomberAttack = 18,
        [UnityEngine.InspectorName("보스 / 이동과 피격 / 보스 발걸음")] BossMove = 19,
        [UnityEngine.InspectorName("보스 / 이동과 피격 / 보스 피격")] BossHit = 20,
        [UnityEngine.InspectorName("플레이어 공격 / 일반탄 충돌 / 일반탄 충돌")] NormalBulletImpact = 21,
        [UnityEngine.InspectorName("플레이어 공격 / 중력탄 / 중력탄 발사")] GravitonFire = 22,
        [UnityEngine.InspectorName("플레이어 공격 / 중력탄 / 중력탄 충돌")] GravitonImpact = 23,
        [UnityEngine.InspectorName("플레이어 공격 / 유탄 / 유탄 발사")] GrenadeFire = 24,
        [UnityEngine.InspectorName("플레이어 공격 / 유탄 / 유탄 충돌과 폭발")] GrenadeImpact = 25,
        [UnityEngine.InspectorName("플레이어 공격 / 폭발탄 / 폭발탄 발사")] ExplosiveFire = 26,
        [UnityEngine.InspectorName("플레이어 공격 / 폭발탄 / 폭발탄 충돌과 폭발")] ExplosiveImpact = 27,
        [UnityEngine.InspectorName("플레이어 공격 / 관통탄 / 관통탄 발사")] PiercingFire = 28,
        [UnityEngine.InspectorName("플레이어 공격 / 관통탄 / 관통탄 명중")] PiercingImpact = 29,
        [UnityEngine.InspectorName("플레이어 공격 / 유도탄 / 유도탄 발사")] HomingFire = 30,
        [UnityEngine.InspectorName("플레이어 공격 / 유도탄 / 유도탄 충돌")] HomingImpact = 31,
        [UnityEngine.InspectorName("플레이어 특수 공격 / 화염의 고리 / 화염의 고리 생성")] FireRingActivate = 32,
        [UnityEngine.InspectorName("플레이어 특수 공격 / 화염의 고리 / 화염의 고리 명중")] FireRingHit = 33,
        [UnityEngine.InspectorName("보스 패턴 1 / 장판 / 장판 시전 준비")] BossZoneCast = 34,
        [UnityEngine.InspectorName("보스 패턴 1 / 장판 / 장판 위치 경고")] BossZoneWarning = 35,
        [UnityEngine.InspectorName("보스 패턴 1 / 장판 / 장판 분출")] BossZoneErupt = 36,
        [UnityEngine.InspectorName("보스 패턴 2 / 돌진 / 돌진 준비")] BossDashWindup = 37,
        [UnityEngine.InspectorName("보스 패턴 2 / 돌진 / 돌진 시작")] BossDashStart = 38,
        [UnityEngine.InspectorName("보스 패턴 2 / 돌진 / 돌진 벽 충돌")] BossDashWallImpact = 39,
        [UnityEngine.InspectorName("보스 패턴 3 / 투사체 / 투사체 발사 준비")] BossProjectileWindup = 40,
        [UnityEngine.InspectorName("보스 패턴 3 / 투사체 / 투사체 일제 발사")] BossProjectileFire = 41,
        [UnityEngine.InspectorName("보스 패턴 3 / 투사체 / 투사체 충돌")] BossProjectileImpact = 42,

        // 2026-11-30: 메뉴 클릭음은 카드 선택음과 독립적으로 교체하며 기존 상황 번호는 유지합니다.
        [UnityEngine.InspectorName("메뉴 / 타이틀과 설정 버튼 클릭")] MenuClick = 43
    }
}
