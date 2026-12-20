#!/usr/bin/env bash
# Start scenario test instance NAME (host, clientA or clientB) under Wine on macOS or Linux, set up first: own BepInEx
# and documents folders, links into the game, a copy of the agent. Rest = game args. Settings: see common.sh.
set -euo pipefail
name="${1:?usage: $0 NAME [game args]}"
shift
scripts="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
source "$scripts/common.sh"
agent="$(dirname "$scripts")/NebulaScenarios.Agent/bin"
plugins=(nebula-NebulaMultiplayerMod nebula-NebulaMultiplayerModApi)

[[ -f "$agent/NebulaScenarios.Agent.dll" ]] || fail "Scenario agent not built: $agent"
[[ -f "$DSP_GAME_DIR/DSPGAME.exe" ]] || fail "Game not found: $DSP_GAME_DIR"
for plugin in "${plugins[@]}"; do
  [[ -d "$DSP_GAME_DIR/BepInEx/plugins/$plugin" ]] || fail "Nebula not built into the game: $plugin missing"
done
running && fail "$name still runs; stop it first with stop.sh $name"

# Own documents folder (saves, options, the menu demo's temp save) through the game's Configs/path.txt,
# so instances starting together do not lock each other's files.
[[ -L "$dir/Configs" ]] && rm "$dir/Configs"
mkdir -p "$dir/Configs" "$dir/BepInEx/config" "$dir/BepInEx/plugins"
printf '%s/' "${win_dir//\\//}" >"$dir/Configs/path.txt"
# Without achievement data the game stops before the main menu, and without options it waits on its language choice.
docs="$dir/Dyson Sphere Program"
mkdir -p "$docs"
for data in Achievement Property options.xml; do
  [[ -e "$docs/$data" ]] && continue
  [[ -e "$DSP_DOCUMENTS/$data" ]] || fail "$DSP_DOCUMENTS/$data missing: start the game once without mods"
  cp -R "$DSP_DOCUMENTS/$data" "$docs/"
done

# Links to the game's files, BepInEx core and the Nebula plugins; what the instance has of its own stays.
for link in "$dir"/* "$dir"/BepInEx/* "$dir"/BepInEx/plugins/*; do
  if [[ -L "$link" && ! -e "$link" ]]; then rm "$link"; fi
done
for entry in "$DSP_GAME_DIR"/*; do
  link="$dir/$(basename "$entry")"
  [[ -e "$link" && ! -L "$link" ]] || ln -sfn "$entry" "$link"
done
ln -sfn "$DSP_GAME_DIR/BepInEx/core" "$dir/BepInEx/core"
for plugin in "${plugins[@]}"; do
  ln -sfn "$DSP_GAME_DIR/BepInEx/plugins/$plugin" "$dir/BepInEx/plugins/$plugin"
done
# Copied, not linked: Wine may not read the checkout (macOS privacy folders such as Desktop).
rm -rf "$dir/BepInEx/plugins/nebula-ScenarioAgent"
cp -R "$agent" "$dir/BepInEx/plugins/nebula-ScenarioAgent"
IFS=: read -ra test_plugins <<<"$DSP_TEST_PLUGINS"
for plugin in ${test_plugins[@]+"${test_plugins[@]}"}; do
  [[ -d "$plugin" ]] || fail "DSP_TEST_PLUGINS: $plugin is not a folder"
  rm -rf "${dir:?}/BepInEx/plugins/$(basename "$plugin")"
  cp -R "$plugin" "$dir/BepInEx/plugins/$(basename "$plugin")"
done

# Detached from the terminal; $1 = log of Wine's own output. Not via nohup, which as a macOS system binary drops DYLD_*.
background() {
  local log="$1"
  shift
  (
    trap '' HUP
    exec "$WINE" "$@"
  ) </dev/null >>"$log" 2>&1 &
  disown
}

# The game quits unless Steam runs logged in. ActiveUser stays set after Steam was killed, so reset it before a start.
steam_user() {
  "$WINE" reg query 'HKCU\Software\Valve\Steam\ActiveProcess' /v ActiveUser 2>/dev/null | tr -d '\r' | awk '/ActiveUser/ {print $3}'
}
if ! pgrep -if 'Steam\\steam\.exe' >/dev/null; then
  "$WINE" reg add 'HKCU\Software\Valve\Steam\ActiveProcess' /v ActiveUser /t REG_DWORD /d 0 /f >/dev/null 2>&1
  echo "Starting Steam..."
  background "$DSP_TEST_DIR/steam-wine.log" "$DSP_STEAM_EXE" -silent
fi
tries=90
until [[ "$(steam_user)" =~ ^0x0*[1-9a-f] ]]; do
  ((--tries)) || fail "Steam not logged in after 3 minutes"
  sleep 2
done

# Like Steam starts it: the game folder as working directory, the app id in the environment.
cd "$dir"
export SteamAppId=1366540 SteamGameId=1366540
background "$dir/wine.log" "$win_dir\\DSPGAME.exe" -logFile "$win_dir\\player.log" "$@"
