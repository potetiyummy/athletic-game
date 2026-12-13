# Athletic Game

[English](README-en.md) | [日本語](README-ja.md) | [한국어](README-ko.md) | [简体中文](README-zh-CN.md) | [繁體中文](README-zh-TW.md)

A six-stage obstacle-course game for Windows, playable with a Nintendo Switch Pro Controller (or the keyboard). Clear every stage in one run to become the champion. Made with Unity.

> This is an unofficial fan-made game. It is not affiliated with or endorsed by any TV show or broadcaster.

## Download & run

1. Download `AthleticGame-v1.0-win64.zip` from [Releases](../../releases).
2. Extract the whole zip (do not run the exe from inside the archive).
3. Connect your Pro Controller (USB or Bluetooth), then run `AthleticGame.exe`.

Requirements: Windows 10/11, 64-bit.

## Stages

| # | Stage | How to play |
|---|---|---|
| 1 | Quintuple Steps | Hold the button to charge, release to jump across sinking platforms |
| 2 | Log Balance | Tilt the left stick toward the lean to stay balanced for 14 s |
| 3 | Salmon Ladder | Flick the left stick down, then up, to push the bar up 8 rungs |
| 4 | Jump Hang | Press the button when the swing reaches its forward peak |
| 5 | Warped Wall | Alternate L/R to build speed, jump in the green zone, then mash to climb |
| 6 | Rope Climb | Alternate L/R to climb; repeating one side drains your grip |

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
3. Press Play, or run `Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows` to build into `Build/AthleticGame/`.

Image assets live in `Assets/Resources/Sprites/` and can be replaced with files of the same name. They can be regenerated with `python Tools/make_assets.py` (requires Pillow).
