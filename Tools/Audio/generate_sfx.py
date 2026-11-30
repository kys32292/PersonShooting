"""2026-11-30: 교체 가능한 시험용 WAV 효과음을 외부 라이브러리 없이 합성합니다.

직접 녹음이 아닌 합성 시제품이며, 거친 마찰·저중역 충격 중심의 무거운 음색을 사용합니다.
기존 WAV와 메타는 보존하고, Config의 비어 있는 클립 목록만 채웁니다.
"""

import argparse
import array
import hashlib
import json
import math
from pathlib import Path
import random
import re
import sys
import uuid
import wave

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/Audio/GeneratedSFX"
CONFIG = ROOT / "Assets/JCH_FPS/Scripts/SFX/Resources/SFX/SfxConfig.asset"
RATE = 48000

# 2026-11-30: 상황마다 길이·음색을 다르게 설계합니다. 발걸음은 3개 후보로 반복감을 줄입니다.
PROFILES = {
    # 2026-11-30: 북소리처럼 들린 공진·포화 보강을 취소하고 직전 합성 설정으로 복원합니다.
    "WeaponFire": ("gun", .25, 150, .42),
    "WeaponReload": ("reload", .46, 900, .45),
    "PlayerHit": ("hit", .24, 140, .42),
    "PlayerDeath": ("death", .85, 180, .55),
    "EnemyHit": ("hit", .22, 230, .34),
    "EnemyDeath": ("death", .48, 155, .38),
    "Explosion": ("boom", .95, 65, .55),
    "PerkAbsorb": ("chime", .7, 150, .40),
    "UiClick": ("click", .09, 500, .30),
    # 2026-11-30: 메뉴는 북소리·선율 없이 짧은 접촉과 기계식 복귀감만 있는 별도 클릭음을 사용합니다.
    "MenuClick": ("menu_click", .075, 1900, .40),
    # 2026-11-30: 단단한 창고 바닥에서 구두굽 접촉 뒤 밑창이 눌리고 끌리는 두 단계 질감을 만듭니다.
    "PlayerMove": ("hardsole", .32, 110, .25),
    # 2026-11-30: 근접형은 묵직한 발 구름 대신 여러 다리가 긁고 스치는 벌레 기어가는 음색을 사용합니다.
    "WalkerMove": ("scuttle", .46, 700, .25),
    "WalkerHit": ("growl", .26, 175, .34),
    "WalkerAttack": ("swipe", .32, 130, .40),
    "SpitterMove": ("step", .3, 100, .22),
    "SpitterHit": ("growl", .3, 360, .32),
    "SpitterAttack": ("spit", .28, 540, .40),
    "BomberMove": ("step", .36, 70, .25),
    "BomberHit": ("growl", .28, 95, .34),
    "BomberAttack": ("boom", 1.05, 48, .58),
    "BossMove": ("step", .46, 48, .36),
    "BossHit": ("growl", .36, 70, .40),
    "NormalBulletImpact": ("impact", .18, 600, .28),
    "GravitonFire": ("gravity", .4, 160, .40),
    "GravitonImpact": ("gravity", .85, 115, .48),
    "GrenadeFire": ("thump", .3, 125, .42),
    "GrenadeImpact": ("boom", .9, 80, .55),
    "ExplosiveFire": ("gun", .32, 110, .43),
    "ExplosiveImpact": ("boom", .72, 95, .50),
    "PiercingFire": ("laser", .3, 280, .38),
    "PiercingImpact": ("impact", .22, 850, .28),
    "HomingFire": ("rocket", .45, 140, .40),
    "HomingImpact": ("boom", .6, 140, .48),
    "FireRingActivate": ("fire", .7, 300, .38),
    "FireRingHit": ("fire", .16, 600, .22),
    "BossZoneCast": ("charge", .55, 200, .45),
    "BossZoneWarning": ("warning", .6, 320, .36),
    "BossZoneErupt": ("boom", .9, 55, .55),
    "BossDashWindup": ("charge", .55, 110, .45),
    "BossDashStart": ("swipe", .6, 75, .50),
    "BossDashWallImpact": ("boom", .65, 45, .55),
    "BossProjectileWindup": ("charge", .38, 150, .42),
    "BossProjectileFire": ("laser", .38, 180, .48),
    "BossProjectileImpact": ("boom", .45, 175, .40),
}


def synthesize(kind, duration, frequency, seed):
    """2026-11-30: 노이즈·배음·주파수 변화를 겹치고 시작과 끝에 페이드를 적용합니다."""
    rng = random.Random(seed)
    size = int(RATE * duration)
    mix = [0.0] * size

    def tone(start, length, f0, f1, gain, decay=5, grit=0):
        # 2026-11-30: 위상 누적으로 주파수를 부드럽게 바꾸고 배음을 더합니다.
        phase = 0.0
        offset = int(start * RATE)
        count = max(1, int(length * RATE))
        for j in range(min(count, size - offset)):
            p = j / count
            phase += 2 * math.pi * (f0 * (f1 / f0) ** p) / RATE
            env = min(1, j / (RATE * .002)) * math.exp(-decay * p) * min(1, (count-j) / (RATE*.012))
            mix[offset+j] += gain * env * (math.sin(phase) + grit * math.sin(3*phase))

    def noise(start, length, gain, cutoff, decay=6, rising=False, highpass=0):
        # 2026-11-30: 저역 통과 노이즈로 마찰·발걸음·폭발 질감을 만듭니다.
        offset = int(start * RATE)
        count = max(1, int(length * RATE))
        alpha = 1 - math.exp(-2 * math.pi * cutoff / RATE)
        low = 0.0
        # 2026-11-30: 긁힘은 대역 제한한 노이즈로 만들고 순음의 금속성 울림을 사용하지 않습니다.
        low_cut = 0.0
        cut_alpha = 1 - math.exp(-2 * math.pi * highpass / RATE)
        for j in range(min(count, size - offset)):
            p = j / count
            low += alpha * (rng.uniform(-1, 1) - low)
            low_cut += cut_alpha * (low - low_cut)
            env = (p ** .7 if rising else math.exp(-decay*p))
            env *= min(1, j/(RATE*.002)) * min(1, (count-j)/(RATE*.015))
            mix[offset+j] += (low - low_cut) * gain * env

    f = frequency * rng.uniform(.96, 1.04)
    if kind == "boom":
        # 2026-11-30: 사용자가 만족한 폭발 합성 순서와 계수는 그대로 유지합니다.
        tone(0, duration, f, max(25, f*.25), 1, 6)
        noise(0, duration, 2.2, 5000)
        noise(.008, duration*.9, 2.4, 320, 3.5)
        tone(.01, duration*.9, 55, 28, .55, 4)
    elif kind == "hardsole":
        # 2026-11-30: 구두굽의 단단한 접촉·체중이 실린 밑창·짧은 바닥 마찰을 분리해 가벼운 탭 소리를 줄입니다.
        noise(0, .055, 1.8, 2100, 5)
        noise(.006, .16, 3.8, 210, 5)
        noise(.035, .1, 1.45, 1300, 5)
        noise(.045, .18, 1.8, 320, 5)
        noise(.085, .19, .7, 1800, 3, highpass=160)
    elif kind == "step":
        # 2026-11-30: 다른 적도 탄력 있는 전자음 대신 무게가 실린 둔탁한 바닥 접촉음으로 만듭니다.
        noise(0, .065, 1.4, 1300, 5)
        noise(.008, duration*.9, 5, max(90, f*2), 4)
        noise(.045, duration*.7, .9, 1000, 4, highpass=120)
    elif kind in ("gun", "thump", "hit", "impact"):
        # 2026-11-30: 내려가는 순음 대신 저중역 압력·거친 충격·짧은 파편을 겹쳐 장난감 같은 음높이 변화를 제거합니다.
        noise(0, min(.035, duration), 2, 7000 if kind == "gun" else 3600, 5)
        noise(.004, duration*.9, 4.5, 260 if kind != "impact" else 500, 5)
        noise(.015, duration*.7, 1.4, 1800, 5, highpass=160)
        if kind == "gun":
            noise(.035, .09, .5, 2800, 7, highpass=350)
        elif kind == "impact":
            for start in (.025, .055, .09):
                noise(start, .04, .5, 2400, 6, highpass=500)
    elif kind == "scuttle":
        # 2026-11-30: 철판처럼 들리던 2.2kHz 순음을 완전히 없애고 둔한 다리 접촉과 길게 겹치는 거친 마찰로 바꿉니다.
        noise(0, duration, .6, 1600, 1.7, highpass=140)
        for i in range(7):
            start = i*.049 + rng.uniform(0, .014)
            length = rng.uniform(.065, .105)
            gain = rng.uniform(.65, 1.1)
            noise(start, length, gain, rng.uniform(1600, 2800), 3, highpass=200)
            noise(start, .035, gain*.55, 400, 5)
    elif kind in ("growl", "death"):
        # 2026-11-30: 캐릭터 음성 흉내의 선명한 삐걱음 대신 거친 숨과 저음 진동을 중심으로 합니다.
        noise(0, duration, 2.8, 850, 2.8, highpass=45)
        noise(.012, duration*.9, 1.4, 260, 3)
        tone(0, duration, min(95, f*.5), min(75, f*.4), .10, 4, .12)
    elif kind in ("swipe", "fire", "rocket", "spit"):
        noise(0, duration, 2.7, 1900 if kind != "fire" else 2700, 3.5, highpass=80)
        noise(.005, duration*.9, 2, 220, 3.5)
        if kind in ("swipe", "rocket"):
            noise(0, duration*.4, 1.2, 700, 1, rising=True)
        if kind == "spit":
            for start in (0, .035, .065):
                noise(start, duration*.55, 1.5, 650, 5, highpass=100)
    elif kind in ("laser", "gravity", "charge"):
        rising = kind == "charge"
        # 2026-11-30: 빔·중력·예고음에서도 멜로디 같은 주파수 이동을 빼고 저역 압력과 거친 충전 질감을 사용합니다.
        noise(0, duration, 3.7, 320, 3, rising)
        noise(.004, duration*.95, 1.4, 1300, 3, rising, highpass=100)
        if kind == "laser":
            noise(0, .04, 1.5, 5200, 5)
        elif kind == "gravity":
            tone(0, duration, 65, 55, .09, 4)
    elif kind in ("chime", "warning", "reload", "click", "menu_click"):
        if kind == "menu_click":
            # 2026-11-30: 짧은 누름·복귀 접촉을 대역 제한 노이즈로 만들어 저음 공진이나 전자 비프음을 피합니다.
            noise(0, .015, .75, 5500, 8, highpass=600)
            noise(.009, .045, 1.3, 1300, 6, highpass=160)
            noise(.026, .025, .45, 3000, 8, highpass=700)
        elif kind == "reload":
            for start in (0, .13, .3):
                noise(start, .09, 1, 7000, 9)
                noise(start+.005, .12, 1.6, 380, 7)
        elif kind == "warning":
            # 2026-11-30: 위험 신호는 여전히 구별되도록 낮고 거친 맥동으로 남깁니다.
            for start in (0, .19, .38):
                noise(start, .16, 1.8, 650, 4)
                tone(start, .16, f, f, .13, 4, .15)
        elif kind == "chime":
            # 2026-11-30: 카드 강화의 밝은 아르페지오를 짧은 흡입·정착 소리로 교체합니다.
            noise(0, duration*.6, 1.4, 850, 2, rising=True)
            noise(duration*.5, duration*.45, 2, 320, 5)
        else:
            noise(0, duration, 1, 2000, 8)
            noise(.008, duration*.8, 1.5, 400, 6)
    else:
        raise ValueError(kind)

    # 2026-11-30: 짧은 반사음으로 건조한 전자음을 완화합니다. 클리핑을 피하고 DC 성분을 제거합니다.
    if kind not in ("step", "hardsole", "scuttle", "click", "menu_click", "reload"):
        dry = mix[:]
        # 2026-11-30: 폭발 외에는 규칙적 반사음의 금속성 울림을 줄이고 짧고 약한 공간감만 더합니다.
        echoes = ((.027, .12), (.051, .06)) if kind == "boom" else ((.019, .045), (.043, .025))
        for delay, gain in echoes:
            shift = int(delay*RATE)
            for j in range(shift, size):
                mix[j] += dry[j-shift] * gain
    mean = sum(mix) / size
    mix = [(v-mean) * min(1, i/(RATE*.002), (size-1-i)/(RATE*.015)) for i,v in enumerate(mix)]
    peak = max(abs(v) for v in mix)
    assert peak > 0
    samples = array.array("h", (round(v/peak*.65*32767) for v in mix))
    if sys.byteorder != "little":
        samples.byteswap()
    return samples.tobytes()


def ensure_meta(path, importer):
    # 2026-11-30: 메타 GUID를 보존해 파일을 교체해도 Config 연결을 유지합니다.
    meta = Path(str(path) + ".meta")
    if meta.exists():
        return re.search(r"guid: ([a-f0-9]{32})", meta.read_text(encoding="utf-8")).group(1)
    guid = uuid.uuid5(uuid.NAMESPACE_URL, path.relative_to(ROOT).as_posix()).hex
    meta.write_text(f"fileFormatVersion: 2\nguid: {guid}\n{importer}", encoding="utf-8")
    return guid


def main():
    # 2026-11-30: 특정 상황만 명시적으로 다시 제작할 수 있으며 다른 WAV와 메타는 그대로 보존합니다.
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--replace", choices=sorted(PROFILES), action="append", default=[],
                        help="이 상황의 WAV만 다시 합성합니다. 메타 GUID와 Config 연결은 유지합니다.")
    args = parser.parse_args()
    # 2026-11-30: 레퍼런스 편집음은 일반 합성기로 덮어쓰거나 오래된 합성 길이로 manifest를 되돌리지 않습니다.
    manifest_path = OUT / "manifest.json"
    previous_entries = {}
    if manifest_path.exists():
        previous_entries = {e["id"]: e for e in json.loads(manifest_path.read_text(encoding="utf-8"))["entries"]}
    protected = [name for name in args.replace if previous_entries.get(name, {}).get("referenceBased")]
    if protected:
        parser.error("레퍼런스 적용 항목은 apply_reference_sfx.py로 다시 제작하세요: " + ", ".join(protected))
    # 2026-11-30: 모든 WAV를 단일 폴더에 모으고 상황 ID와 파일을 manifest로 남깁니다.
    OUT.mkdir(parents=True, exist_ok=True)
    for folder in (OUT.parent, OUT):
        ensure_meta(folder, "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    source = (ROOT/"Assets/JCH_FPS/Scripts/SFX/SfxConfig.cs").read_text(encoding="utf-8-sig")
    mappings = re.findall(r"case SfxId\.(\w+): entry = (\w+);", source)
    assert set(PROFILES) == {name for name, _ in mappings}
    manifest = []
    config = CONFIG.read_text(encoding="utf-8-sig")
    for name, field in mappings:
        # 2026-11-30: 편집한 후보 수·출처·개별 길이와 Config 연결을 보존합니다. 누락 시 임의 합성으로 대체하지 않습니다.
        previous = previous_entries.get(name, {})
        if previous.get("referenceBased"):
            for clip in previous["clips"]:
                if not (OUT / clip["file"]).is_file():
                    raise FileNotFoundError("레퍼런스 음원이 없습니다. apply_reference_sfx.py로 복원하세요: " + clip["file"])
            manifest.append(previous)
            continue
        kind, duration, frequency, volume = PROFILES[name]
        candidates = []
        for variation in range(3 if kind in ("step", "hardsole", "scuttle") else 1):
            filename = f"{name}_{variation+1:02}.wav"
            path = OUT / filename
            seed = int.from_bytes(hashlib.sha256(filename.encode()).digest()[:4], "little")
            # 2026-11-30: 중단된 생성으로 남은 0프레임 WAV만 복구하고 정상 파일은 보존합니다.
            needs_audio = name in args.replace or not path.exists()
            if not needs_audio:
                with wave.open(str(path), "rb") as existing:
                    needs_audio = existing.getnframes() == 0
            if needs_audio:
                data = synthesize(kind, duration, frequency, seed)
                with wave.open(str(path), "wb") as output:
                    output.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
                    output.writeframes(data)
            guid = ensure_meta(path, "AudioImporter:\n  externalObjects: {}\n  serializedVersion: 7\n  defaultSettings:\n    serializedVersion: 2\n    loadType: 0\n    sampleRateSetting: 0\n    sampleRateOverride: 48000\n    compressionFormat: 0\n    quality: 1\n    conversionMode: 0\n    preloadAudioData: 1\n  platformSettingOverrides: {}\n  forceToMono: 1\n  normalize: 0\n  preloadAudioData: 1\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 1\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
            candidates.append({"file": filename, "guid": guid})
        # 2026-11-30: 기존 클립이 지정된 항목은 보존하고 빈 항목에만 시험 음원과 초기 음량을 지정합니다.
        references = "\n".join(f"    - {{fileID: 8300000, guid: {c['guid']}, type: 3}}" for c in candidates)
        pattern = rf"(  {field}:\n    enabled: [01]\n)    clips: \[\]\n    volume: [^\n]+"
        config = re.sub(pattern, lambda m: m[1]+f"    clips:\n{references}\n    volume: {volume}", config)
        manifest.append({"id": name, "field": field, "kind": kind, "seconds": duration, "volume": volume, "clips": candidates})
    CONFIG.write_text(config, encoding="utf-8")
    # 2026-11-30: 레퍼런스 편집기와 같은 출처 표기를 사용해 재실행 시 manifest의 불필요한 변경을 방지합니다.
    manifest_path.write_text(json.dumps({"format": "48000 Hz / mono / 16-bit PCM WAV", "origin": "Trial SFX; referenceBased entries edited from user-provided references, other entries procedural", "entries": manifest}, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
    ensure_meta(manifest_path, "TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    print(f"Generated/retained {sum(len(e['clips']) for e in manifest)} WAV files for {len(manifest)} situations: {OUT}")


if __name__ == "__main__":
    main()
