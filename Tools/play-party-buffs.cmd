@echo off
setlocal
set "GAME=E:\zbuilds\sweet-citadel2-v51"
if not "%~1"=="" set "GAME=%~1"
start "" /D "%GAME%" "%GAME%\Zenonia.exe" --map sunshoreBeach1 --tp 37,38 --class cleric --level 30 --zoom 93 --visual-preset Anime --freeze-monsters --god --skill-ui "3=partybuffs" -screen-fullscreen 0 -screen-width 1600 -screen-height 900
