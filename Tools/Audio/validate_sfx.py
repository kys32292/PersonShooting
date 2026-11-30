"""2026-11-30: 제작 WAV의 포맷·음량·경계와 Config 참조를 실제 파일로 검사합니다."""

import array
import hashlib
import json
from pathlib import Path
import re
import sys
import wave

ROOT = Path(__file__).resolve().parents[2]
FOLDER = ROOT / "Assets/Audio/GeneratedSFX"


def main():
    # 2026-11-30: manifest의 모든 후보를 열어 무음·클리핑·비정상 포맷·참조 누락을 검사합니다.
    manifest = json.loads((FOLDER / "manifest.json").read_text(encoding="utf-8"))
    config = (ROOT / "Assets/JCH_FPS/Scripts/SFX/Resources/SFX/SfxConfig.asset").read_text(encoding="utf-8-sig")
    id_source = (ROOT / "Assets/JCH_FPS/Scripts/SFX/SfxId.cs").read_text(encoding="utf-8-sig")
    ids = re.findall(r"\]\s*(\w+)\s*=\s*\d+", id_source)
    # 2026-11-30: 메뉴처럼 상황이 늘어도 실제 enum과 manifest의 전체 대응을 검사합니다.
    assert len(ids) == len(manifest["entries"])
    assert set(ids) == {item["id"] for item in manifest["entries"]}
    seen = set()
    hashes = set()
    for entry in manifest["entries"]:
        block = re.search(rf"(?m)^  {entry['field']}:\n((?:    .*\n)+)", config)
        assert block, entry["field"]
        for clip in entry["clips"]:
            path = FOLDER / clip["file"]
            with wave.open(str(path), "rb") as audio:
                assert (audio.getnchannels(), audio.getsampwidth(), audio.getframerate()) == (1, 2, 48000), path
                # 2026-11-30: 단발 추출과 지네형 추가 후보는 각 파일의 실제 길이를 검사합니다.
                assert abs(audio.getnframes()/48000 - clip.get("seconds", entry["seconds"])) < .00003, path
                data = audio.readframes(audio.getnframes())
            samples = array.array("h")
            samples.frombytes(data)
            if sys.byteorder != "little":
                samples.byteswap()
            assert 1000 < max(abs(x) for x in samples) < 23000, path
            assert samples[0] == samples[-1] == 0, path
            assert (sum(x*x for x in samples)/len(samples))**.5 > 100, path
            assert abs(sum(samples)/len(samples)) < 100, path
            assert clip["guid"] in block[1], path
            assert f"guid: {clip['guid']}" in Path(str(path)+".meta").read_text(), path
            digest = hashlib.sha256(data).hexdigest()
            assert digest not in hashes, f"Duplicate audio: {path}"
            hashes.add(digest)
            assert clip["guid"] not in seen, path
            seen.add(clip["guid"])
        # 2026-11-30: 후보 추가를 허용하되 manifest/Config/실제 WAV의 목록이 정확히 일치해야 합니다.
        references = re.findall(r"guid: ([a-f0-9]{32})", block[1])
        assert references == [clip["guid"] for clip in entry["clips"]], entry["id"]
    expected_files = {clip["file"] for entry in manifest["entries"] for clip in entry["clips"]}
    assert {path.name for path in FOLDER.glob("*.wav")} == expected_files
    assert len(seen) == len(expected_files)
    assert "bgmClip: {fileID: 0}" in config
    print(f"PASS: {len(seen)} unique non-silent PCM WAVs, {len(ids)} Config mappings, valid GUIDs, safe peaks, zero endpoints, BGM unset")


if __name__ == "__main__":
    main()
