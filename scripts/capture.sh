#!/usr/bin/env bash
# Rebuilds docs/screenshots from a fresh fixed-seed world with the mod and the test-only capture
# helper loaded. Runs the tModLoader client on its own Xvfb display with a repo-local profile and
# muted audio; never the user's display or saves.
set -euo pipefail
# Steam needs a D-Bus session bus. When the caller has none and dbus-daemon is
# available, start and own a private no-fork session daemon, export its address,
# and stop and reap it from cleanup. The daemon PID is $!, never parsed text.
private_bus_pid=
private_bus_address=
bus_address_file=
cleanup_private_bus() {
  if [[ ${private_bus_pid:-} =~ ^[0-9]+$ ]]; then
    kill -TERM "$private_bus_pid" 2>/dev/null || true
    wait "$private_bus_pid" 2>/dev/null || true
  fi
  private_bus_pid=
  if [[ -n ${bus_address_file:-} ]]; then
    rm -f "$bus_address_file"
    bus_address_file=
  fi
}
if [[ -z ${DBUS_SESSION_BUS_ADDRESS:-} ]] && command -v dbus-daemon >/dev/null 2>&1; then
  private_bus_pending=
  request_private_bus_stop() {
    private_bus_pending=$1
    if [[ ${private_bus_pid:-} =~ ^[0-9]+$ ]]; then
      kill -TERM "$private_bus_pid" 2>/dev/null || true
    fi
  }
  trap cleanup_private_bus EXIT
  trap 'request_private_bus_stop 130' INT
  trap 'request_private_bus_stop 143' TERM
  bus_address_file=$(mktemp "${TMPDIR:-/tmp}/capture-dbus-address.XXXXXX")
  dbus-daemon --session --nofork --print-address=1 > "$bus_address_file" 2>/dev/null &
  private_bus_pid=$!
  set +e
  for _ in {1..200}; do
    [[ -s $bus_address_file ]] && break
    [[ -n ${private_bus_pending:-} ]] && break
    kill -0 "$private_bus_pid" 2>/dev/null || break
    sleep 0.05
  done
  if [[ -s $bus_address_file ]]; then
    if ! IFS= read -r private_bus_address < "$bus_address_file"; then
      private_bus_address=
    fi
  fi
  set -e
  rm -f "$bus_address_file"
  bus_address_file=
  if [[ -n ${private_bus_pending:-} ]]; then
    cleanup_private_bus
    exit "$private_bus_pending"
  fi
  if [[ -z ${private_bus_address:-} || ! ${private_bus_pid:-} =~ ^[0-9]+$ ]]; then
    cleanup_private_bus
    echo "could not start private D-Bus session" >&2
    exit 1
  fi
  export DBUS_SESSION_BUS_ADDRESS="$private_bus_address"
  trap 'cleanup_private_bus; exit 130' INT
  trap 'cleanup_private_bus; exit 143' TERM
fi
cd "$(dirname "$0")/.."

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
export SDL_AUDIODRIVER=dummy
export ALSOFT_DRIVERS=null
tml=${TML_DIR:-$HOME/.local/share/Steam/steamapps/common/tModLoader}
if [[ ! -f $tml/tModLoader.dll || ! -f $tml/tMLMod.targets ]]; then
  echo "tModLoader not found at $tml (set TML_DIR to your tModLoader install)" >&2
  exit 1
fi
if [[ ! -f dist/gravekeeper-npc.tmod ]]; then
  echo "dist/gravekeeper-npc.tmod not found: run scripts/gate.sh first" >&2
  exit 1
fi

shots=(shop chat progress boss lead-hunt config)
save=$PWD/.cache/capture
out=$save/out
world=GravekeeperNPCCapture
rm -rf "$save"
mkdir -p "$save/Mods" "$save/Worlds" "$save/home/.steam" "$out"

# Isolate tModLoader's logs and runtime directory under the repo-local capture save.
run_tml=$save/tml
mkdir -p "$run_tml/tModLoader-Logs"
for entry in "$tml"/*; do
  if [[ $(basename "$entry") == tModLoader-Logs ]]; then
    continue
  fi
  ln -s "$entry" "$run_tml/$(basename "$entry")"
done
rm -f "$run_tml/tModLoader.dll"
cp "$tml/tModLoader.dll" "$run_tml/tModLoader.dll"

# Build the test-only capture helper mod into the capture save; it is never part of dist/.
dotnet build capture/GravekeeperNPCCapture/GravekeeperNPCCapture.csproj -c Debug \
  -p:TmlDir="$tml" "-p:ExtraBuildModFlags=-tmlsavedirectory $save" > "$save/helper-build.log" 2>&1 || {
  tail -n 60 "$save/helper-build.log" >&2
  exit 1
}
if [[ ! -f $save/Mods/GravekeeperNPCCapture.tmod ]]; then
  echo "capture helper did not build into $save/Mods" >&2
  exit 1
fi

cp dist/gravekeeper-npc.tmod "$save/Mods/GravekeeperNPC.tmod"
printf '[\n  "GravekeeperNPC",\n  "GravekeeperNPCCapture"\n]\n' > "$save/Mods/enabled.json"
tml_version=$(sed -n 's/^tml_version=//p' scripts/tml-version.txt)
cat > "$save/config.json" <<EOF
{
  "Language": "en-US",
  "Fullscreen": false,
  "WindowMaximized": false,
  "WindowBorderless": true,
  "DisplayWidth": 1600,
  "DisplayHeight": 900,
  "UIScale": 1.0,
  "Zoom": 2.0,
  "MapEnabled": false,
  "AutoSave": false,
  "ShowItemText": true,
  "SeenFirstLaunchModderWelcomeMessage": true,
  "ShowFirstLaunchWelcomeMessage": false,
  "BetaUpgradeWelcomed144": true,
  "LastLaunchedTModLoaderVersion": "$tml_version"
}
EOF
real_home=$HOME
ln -sfn "$real_home/.local/share/Steam/linux64" "$save/home/.steam/sdk64"
ln -sfn "$real_home/.steam/steam.pid" "$save/home/.steam/steam.pid"
ln -sfn "$real_home/.steam/steam.pipe" "$save/home/.steam/steam.pipe"
ln -sfn "$real_home/.steam/steam.token" "$save/home/.steam/steam.token"
ln -sfn "$real_home/.steam/registry.vdf" "$save/home/.steam/registry.vdf"

export LD_LIBRARY_PATH="$tml/Libraries/Native/Linux${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"

# tModLoader's client needs a running Steam client. Start a temporary headless one on its own Xvfb
# when none is running, and stop only the processes started here.
steam_display=
steam_xvfb_pid=
steam_start_pid=
started_steam=0
steam_pids_before=$save/steam-pids-before.txt
ps -eo pid=,comm= | awk '$2 == "steam" || $2 == "steamwebhelper" { print $1 }' > "$steam_pids_before"
steam_live=0
if [[ -s $real_home/.steam/steam.pid ]]; then
  current_steam_pid=$(cat "$real_home/.steam/steam.pid" 2>/dev/null || true)
  if [[ -n $current_steam_pid ]] && kill -0 "$current_steam_pid" 2>/dev/null && ps -eo comm= | grep -qx steamwebhelper; then
    steam_live=1
  fi
fi
if (( ! steam_live )); then
  started_steam=1
  for n in $(seq 130 199); do
    if [[ ! -e /tmp/.X11-unix/X$n && ! -e /tmp/.X$n-lock ]]; then
      steam_display=$n
      break
    fi
  done
  if [[ -z $steam_display ]]; then
    echo "no free X display for Steam" >&2
    exit 1
  fi
  Xvfb ":$steam_display" -screen 0 1024x768x24 -nolisten tcp > "$save/steam-xvfb.log" 2>&1 &
  steam_xvfb_pid=$!
  sleep 1
  setsid env DISPLAY=":$steam_display" steam -silent -nobrowser -noreactlogin -nobootstrapupdate -skipinitialbootstrap \
    > "$save/steam.log" 2>&1 &
  steam_start_pid=$!
  deadline=$((SECONDS + 60))
  while (( SECONDS < deadline )); do
    if ps -eo comm= | grep -qx steamwebhelper; then
      sleep 20
      break
    fi
    sleep 1
  done
  if ! ps -eo comm= | grep -qx steamwebhelper; then
    echo "temporary Steam did not start" >&2
    tail -n 40 "$save/steam.log" >&2 || true
    exit 1
  fi
fi

client_pid=
gen_pid=
cleanup() {
  set +e
  trap - EXIT INT TERM
  if [[ -n ${gen_pid:-} ]] && kill -0 "$gen_pid" 2>/dev/null; then
    kill "$gen_pid" 2>/dev/null
    wait "$gen_pid" 2>/dev/null
  fi
  if [[ -n ${client_pid:-} ]]; then
    for _ in 1 2 3; do
      kill -0 "$client_pid" 2>/dev/null || break
      sleep 1
    done
    kill -- -"$client_pid" 2>/dev/null
    kill "$client_pid" 2>/dev/null
    sleep 1
    kill -9 -- -"$client_pid" 2>/dev/null
    wait "$client_pid" 2>/dev/null
  fi
  if (( started_steam )); then
    DISPLAY=":$steam_display" steam -shutdown >/dev/null 2>&1 || true
    sleep 4
    if [[ -n ${steam_start_pid:-} ]]; then
      kill -TERM -- -"$steam_start_pid" 2>/dev/null || true
      sleep 2
      kill -KILL -- -"$steam_start_pid" 2>/dev/null || true
    fi
    if [[ -n ${steam_xvfb_pid:-} ]] && kill -0 "$steam_xvfb_pid" 2>/dev/null; then
      kill "$steam_xvfb_pid" 2>/dev/null || true
      wait "$steam_xvfb_pid" 2>/dev/null || true
    fi
  fi
  cleanup_private_bus
}
trap cleanup EXIT INT TERM

# Generate a fresh small world on a dedicated server so the client opens the same fixed scene.
genlog=$save/gen.log
fifo=$save/gen.stdin
mkfifo "$fifo"
exec 3<>"$fifo"
port=$((20000 + (RANDOM % 20000)))
( cd "$run_tml" && exec env -u GRAVEKEEPER_NPC_CAPTURE dotnet "$run_tml/tModLoader.dll" \
    -server -nosteam -tmlsavedirectory "$save" -modpath "$save/Mods" \
    -world "$save/Worlds/$world.wld" -autocreate 1 -seed gravekeeper-npc-capture -worldname "$world" -port "$port" ) \
  <&3 > "$genlog" 2>&1 &
gen_pid=$!
deadline=$((SECONDS + 180))
ready=0
while (( SECONDS < deadline )); do
  if ! kill -0 "$gen_pid" 2>/dev/null; then
    echo "world generation server exited early" >&2
    tail -n 60 "$genlog" >&2 || true
    exit 1
  fi
  if grep -q 'Server started' "$genlog" 2>/dev/null; then
    ready=1
    break
  fi
  sleep 1
done
if (( ! ready )); then
  echo "timed out generating the capture world" >&2
  tail -n 80 "$genlog" >&2 || true
  exit 1
fi
printf 'exit\n' >&3
wait "$gen_pid" || true
gen_pid=
exec 3>&-
rm -f "$fifo"
printf '[\n  "GravekeeperNPC",\n  "GravekeeperNPCCapture"\n]\n' > "$save/Mods/enabled.json"

export CAPTURE_SAVE="$save" CAPTURE_TML="$run_tml"
export CAPTURE_WORLD="$world" CAPTURE_OUT="$out"
clientlog=$run_tml/tModLoader-Logs/client.log

run_client() {
  local logfile=$1
  local player_only=$2
  rm -f "$clientlog"
  export CAPTURE_PLAYER_ONLY="$player_only"
  # A random starting display number avoids colliding with other Xvfb servers; -a then finds a free one from there.
  setsid xvfb-run -n "$((300 + RANDOM % 600))" -a -s "-screen 0 1600x900x24 -nolisten tcp" bash -c '
    export HOME="$CAPTURE_SAVE/home"
    export XDG_DATA_HOME="$CAPTURE_SAVE/home/.local/share"
    export XDG_CONFIG_HOME="$CAPTURE_SAVE/home/.config"
    export XDG_CACHE_HOME="$CAPTURE_SAVE/home/.cache"
    export LD_LIBRARY_PATH="$CAPTURE_TML/Libraries/Native/Linux${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
    export SDL_AUDIODRIVER=disk SDL_DISKAUDIOFILE=/dev/null ALSOFT_DRIVERS=null SDL_VIDEODRIVER=x11 GDK_BACKEND=x11 XDG_SESSION_TYPE=x11
    export GRAVEKEEPER_NPC_CAPTURE=1
    export GRAVEKEEPER_NPC_CAPTURE_PLAYER_ONLY="$CAPTURE_PLAYER_ONLY"
    export GRAVEKEEPER_NPC_CAPTURE_DIR="$CAPTURE_OUT"
    unset WAYLAND_DISPLAY
    cd "$CAPTURE_TML"
    if [[ $CAPTURE_PLAYER_ONLY == 1 ]]; then
      ( sleep 8; for _ in 1 2 3 4 5 6 7 8 9 10; do xdotool mousemove 800 806; sleep 0.3; xdotool mousedown 1; sleep 0.2; xdotool mouseup 1; sleep 1.5; done ) &
      exec dotnet "$CAPTURE_TML/tModLoader.dll" -nosteam -nosound \
        -tmlsavedirectory "$CAPTURE_SAVE" -modpath "$CAPTURE_SAVE/Mods"
    else
      exec dotnet "$CAPTURE_TML/tModLoader.dll" -nosteam -nosound \
        -tmlsavedirectory "$CAPTURE_SAVE" -modpath "$CAPTURE_SAVE/Mods" \
        -skipselect "Capture:$CAPTURE_WORLD"
    fi
  ' > "$logfile" 2>&1 &
  client_pid=$!

  local deadline=$((SECONDS + 300))
  local captured=0
  while (( SECONDS < deadline )); do
    if grep -q 'GRAVEKEEPER_NPC_CAPTURE DONE' "$clientlog" 2>/dev/null; then
      captured=1
      break
    fi
    if grep -q 'GRAVEKEEPER_NPC_CAPTURE FAIL' "$clientlog" 2>/dev/null; then
      break
    fi
    if grep -q 'Please ensure Steam is logged in\|/FATAL]' "$clientlog" 2>/dev/null; then
      break
    fi
    if ! kill -0 "$client_pid" 2>/dev/null; then
      break
    fi
    sleep 1
  done
  if grep -q 'GRAVEKEEPER_NPC_CAPTURE FAIL' "$clientlog" 2>/dev/null; then
    echo "capture mode reported a failure" >&2
    grep 'GRAVEKEEPER_NPC_CAPTURE' "$clientlog" >&2 || true
    exit 1
  fi
  if (( ! captured )); then
    echo "timed out waiting for the capture run" >&2
    tail -n 100 "$clientlog" >&2 || true
    tail -n 40 "$logfile" >&2 || true
    exit 1
  fi
  for _ in 1 2 3 4 5; do
    if ! kill -0 "$client_pid" 2>/dev/null; then break; fi
    sleep 1
  done
  kill -- -"$client_pid" 2>/dev/null || true
  sleep 1
  kill -9 -- -"$client_pid" 2>/dev/null || true
  wait "$client_pid" 2>/dev/null || true
  client_pid=
}

# First client pass creates the Capture player at PostSetupContent, then exits from the main menu.
run_client "$save/player.stdout.log" 1
run_client "$save/client.stdout.log" 0
trap - EXIT INT TERM

for shot in "${shots[@]}"; do
  if [[ ! -s $out/$shot.png ]]; then
    echo "missing capture $out/$shot.png" >&2
    exit 1
  fi
done

python3 - "$out" <<'PY'
import shutil
import sys
from pathlib import Path
from PIL import Image, ImageStat

out = Path(sys.argv[1])
dest = Path("docs/screenshots")
names = ["lead-hunt.png", "shop.png", "chat.png", "progress.png", "boss.png", "config.png"]
failed = False
for name in names:
    path = out / name
    if not path.is_file():
        print(f"missing capture {path}", file=sys.stderr)
        failed = True
        continue
    im = Image.open(path).convert("RGB")
    w, h = im.size
    stat = ImageStat.Stat(im)
    mean = sum(stat.mean) / 3.0
    spread = max(stat.stddev)
    print(f"{name}: {w}x{h} mean={mean:.1f} spread={spread:.1f}")
    if w != 1600 or h != 900:
        print(f"  rejected: expected 1600x900, got {im.size}", file=sys.stderr)
        failed = True
    if mean < 45.0 or spread < 20.0:
        print("  rejected: dark or blank", file=sys.stderr)
        failed = True
if failed:
    sys.exit(1)
dest.mkdir(parents=True, exist_ok=True)
for name in names:
    shutil.copyfile(out / name, dest / name)
print("captured docs/screenshots/" + ", ".join(names))
PY
echo "Captured ${shots[*]}"
