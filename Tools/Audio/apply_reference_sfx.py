"""2026-11-30: 사용자 레퍼런스에서 단발 효과음을 추출하고 지네형 이동 후보를 편집합니다.

원본은 변경하지 않으며 최종 WAV는 GeneratedSFX 한 폴더에 모읍니다.
MP3는 디코딩한 PCM WAV를 --enemy-move-wav로 전달합니다. 외부 패키지는 필요하지 않습니다.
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
import wave

from generate_sfx import CONFIG, OUT, RATE, ROOT, ensure_meta


def read_audio(path):
    # 2026-11-30: 편집 기준을 통일하며 원본 파일은 읽기 전용으로 사용합니다.
    with wave.open(str(path), "rb") as audio:
        if (audio.getnchannels(), audio.getsampwidth(), audio.getframerate()) != (1, 2, RATE):
            raise ValueError(f"48kHz/모노/16-bit PCM으로 디코딩하세요: {path}")
        data = array.array("h", audio.readframes(audio.getnframes()))
    if sys.byteorder != "little":
        data.byteswap()
    return [value / 32768 for value in data]


def extract(source, start, seconds, speed=1):
    # 2026-11-30: 한 번의 동작만 선택하고 필요한 경우 작은 속도 차이로 적 종류의 질감을 구분합니다.
    count = round(seconds * RATE / speed)
    if start < 0 or start * RATE + (count-1)*speed >= len(source):
        raise ValueError("추출 구간이 레퍼런스 길이를 벗어났습니다.")
    result = []
    for i in range(count):
        index = start * RATE + i * speed
        left = int(index)
        fraction = index-left
        result.append(source[left]*(1-fraction) + source[min(left+1, len(source)-1)]*fraction)
    return result


def centipede(source, start, seconds, seed):
    # 2026-11-30: 실제 레퍼런스의 작은 접촉·마찰 조각을 엇갈리게 겹쳐 여러 다리의 진행감을 만듭니다.
    # 순음·저역 공진은 추가하지 않습니다. 실제 지네 녹음이 아닌 레퍼런스 기반 편집 후보입니다.
    rng = random.Random(seed)
    result = [0.0] * round(.5 * RATE)
    bed = extract(source, start, min(seconds, .5))
    for i, value in enumerate(bed):
        result[i] += value * .22
    for leg in range(14):
        length = rng.uniform(.035, .065)
        grain = extract(source, start+rng.uniform(0, max(0, seconds-length-.01)), length, rng.uniform(.85, 1.15))
        offset = round((leg*.029+rng.uniform(0, .01))*RATE)
        gain = rng.uniform(.5, 1)
        for i in range(min(len(grain), len(result)-offset)):
            # 2026-11-30: 경계의 부동소수점 오차로 음수가 생겨 소수 지수 계산이 복소수가 되는 것을 방지합니다.
            envelope = max(0, math.sin(math.pi*i/max(1, len(grain)-1)))**1.2
            result[offset+i] += grain[i]*gain*envelope
    return result


def encode_audio(source):
    # 2026-11-30: DC/극저역과 편집 경계의 클릭만 정리하고 원본 질감을 유지합니다. 과도한 저음 합성은 하지 않습니다.
    previous = high = 0.0
    coefficient = math.exp(-2*math.pi*35/RATE)
    processed = []
    for i, value in enumerate(source):
        high = coefficient*(high+value-previous)
        previous = value
        fade = min(1, i/(RATE*.002), (len(source)-1-i)/(RATE*.015))
        processed.append(high*fade)
    peak = max(abs(value) for value in processed)
    if peak < .00001:
        raise ValueError("무음 구간을 추출했습니다.")
    pcm = array.array("h", (round(value/peak*.65*32767) for value in processed))
    if sys.byteorder != "little":
        pcm.byteswap()
    return pcm.tobytes()


def write_audio(path, pcm):
    # 2026-11-30: 사전에 검증된 PCM만 최종 WAV에 기록합니다.
    with wave.open(str(path), "wb") as audio:
        audio.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        audio.writeframes(pcm)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--enemy-move-wav", type=Path,
                        default=ROOT/"Reference/SFX/EnemyMoveReference1.decoded.wav")
    args = parser.parse_args()
    references = ROOT/"Reference/SFX"
    # 2026-11-30: 모든 필수 원본을 먼저 검사해 파일 누락으로 부분 적용되는 상황을 막습니다.
    paths = {name: references/(name+".wav") for name in ("PlayerMoveReference", "PlayerGunReference", "EnemyHitReference")}
    paths["EnemyMoveReference1"] = args.enemy_move_wav
    sources = {name: read_audio(path) for name, path in paths.items()}
    mp3 = references/"EnemyMoveReference1.mp3"
    if not mp3.is_file():
        raise FileNotFoundError(mp3)
    origins = {name: (mp3 if name == "EnemyMoveReference1" else path) for name, path in paths.items()}
    source_hashes = {name: hashlib.sha256(path.read_bytes()).hexdigest() for name, path in origins.items()}
    manifest_path = OUT/"manifest.json"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    entries = {entry["id"]: entry for entry in manifest["entries"]}
    importer = (OUT/"WalkerMove_01.wav.meta").read_text(encoding="utf-8").split("\n", 2)[2]
    config = CONFIG.read_text(encoding="utf-8-sig")
    edits = {}

    def add(sound_id, filename, reference, start, seconds, speed=1, granular=False):
        # 2026-11-30: 출처와 사용 구간을 파일별로 남겨 레퍼런스 교체·재편집을 추적할 수 있게 합니다.
        data = sources[reference]
        if granular:
            seed = int.from_bytes(hashlib.sha256(filename.encode()).digest()[:4], "little")
            rendered = centipede(data, start, seconds, seed)
        else:
            rendered = extract(data, start, seconds, speed)
        edits.setdefault(sound_id, []).append((filename, rendered, {
            "source": origins[reference].relative_to(ROOT).as_posix(),
            "sourceSha256": source_hashes[reference],
            "startSeconds": start, "sourceSeconds": seconds, "speed": speed,
            "edit": "다리 접촉·마찰 조각을 엇갈려 겹친 지네형 후보; 실제 지네 녹음 아님" if granular else "단발 동작 추출·경계 페이드·레벨 정리",
        }))

    # 2026-11-30: 연속 발걸음과 연사 파일을 통째로 재생하지 않고 한 발·한 발사씩 추출합니다.
    for i, start in enumerate((.125, .585, 1.505), 1):
        add("PlayerMove", f"PlayerMove_{i:02}.wav", "PlayerMoveReference", start, .32)
    add("WeaponFire", "WeaponFire_01.wav", "PlayerGunReference", .092, .236)
    # 2026-11-30: 공통 및 실제 종류별 피격 ID에 모두 연결해 게임에서 레퍼런스 피격음을 사용할 수 있게 합니다.
    for sound_id, start, seconds, speed in (
        ("EnemyHit", .1, 1.5, 1), ("WalkerHit", 4.72, 1.04, 1),
        ("SpitterHit", 7.65, 1.35, 1), ("BomberHit", 4.72, 1.04, .94),
        ("BossHit", .1, 1.5, .92),
    ):
        add(sound_id, sound_id+"_01.wav", "EnemyHitReference", start, seconds, speed)

    # 2026-11-30: 이동 원본의 유효 구간은 디코딩 후 20ms RMS로 찾아 무음에서 다리 조각을 뽑지 않습니다.
    movement = sources["EnemyMoveReference1"]
    window = round(.02*RATE)
    levels = [(sum(v*v for v in movement[i:i+window])/len(movement[i:i+window]))**.5
              for i in range(0, len(movement), window)]
    active = [i for i, value in enumerate(levels) if value > max(levels)*.1]
    if not active:
        raise ValueError("적 이동 레퍼런스에 유효한 소리가 없습니다.")
    begin = max(0, active[0]*.02-.01)
    end = min(len(movement)/RATE, (active[-1]+1)*.02)
    if end-begin < .12:
        raise ValueError("적 이동 레퍼런스의 유효 구간이 너무 짧습니다.")
    # 2026-11-30: 짧은 이동 원본은 세 구간으로 억지 분할하지 않고 같은 접촉의 미세한 속도 차이를 사용합니다.
    length = min(.46, len(movement)/RATE-begin-.01)
    for i, speed in enumerate((.96, 1, 1.04), 1):
        add("WalkerMove", f"WalkerMove_{i:02}.wav", "EnemyMoveReference1", begin, length, speed)
        add("WalkerMove", f"WalkerMove_Centipede_{i:02}.wav", "EnemyMoveReference1", begin, min(.52, end-begin), granular=True)

    # 2026-11-30: 전체 PCM 인코딩과 대상 Config 구조를 먼저 확인해 실패 시 부분 적용을 피합니다.
    prepared = {filename: encode_audio(rendered) for candidates in edits.values()
                for filename, rendered, _ in candidates}
    for sound_id in edits:
        field = entries[sound_id]["field"]
        if len(re.findall(rf"(?m)^  {field}:\n    enabled: [01]\n    clips:\n(?:    - [^\n]*\n)+", config)) != 1:
            raise ValueError("Config 후보 목록을 찾을 수 없습니다: " + field)
    # 2026-11-30: 준비가 끝난 결과만 기록하고 기존 GUID와 음량·공간 설정은 유지합니다.
    for sound_id, candidates in edits.items():
        entry = entries[sound_id]
        clips = []
        for filename, rendered, provenance in candidates:
            path = OUT/filename
            write_audio(path, prepared[filename])
            clips.append({"file": filename, "guid": ensure_meta(path, importer),
                          "seconds": len(rendered)/RATE, **provenance})
        entry.update(referenceBased=True, kind="reference_edit", seconds=clips[0]["seconds"], clips=clips)
        pattern = rf"(?m)(^  {entry['field']}:\n    enabled: [01]\n)    clips:\n(?:    - [^\n]*\n)+"
        refs = "".join(f"    - {{fileID: 8300000, guid: {clip['guid']}, type: 3}}\n" for clip in clips)
        config, count = re.subn(pattern, lambda match: match[1]+"    clips:\n"+refs, config)
        if count != 1:
            raise ValueError("Config 후보 목록을 찾을 수 없습니다: " + entry["field"])
    CONFIG.write_text(config, encoding="utf-8")
    manifest["origin"] = "Trial SFX; referenceBased entries edited from user-provided references, other entries procedural"
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
    print(f"Applied references: {len(edits)} situations / {sum(len(v) for v in edits.values())} WAVs; original sources unchanged")


if __name__ == "__main__":
    main()
