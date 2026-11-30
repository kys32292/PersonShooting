2026-11-30: 교체용 시험 효과음 안내

이 폴더의 WAV 57개는 44개 상황을 위한 시험 음원입니다.
사용자가 Reference/SFX에 제공한 레퍼런스에서 편집한 15개 WAV와 기존 합성 음원이 함께 있습니다.
모든 WAV는 48 kHz / 16-bit PCM / 모노입니다. 원본 레퍼런스는 수정하지 않았습니다.
BGM은 제작하거나 지정하지 않았습니다.

2026-11-30: MenuClick_01.wav는 짧은 누름·복귀 접촉으로 합성한 별도 메뉴 클릭음입니다.
타이틀 시작·설정·종료, 타이틀 ESC 설정 닫기, 공용 설정창 닫기·전체화면 토글에 연결했습니다.
Config의 메뉴 / 타이틀과 설정 버튼에서 조절하며 카드 선택에 쓰는 UiClick_01.wav와 독립적입니다.
타이틀 시작 시 씬 전환에도 이어지고 종료 시에는 약 0.075초의 클릭음 재생 후 종료합니다.

2026-11-30: 레퍼런스 적용 범위
PlayerMove_01~03: PlayerMoveReference.wav의 발걸음 한 번씩 추출한 후보 3개입니다.
WeaponFire_01: PlayerGunReference.wav에서 첫 발사만 추출했습니다. 연사 전체를 한 번에 재생하지 않습니다.
EnemyHit/WalkerHit/SpitterHit/BomberHit/BossHit_01: EnemyHitReference.wav의 개별 피격 구간을 사용했습니다.
WalkerMove_01~03: EnemyMoveReference1.mp3의 이동 접촉음을 미세한 속도 차이로 편집한 후보입니다.
WalkerMove_Centipede_01~03: 같은 이동 원본의 접촉·마찰 조각을 촘촘히 엇갈려 겹친 지네형 후보입니다.
지네형은 실제 지네를 녹음한 소리가 아닙니다. 북소리 같은 순음 공진·추가 저역 합성은 사용하지 않았습니다.
근접형 이동 후보 목록에는 위 두 종류 총 6개가 연결되어 있으며, 이동 호출마다 하나를 무작위 재생합니다.
폭발 8개와 이번 적용 범위 밖의 음원은 그대로 보존했습니다. 기존 음량·메타 GUID도 유지합니다.

맵 참고: Assets/Scenes/Main.unity의 주요 바닥은 SciFi Warehouse Kit의 Floor Tile 01~04입니다.
공통 Floor Tile Mat의 Metallic 값은 0.888로, 단단한 산업시설 타일을 참고해 플레이어 접촉음을 설계했습니다.
초기 음원은 맵 재질을 확인하지 않고 합성했으며, 현재 레퍼런스도 실제 게임 바닥에서 측정한 소리는 아닙니다.
현재는 표면별 자동 감지가 없습니다. 접지 판정은 Ground 레이어를 사용하고 상황별 고정 후보에서 선택합니다.

레퍼런스 적용을 재현하려면 python -B Tools/Audio/apply_reference_sfx.py 를 실행합니다.
MP3를 변환한 Reference/SFX/EnemyMoveReference1.decoded.wav를 함께 보관했습니다.
MP3 원본을 교체하면 디코딩본도 같은 원본에서 다시 변환한 뒤 적용하세요.
별도 PCM 디코딩본을 쓰려면 --enemy-move-wav 경로 를 지정하세요. 기준은 48kHz/모노/16-bit WAV입니다.
원본은 Reference/SFX에 유지하며 manifest.json에 사용한 원본 SHA256·구간·속도·편집 방식을 기록합니다.
일반 합성기는 레퍼런스 편집음과 추가 후보를 보존하며, --replace로 이 항목을 덮어쓰는 요청은 거부합니다.

파일명은 SfxId와 같고 마지막 _01/_02/_03은 같은 상황의 후보 번호입니다.
manifest.json에 상황 ID, Config 필드명, 파일명, GUID, 개별 길이, 시험 음량과 레퍼런스 출처를 기록했습니다.

적용 위치:
Assets/JCH_FPS/Scripts/SFX/Resources/SFX/SfxConfig.asset
상황을 펼쳐 효과음 후보 목록의 WAV를 다른 AudioClip으로 교체하면 호출 코드는 유지됩니다.
한 상황을 끄려면 효과음 사용을 끄거나 후보 목록을 비우세요.
전체 제작음을 버리려면 Config의 참조를 먼저 새 음원으로 바꾸거나 비운 뒤 이 폴더를 제거하세요.
같은 경로의 WAV 파일만 교체하고 .meta를 유지하면 GUID 연결도 유지할 수 있습니다.

플레이어, 적 종류별 이동/피격/공격, 총알 종류별 발사/충돌, 보스 패턴에 재생 호출을 연결했습니다.
UI 클릭은 카드 선택 버튼에만 연결했습니다. 다른 메뉴 버튼에는 아직 연결하지 않았습니다.
발걸음은 접지/추적 상태의 실제 수평 이동 거리 기준이며 매 프레임 재생하지 않습니다.
소리는 기본적으로 겹쳐 재생합니다. 화염의 고리 명중음만 고리당 최소 0.1초 간격입니다.
Unity의 실제 소리 채널 한도와 공간음 거리/전체 음량 설정은 적용됩니다.

재생 없이 검사:
python Tools/Audio/validate_sfx.py
빈 Config 슬롯에만 다시 연결하고 누락 WAV 생성:
python Tools/Audio/generate_sfx.py
정상 기존 WAV와 .meta, 사용자가 지정한 Config 클립은 생성기가 덮어쓰지 않습니다.
