#!/usr/bin/env bash
set -euo pipefail

if [[ $# -ne 2 ]]; then
    printf 'Kullanım: tools/capture.sh <shots.json> <out_dir>\n' >&2
    exit 2
fi

project_dir="$(cd "$(dirname "$0")/.." && pwd)"
shots_file="$(cd "$(dirname "$1")" && pwd)/$(basename "$1")"
output_dir="$2"
if [[ "$output_dir" != /* ]]; then
    output_dir="$project_dir/$output_dir"
fi
mkdir -p "$output_dir"
output_dir="$(cd "$output_dir" && pwd)"

version="$(sed -n 's/^m_EditorVersion: //p' "$project_dir/ProjectSettings/ProjectVersion.txt")"
unity_bin="${UNITY:-/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity}"
if [[ ! -x "$unity_bin" ]]; then
    printf 'Unity çalıştırılabilir dosyası bulunamadı: %s\n' "$unity_bin" >&2
    exit 2
fi
if [[ ! -f "$shots_file" ]]; then
    printf 'Çekim JSON dosyası bulunamadı: %s\n' "$shots_file" >&2
    exit 2
fi

slot_dir=""
while [[ -z "$slot_dir" ]]; do
    for slot in 1 2 3; do
        candidate="/private/tmp/game305-unity-slot$slot"
        if mkdir "$candidate" 2>/dev/null; then
            slot_dir="$candidate"
            printf 'Unity slot %s alındı: %s\n' "$slot" "$slot_dir"
            break
        fi
    done
    if [[ -z "$slot_dir" ]]; then
        printf 'Unity slotları dolu; 60 saniye sonra yeniden denenecek.\n'
        sleep 60
    fi
done
release_slot() {
    rmdir "$slot_dir" 2>/dev/null || true
}
trap release_slot EXIT INT TERM

run_stamp="$(date +%Y%m%d-%H%M%S)"
log_file="$output_dir/capture-$run_stamp.log"
printf 'Unity: %s\nÇekim listesi: %s\nÇıktı: %s\nGünlük: %s\n' \
    "$unity_bin" "$shots_file" "$output_dir" "$log_file"

set +e
bash "$project_dir/tools/with-unity-slot.sh" "$unity_bin" -batchmode -force-metal -projectPath "$project_dir" \
    -executeMethod Game.Editor.QA.QaCaptureRunner.CaptureFromCommandLine \
    -qaPlayMode -qaShots "$shots_file" -qaOut "$output_dir" -logFile "$log_file"
unity_status=$?
set -e

if [[ $unity_status -ne 0 ]]; then
    printf 'Unity çekimi başarısız oldu (kod %s). Günlük: %s\n' "$unity_status" "$log_file" >&2
    exit "$unity_status"
fi
if ! compgen -G "$output_dir/*.png" >/dev/null; then
    printf 'Unity başarı kodu verdi ancak PNG üretilmedi. Günlük: %s\n' "$log_file" >&2
    exit 1
fi
printf 'PNG çekimleri hazır: %s\n' "$output_dir"
