set -euo pipefail
cd "$(dirname "$0")"
game=${GTA_DIR:?Set GTA_DIR to the GTA V Enhanced installation directory in WSL}
win=$(wslpath -w "$PWD")
g=$(wslpath -w "$game")
csc=${CSC:-"$PWD/out/compiler/csc.exe"}
test -f "$csc" || { echo "Set CSC to Roslyn csc.exe (Linux path)"; exit 1; }
mkdir -p out
mkdir -p out/scripts
args=(/reference:netstandard.dll "/reference:$g\ScriptHookVDotNet3.dll")
for lib in iFruitAddon2 LemonUI.SHVDN3 NAudio NAudio.Core NAudio.WinMM NAudio.Wasapi; do
    args+=("/reference:$g\scripts\\$lib.dll")
done
src=()
for f in *.cs Properties/*.cs; do src+=("$(wslpath -w "$PWD/$f")"); done
"$csc" /nologo /target:library /platform:x64 /optimize+ /deterministic "/out:$win\out\RoutePilot.dll" "${args[@]}" "${src[@]}"
sha256sum out/RoutePilot.dll
"$csc" /nologo /target:exe "/out:$win\out\Checks.exe" "$win\NavigationSettings.cs" "$win\tests\BaselineTests.cs" "$win\Main.cs" "$win\NavManager.cs" "$win\NavInfo.cs" "$win\RouteTrace.cs" "$win\Landmarks.cs"
/mnt/c/Windows/System32/WindowsPowerShell/v1.0/powershell.exe -NoProfile -Command "Set-Location -LiteralPath '$win\out'; & '$win\out\Checks.exe'; exit \$LASTEXITCODE"
cp "$game/scripts/NAudio.Core.dll" out/
"$csc" /nologo /target:exe /reference:netstandard.dll "/reference:$win\out\NAudio.Core.dll" "/out:$win\out\VolumeTests.exe" "$win\NavigationSettings.cs" "$win\tests\VolumeTests.cs" "$win\Audio.cs"
/mnt/c/Windows/System32/WindowsPowerShell/v1.0/powershell.exe -NoProfile -Command "Set-Location -LiteralPath '$win\out'; & '$win\out\VolumeTests.exe'; exit \$LASTEXITCODE"

if [[ -n "${SCRIPT_SETTINGS_SOURCE:-}" ]]; then
    "$csc" /nologo /target:exe "/out:$win\out\SettingsTests.exe" "$(wslpath -w "$SCRIPT_SETTINGS_SOURCE")" "$win\tests\SettingsTests.cs" "$win\NavigationSettings.cs"
    /mnt/c/Windows/System32/WindowsPowerShell/v1.0/powershell.exe -NoProfile -Command "& '$win\out\SettingsTests.exe'; exit \$LASTEXITCODE"
fi
