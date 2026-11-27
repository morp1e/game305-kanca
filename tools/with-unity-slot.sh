#!/usr/bin/env bash
# Aynı makinede en fazla 3 Unity batch koşusu. Kullanım: tools/with-unity-slot.sh <komut> [argümanlar...]
# Slot, komut nasıl biterse bitsin (hata, iptal) bırakılır; ölü sürecin bıraktığı slot otomatik geri alınır.
set -uo pipefail

slots=3
base=/private/tmp/game305-unity-slot
wait_seconds=60
slot=""

release() {
  if [ -n "$slot" ]; then
    rm -rf "$base$slot"
  fi
}
trap release EXIT INT TERM

while [ -z "$slot" ]; do
  for i in $(seq 1 "$slots"); do
    dir="$base$i"
    if mkdir "$dir" 2>/dev/null; then
      echo "$$" > "$dir/pid"
      slot=$i
      break
    fi
    owner=$(cat "$dir/pid" 2>/dev/null || true)
    if [ -z "$owner" ] || ! kill -0 "$owner" 2>/dev/null; then
      # Sahibi ölmüş ya da pid yazılmamış eski slot: geri al.
      rm -rf "$dir"
      if mkdir "$dir" 2>/dev/null; then
        echo "$$" > "$dir/pid"
        slot=$i
        break
      fi
    fi
  done
  if [ -z "$slot" ]; then
    echo "Unity slotu bekleniyor (${wait_seconds} sn)..." >&2
    sleep "$wait_seconds"
  fi
done

echo "Unity slot $slot alındı (pid $$)" >&2
"$@"
status=$?
exit $status
