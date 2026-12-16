@echo off
cd /d "%~dp0"
rem Dot fonts for the notebook and settings screens, found anywhere under assets.
for /r assets %%F in (x12y12pxMaruMinya.ttf) do if exist "%%F" set "FONT_BODY=%%F"
for /r assets %%F in (x14y24pxHeadUpDaisy.ttf) do if exist "%%F" set "FONT_LATIN=%%F"
for /r assets %%F in (EnkaDotGothic24.ttf) do if exist "%%F" set "FONT_HEADER=%%F"
for /r assets %%F in (Melonano_Ver.1.0.ttf) do if exist "%%F" set "FONT_TITLE=%%F"
for /r assets %%F in (madoufmg.ttf) do if exist "%%F" set "FONT_CAPTION=%%F"
set FONTRES=
if defined FONT_BODY set FONTRES=%FONTRES% "/resource:%FONT_BODY%,font-body.ttf"
if defined FONT_LATIN set FONTRES=%FONTRES% "/resource:%FONT_LATIN%,font-latin.ttf"
if defined FONT_HEADER set FONTRES=%FONTRES% "/resource:%FONT_HEADER%,font-header.ttf"
if defined FONT_TITLE set FONTRES=%FONTRES% "/resource:%FONT_TITLE%,font-title.ttf"
if defined FONT_CAPTION set FONTRES=%FONTRES% "/resource:%FONT_CAPTION%,font-caption.ttf"
set "ARTBUILD=/target:winexe /out:Dinoside.exe /resource:art\species.zip,species.zip"
if /i "%~1"=="paint" set "ARTBUILD=/target:exe /main:PaintSpecies /out:tests\output\PaintSpecies.exe tools\PaintSpecies.cs /define:PAINT"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /reference:System.IO.Compression.dll %ARTBUILD% /win32icon:art\Dinoside.ico /resource:art\Dinoside.ico,Dinoside.ico %FONTRES% /resource:data\readings.tsv,readings.tsv /resource:data\notes.tsv,notes.tsv /resource:data\sizes.tsv,sizes.tsv /resource:data\species.tsv,species.tsv /resource:data\flora.tsv,flora.tsv /resource:art\valleys.png,valleys.png /resource:art\ravine.png,ravine.png /resource:art\fauna1.png,fauna1.png /resource:art\fauna2.png,fauna2.png /resource:art\fauna3.png,fauna3.png /resource:art\episodes.png,episodes.png /resource:art\jungle.png,jungle.png /resource:art\marine.png,marine.png /resource:art\ford.png,ford.png /resource:art\polar.png,polar.png /resource:art\bones.png,bones.png /resource:art\grove.png,grove.png /resource:art\boughs.png,boughs.png /resource:art\wide-0.bin,wide-0.bin /resource:art\wide-1.bin,wide-1.bin /resource:art\wide-2.bin,wide-2.bin /resource:art\wide-3.bin,wide-3.bin /resource:art\wide-4.bin,wide-4.bin /resource:art\wide-5.bin,wide-5.bin /resource:art\wide-6.bin,wide-6.bin /resource:art\wide-7.bin,wide-7.bin /resource:art\wide-8.bin,wide-8.bin /resource:art\wide-9.bin,wide-9.bin /resource:art\wide-10.bin,wide-10.bin /resource:art\wide-11.bin,wide-11.bin /resource:art\ptera-rich.png,ptera-rich.png /resource:art\arch-rich.png,arch-rich.png src\Habitat.cs src\Jungle.cs src\Wings.cs src\Seasons.cs src\Delta.cs src\Panorama.cs src\Grove.cs src\Nature.cs src\Pixel.cs src\AppBar.cs src\Life.cs src\Gait.cs src\Family.cs src\Polar.cs src\Skylight.cs src\Save.cs src\Continuity.cs src\Journal.cs src\Shoal.cs src\Ford.cs src\Preferences.cs src\Ecology.cs src\Motion.cs src\Diagnostics.cs src\Atmosphere.cs src\Volcano.cs src\Clock.cs src\Episodes.cs src\World.cs src\Landscape.cs src\FieldForms.cs src\Creatures.cs src\Dinoside.cs







