# Athletic Game

[English](README-en.md) | [日本語](README-ja.md) | [한국어](README-ko.md) | [简体中文](README-zh-CN.md) | [繁體中文](README-zh-TW.md)

一款适用于 Windows 的六关障碍赛游戏，支持使用任天堂 Switch Pro 手柄（也可使用键盘）游玩。一次性通过所有关卡，成为完全征服者。使用 Unity 制作。

> 本作为非官方的同人作品，与任何电视节目或电视台均无关联。

## 下载与安装

1. 从 [Releases](../../releases) 下载安装程序：
   - `Athletic_Game-v1.0.6-installer-64bit.exe` — 适用于 64 位 Windows（大多数电脑）
   - `Athletic_Game-v1.0.6-installer-32bit.exe` — 适用于 32 位 Windows
2. 运行安装程序。安装语言会自动跟随 Windows 显示语言（不支持时为日语），可在第一个界面更改（日本語 / English / 한국어 / 简体中文 / 繁體中文）。
3. 默认设置：**为所有用户安装** = 开启，**创建桌面快捷方式** = 关闭，安装位置 = `<系统盘>:\Program Files\Athletic-Game\`（可更改）。
   - 为所有用户安装，或安装到 Program Files 等受保护的文件夹，需要管理员权限。此时安装按钮上会显示 UAC 盾牌图标，Windows 会弹出确认窗口。取消勾选“为所有用户安装”并选择自己有写入权限的文件夹（默认 `%LOCALAPPDATA%\Programs\Athletic-Game`），即可无需管理员权限安装。
4. 连接 Pro 手柄（USB 或蓝牙），从开始菜单运行 **Athletic Game**。

运行环境：Windows 10/11。v1.0 中仍保留原来的 zip 版（`AthleticGame-v1.0-win64.zip`）。

更新检查：启动时会显示“正在检查更新...”，并向 GitHub Releases 查询新版本。如有新版本，可选择**更新**（下载对应的安装程序，校验 SHA-256 后运行）或**跳过此版本**。离线时将直接启动。

发行结构：每个版本包含一个很小的安装程序（`Athletic_Game-v{version}-installer-{32|64}bit.exe`）和游戏本体（`Athletic_Game-v{version}-app-{32|64}bit.zip`）。安装程序始终下载**最新**版应用（校验 SHA-256）。在已安装的环境中再次运行即为更新：安装位置、桌面快捷方式和适用用户保持当前设置，只替换有变化的文件，游戏生成的文件（如存档）不会被改动。

解说与3D回放：僵尸豆泥（ずんだもん）会根据游戏情况进行解说（字幕+语音，在标题画面按 `C` 键开关）。失败或通关后按 R 键（键盘为 D）可观看**3D回放**：关卡以3D模型重建，可用摇杆旋转镜头（L=慢动作，R=暂停，A=返回）。语音：VOICEVOX:ずんだもん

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
3. 点击播放运行，或执行 `Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows64` 构建到 `Build/win64/`。

图片素材位于 `Assets/Resources/Sprites/`，可用同名文件替换。也可通过 `python Tools/make_assets.py`（需要 Pillow）重新生成。
