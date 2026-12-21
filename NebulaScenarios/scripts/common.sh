# shellcheck shell=bash
# Shared by instance.sh and stop.sh for instance $name: where it lives under Wine and how to find its process.
# Set the variables to change the defaults.
WINE="${WINE:-wine}"
export WINEPREFIX="${WINEPREFIX:-$HOME/.wine}"
drive_c="$WINEPREFIX/drive_c"
DSP_GAME_DIR="${DSP_GAME_DIR:-$drive_c/Program Files (x86)/Steam/steamapps/common/Dyson Sphere Program}"
# Instances, each in a folder of its name; must lie in drive_c.
DSP_TEST_DIR="${DSP_TEST_DIR:-$drive_c/DSP-Test}"
# A played install's documents folder, which new instances copy their start data from.
DSP_DOCUMENTS="${DSP_DOCUMENTS:-$drive_c/users/$USER/Documents/Dyson Sphere Program}"
DSP_STEAM_EXE="${DSP_STEAM_EXE:-C:\\Program Files (x86)\\Steam\\steam.exe}"
# Plugin folders of other mods, separated by ":", that instance.sh copies into each instance's BepInEx/plugins on every start.
DSP_TEST_PLUGINS="${DSP_TEST_PLUGINS:-}"
# Seconds an instance gets to quit before stop.sh kills it
DSP_STOP_GRACE="${DSP_STOP_GRACE:-30}"

fail() { echo "$*" >&2; exit 1; }

dir="$DSP_TEST_DIR/${name:?}"
[[ "$dir" == "$drive_c/"* ]] || fail "DSP_TEST_DIR must lie in $drive_c"
rel="${dir#"$drive_c/"}"
win_dir="C:\\${rel//\//\\}"
# ps shows a Wine process by its Windows path, as instance.sh starts it.
process="$(printf '%s' "${win_dir#C:}\\DSPGAME.exe" | sed 's/[][\\.^$*+?(){}|]/\\&/g')"
running() { pgrep -f "$process" >/dev/null; }
