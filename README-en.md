# Athletic Game

[English](README-en.md) | [日本語](README-ja.md) | [한국어](README-ko.md) | [简体中文](README-zh-CN.md) | [繁體中文](README-zh-TW.md)

A ten-stage obstacle-course game for Windows, playable with a Nintendo Switch Pro Controller (or the keyboard). Clear every stage in one run to become the champion. Made with Unity.

> This is an unofficial fan-made game. It is not affiliated with or endorsed by any TV show or broadcaster.

## Download & install

1. Download the installer from [Releases](../../releases):
   - `Athletic_Game-v1.0.10-installer-64bit.exe` — for 64-bit Windows (most PCs)
   - `Athletic_Game-v1.0.10-installer-32bit.exe` — for 32-bit Windows
2. Run it. The installer language follows your Windows display language (Japanese if unsupported) and can be changed on the first screen (Japanese / English / Korean / Simplified Chinese / Traditional Chinese).
3. Defaults: **Install for all users** = on, **Create a desktop shortcut** = off, location = `<system drive>:\Program Files\Athletic-Game\` (changeable).
   - Installing for all users or into a protected folder such as Program Files needs administrator rights. In that case a UAC shield icon appears on the Install button and Windows asks for confirmation. Uncheck "Install for all users" and pick a folder you own (default `%LOCALAPPDATA%\Programs\Athletic-Game`) to install without administrator rights.
4. Connect your Pro Controller (USB or Bluetooth) and start **Athletic Game** from the Start menu.

Requirements: Windows 10/11. A portable zip (`AthleticGame-v1.0-win64.zip`) is still available in release v1.0.

Update check: on startup the game shows "Checking for updates..." and asks GitHub Releases for a newer version. If one exists you can choose **Update** (downloads the matching installer, verifies its SHA-256, and launches it) or **Skip this version**. If you are offline the game just continues.

Distribution: each release contains a tiny installer (`Athletic_Game-v{version}-installer-{32|64}bit.exe`) and the game itself (`Athletic_Game-v{version}-app-{32|64}bit.zip`). The installer always downloads the **latest** app package (SHA-256 verified). Running it again on an existing installation updates in place: install folder, desktop shortcut and user scope stay as they are, only changed files are replaced, and files the game created (e.g. save data) are never touched.

Commentary & 3D replay: a Zundamon commentary reacts to your play (subtitles + voice; press `C` on the title screen to toggle). After a failure or a clear, press R (keyboard: D) to watch a **3D replay**: the stage is rebuilt as 3D models and you can orbit the camera with the stick (L = slow motion, R = pause, A = back). Voice: VOICEVOX:ずんだもん.

## Stages

| # | Stage | How to play |
|---|---|---|
| 1 | Quintuple Steps | Hold the button to charge, release to jump across sinking platforms |
| 2 | Log Balance | Tilt the left stick toward the lean to stay balanced for 14 s |
| 3 | Salmon Ladder | Flick the left stick down, then up, to push the bar up 8 rungs |
| 4 | Jump Hang | Press the button when the swing reaches its forward peak |
| 5 | Warped Wall | Alternate L/R to build speed, jump in the green zone, then mash to climb |
| 6 | Rope Climb | Alternate L/R to climb; repeating one side drains your grip |
| 7 | Reverse Conveyor | Alternate L/R to run against the belt; jump hurdles with the A button |
| 8 | Jumping Spider | Hold L+R to brace the wall and flick the stick up; lean into the wind gusts |
| 9 | Dragon Glider | Swing with the stick while sliding down the rail, release at the right moment to land on the far platform |
| 10 | Wall Lifting | Mash the A button to lift the walls and slip under them with the stick |

Failing returns you to the start of that stage. Your best time is saved only for runs without continues.

## Controls

| Action | Pro Controller | Keyboard |
|---|---|---|
| Confirm / Jump | B / A / Y / X | Space, Enter, Z |
| Balance / Ladder | Left stick (or D-pad) | Arrow keys |
| Mash | L / ZL and R / ZR | A and D |
| Back to title | + button | Esc |

The controller rumbles on success and failure.

## Build from source

1. Install Unity 6000.0.62f1 (Unity 2022.3 LTS or later should also work).
2. Open this repository as a Unity project (the Input System package is installed automatically).
3. Press Play, or run `Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows64` to build into `Build/win64/`.

Image assets live in `Assets/Resources/Sprites/` and can be replaced with files of the same name. They can be regenerated with `python Tools/make_assets.py` (requires Pillow).
