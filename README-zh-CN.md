# Athletic Game

[English](README-en.md) | [日本語](README-ja.md) | [한국어](README-ko.md) | [简体中文](README-zh-CN.md) | [繁體中文](README-zh-TW.md)

一款适用于 Windows 的六关障碍赛游戏，支持使用任天堂 Switch Pro 手柄（也可使用键盘）游玩。一次性通过所有关卡，成为完全征服者。使用 Unity 制作。

> 本作为非官方的同人作品，与任何电视节目或电视台均无关联。

## 下载与运行

1. 从 [Releases](../../releases) 下载 `AthleticGame-v1.0-win64.zip`。
2. 将 zip 完整解压到文件夹中（请勿直接在压缩包内运行 exe）。
3. 连接 Pro 手柄（USB 或蓝牙），然后运行 `AthleticGame.exe`。

运行环境：Windows 10/11（64 位）

## 关卡

| # | 关卡 | 玩法 |
|---|---|---|
| 1 | 五连踏台 | 按住按钮蓄力，松开起跳，跨越会下沉的踏台 |
| 2 | 滚木平衡 | 向倾斜的方向推左摇杆，保持平衡 14 秒 |
| 3 | 鲑鱼梯 | 将左摇杆向下再向上快速拨动，向上攀登 8 级 |
| 4 | 跳跃悬挂 | 在摆锤到达前方最高点的瞬间按下按钮 |
| 5 | 反弯墙 | 交替连按 L/R 加速，在绿色区域起跳，最后连按攀爬 |
| 6 | 绳索攀爬 | 交替连按 L/R 向上攀爬，同一侧重复按会消耗握力 |

失败后将从该关卡开头重新开始。最佳成绩仅在无续关通关时保存。

## 操作

| 操作 | Pro 手柄 | 键盘 |
|---|---|---|
| 确认 / 跳跃 | B / A / Y / X | Space、Enter、Z |
| 平衡 / 攀梯 | 左摇杆（可用方向键） | 方向键 |
| 连按 | L / ZL 和 R / ZR | A 和 D |
| 返回标题 | + 键 | Esc |

成功或失败时手柄会震动。

## 从源码构建

1. 安装 Unity 6000.0.62f1（预计 Unity 2022.3 LTS 及以上版本也可运行）。
2. 将本仓库作为 Unity 项目打开（Input System 包会自动安装）。
3. 点击播放运行，或执行 `Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows` 构建到 `Build/AthleticGame/`。

图片素材位于 `Assets/Resources/Sprites/`，可用同名文件替换。也可通过 `python Tools/make_assets.py`（需要 Pillow）重新生成。
