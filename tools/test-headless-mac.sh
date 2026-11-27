#!/usr/bin/env bash
# Run Unity tests on macOS. Usage: tools/test-headless-mac.sh [EditMode|PlayMode] [results-dir]
set -euo pipefail

platform="${1:-EditMode}"
case "$platform" in
  EditMode|PlayMode) ;;
  *) printf 'Expected EditMode or PlayMode, got: %s\n' "$platform" >&2; exit 2 ;;
esac

project="$(cd "$(dirname "$0")/.." && pwd)"
version="$(sed -n 's/^m_EditorVersion: //p' "$project/ProjectSettings/ProjectVersion.txt")"
unity="${UNITY:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
if [ ! -x "$unity" ]; then
  printf 'Unity executable not found: %s\n' "$unity" >&2
  exit 2
fi

results_dir="${2:-$project/test-results}"
mkdir -p "$results_dir"
results_dir="$(cd "$results_dir" && pwd)"
stem="$(printf '%s' "$platform" | tr '[:upper:]' '[:lower:]')-mac-$(date +%Y%m%d-%H%M%S)-$$"
results="$results_dir/$stem.xml"
log="$results_dir/$stem.log"

printf 'Unity results: %s\nUnity log: %s\n' "$results" "$log"
set +e
"$unity" -batchmode -nographics -projectPath "$project" -runTests \
  -testPlatform "$platform" -testResults "$results" -logFile "$log"
unity_status=$?
set -e

if [ ! -s "$results" ]; then
  printf 'No Unity test results XML (Unity exit %s); inspect %s\n' "$unity_status" "$log" >&2
  exit 1
fi

python3 - "$results" "$unity_status" <<'PY'
import sys
import xml.etree.ElementTree as ET

path, unity_status = sys.argv[1], int(sys.argv[2])
try:
    root = ET.parse(path).getroot()
    if root.tag != "test-run":
        raise ValueError(f"unexpected root element: {root.tag}")
    counts = {key: int(root.attrib[key]) for key in
              ("total", "passed", "failed", "skipped", "inconclusive", "testcasecount")}
except (ET.ParseError, KeyError, ValueError) as exc:
    print(f"Invalid Unity test results XML: {exc}", file=sys.stderr)
    sys.exit(1)
cases = list(root.iter("test-case"))
# Bilerek [Ignore] edilmiş testler (Skipped + label Ignored) koşuyu düşürmez; listelenir.
ignored = [c for c in cases if c.attrib.get("result") == "Skipped" and c.attrib.get("label") == "Ignored"]
for case in ignored:
    print(f"ignored: {case.attrib.get('fullname')}")
complete = (
    counts["total"] > 0
    and counts["total"] == counts["passed"] + len(ignored) == len(cases)
    and counts["testcasecount"] == len(cases)
    and counts["failed"] == counts["inconclusive"] == 0
    and counts["skipped"] == len(ignored)
    and all(case.attrib.get("result") == "Passed" or case in ignored for case in cases)
)
print(f"total={counts['total']} passed={counts['passed']} failed={counts['failed']} "
      f"skipped={counts['skipped']} inconclusive={counts['inconclusive']} "
      f"cases={len(cases)} unity_exit={unity_status}")
if not complete:
    print("Unity test results are incomplete or unsuccessful", file=sys.stderr)
sys.exit(0 if unity_status == 0 and complete else 1)
PY
