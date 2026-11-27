#!/usr/bin/env bash
set -euo pipefail

project="$(cd "$(dirname "$0")/.." && pwd)"
version="$(sed -n 's/^m_EditorVersion: //p' "$project/ProjectSettings/ProjectVersion.txt")"
unity="${UNITY:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
results_dir="${QA_SMOKE_RESULTS:-/private/tmp/game305-qa-smoke/runner}"
mkdir -p "$results_dir"
if [ ! -x "$unity" ]; then
  printf 'Unity çalıştırılabilir dosyası bulunamadı: %s\n' "$unity" >&2
  exit 2
fi

slot=""
while [ -z "$slot" ]; do
  for i in 1 2 3; do
    if mkdir "/private/tmp/game305-unity-slot$i" 2>/dev/null; then
      slot="$i"
      break
    fi
  done
  if [ -z "$slot" ]; then
    printf 'Unity yuvaları dolu; 60 saniye sonra yeniden denenecek.\n'
    sleep 60
  fi
done
slot_path="/private/tmp/game305-unity-slot$slot"
release_slot() { rmdir "$slot_path" 2>/dev/null || true; }
trap release_slot EXIT INT TERM

status=0
for platform in EditMode PlayMode; do
  platform_lower="$(printf '%s' "$platform" | tr '[:upper:]' '[:lower:]')"
  stem="$platform_lower-smoke-$(date +%Y%m%d-%H%M%S)-$$"
  xml="$results_dir/$stem.xml"
  log="$results_dir/$stem.log"
  printf '\n[%s] Smoke kategorisi başlıyor\nXML: %s\nLog: %s\n' "$platform" "$xml" "$log"
  set +e
  "$unity" -batchmode -nographics -projectPath "$project" -runTests \
    -testPlatform "$platform" -testCategory Smoke -testResults "$xml" -logFile "$log"
  unity_status=$?
  set -e
  if [ ! -s "$xml" ]; then
    printf '%s: XML yok, Unity çıkış kodu %s. Log: %s\n' "$platform" "$unity_status" "$log" >&2
    status=1
    continue
  fi
  if ! python3 - "$xml" "$unity_status" "$platform" <<'PY'
import sys
import xml.etree.ElementTree as ET
path, unity_status, platform = sys.argv[1], int(sys.argv[2]), sys.argv[3]
try:
    root = ET.parse(path).getroot()
    if root.tag != "test-run":
        raise ValueError("test-run XML kökü yok")
    counts = {key: int(root.attrib[key]) for key in ("total", "passed", "failed", "skipped", "inconclusive")}
except (ET.ParseError, KeyError, ValueError) as exc:
    print(f"{platform}: XML okunamadı: {exc}", file=sys.stderr)
    sys.exit(1)
print(f"{platform}: toplam={counts['total']} geçen={counts['passed']} kalan={counts['failed']} atlanan={counts['skipped']} kararsız={counts['inconclusive']} Unity={unity_status}")
complete = counts["total"] > 0 and counts["total"] == counts["passed"] and counts["failed"] == counts["skipped"] == counts["inconclusive"] == 0 and root.attrib.get("result") == "Passed"
sys.exit(0 if complete and unity_status == 0 else 1)
PY
  then
    status=1
  fi
done
exit "$status"
