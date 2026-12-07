#!/usr/bin/env bash
# Kullanım: tools/build-mac.sh mac|webgl|windows
set -euo pipefail

platform="${1:-}"
case "$platform" in
  mac|webgl|windows) ;;
  *) printf 'Kullanim: %s mac|webgl|windows\n' "$0" >&2; exit 2 ;;
esac

project="$(cd "$(dirname "$0")/.." && pwd)"
version="$(sed -n 's/^m_EditorVersion: //p' "$project/ProjectSettings/ProjectVersion.txt")"
unity="${UNITY:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
editor_root="$(cd "$(dirname "$unity")/.." && pwd)"
if [ ! -x "$unity" ]; then
  printf 'Unity %s bulunamadi: %s\n' "$version" "$unity" >&2
  exit 2
fi

case "$platform" in
  mac) module="$editor_root/PlaybackEngines/MacStandaloneSupport" ;;
  webgl) module="$editor_root/PlaybackEngines/WebGLSupport" ;;
  windows) module="$editor_root/PlaybackEngines/WindowsStandaloneSupport" ;;
esac
# Hub bazi modulleri Unity.app disina, surum klasorunun PlaybackEngines altina kurar.
if [ ! -d "$module" ]; then
  alt="$(dirname "$(dirname "$editor_root")")/PlaybackEngines/$(basename "$module")"
  [ -d "$alt" ] && module="$alt"
fi
if [ ! -d "$module" ]; then
  if [ "$platform" = webgl ]; then
    printf 'WebGL modulu kurulu degil. Unity Hub > Installs > %s > Add modules > Web Build Support kurun.\n' "$version" >&2
    exit 3
  fi
  printf 'macOS Standalone modulu kurulu degil: %s\n' "$module" >&2
  exit 3
fi

slot=""
while [ -z "$slot" ]; do
  for i in 1 2 3; do
    candidate="/private/tmp/game305-unity-slot$i"
    if mkdir "$candidate" 2>/dev/null; then
      slot="$candidate"
      break
    fi
  done
  if [ -z "$slot" ]; then
    sleep 60
  fi
done
trap 'rmdir "$slot" 2>/dev/null || true' EXIT

build_date="$(date '+%Y%m%d-%H%M%S')"
output="/private/tmp/game305-build/$platform-$build_date"
log="/private/tmp/game305-build/$platform-$build_date.log"
mkdir -p "$(dirname "$output")"
started="$(date +%s)"
printf 'Unity: %s\nHedef: %s\nCikti: %s\nLog: %s\nKilit: %s\n' "$unity" "$platform" "$output" "$log" "$slot"
set +e
"$unity" -batchmode -nographics -quit -projectPath "$project" \
  -executeMethod Game.Editor.Build.BuildPlayerCommand.BuildFromCommandLine \
  -game305BuildTarget "$platform" -game305BuildOutput "$output" -logFile "$log"
status=$?
set -e
ended="$(date +%s)"
elapsed=$((ended - started))
if [ "$status" -ne 0 ]; then
  printf 'Build basarisiz: exit=%s sure=%ss log=%s\n' "$status" "$elapsed" "$log" >&2
  exit "$status"
fi
artifact="$output"
if [ "$platform" = mac ]; then
  artifact="$output.app"
fi
if [ ! -e "$artifact" ]; then
  printf 'Build raporu basarili olsa da cikti yok: %s (log: %s)\n' "$artifact" "$log" >&2
  exit 1
fi
size="$(du -sh "$artifact" | awk '{print $1}')"
printf 'BUILD_SUMMARY platform=%s size=%s elapsedSeconds=%s output=%s\n' "$platform" "$size" "$elapsed" "$artifact"
