# Athletic Game

[English](README-en.md) | [日本語](README-ja.md) | [한국어](README-ko.md) | [简体中文](README-zh-CN.md) | [繁體中文](README-zh-TW.md)

一款適用於 Windows 的六關障礙賽遊戲，支援使用任天堂 Switch Pro 控制器（也可使用鍵盤）遊玩。一次通過所有關卡，成為完全征服者。使用 Unity 製作。

> 本作為非官方的同人作品，與任何電視節目或電視台皆無關聯。

## 下載與執行

1. 從 [Releases](../../releases) 下載 `AthleticGame-v1.0-win64.zip`。
2. 將 zip 完整解壓縮到資料夾中（請勿直接在壓縮檔內執行 exe）。
3. 連接 Pro 控制器（USB 或藍牙），然後執行 `AthleticGame.exe`。

執行環境：Windows 10/11（64 位元）

## 關卡

| # | 關卡 | 玩法 |
|---|---|---|
| 1 | 五連踏台 | 按住按鈕蓄力，放開起跳，跨越會下沉的踏台 |
| 2 | 滾木平衡 | 朝傾斜的方向推左搖桿，維持平衡 14 秒 |
| 3 | 鮭魚梯 | 將左搖桿向下再向上快速撥動，向上攀登 8 級 |
| 4 | 跳躍懸掛 | 在擺錘到達前方最高點的瞬間按下按鈕 |
| 5 | 反彎牆 | 交替連按 L/R 加速，在綠色區域起跳，最後連按攀爬 |
| 6 | 繩索攀爬 | 交替連按 L/R 向上攀爬，同一側重複按會消耗握力 |

失敗後將從該關卡開頭重新開始。最佳成績僅在無續關通關時儲存。

## 操作

| 操作 | Pro 控制器 | 鍵盤 |
|---|---|---|
| 確認 / 跳躍 | B / A / Y / X | Space、Enter、Z |
| 平衡 / 攀梯 | 左搖桿（可用方向鍵） | 方向鍵 |
| 連按 | L / ZL 和 R / ZR | A 和 D |
| 返回標題 | + 鍵 | Esc |

成功或失敗時控制器會震動。

## 從原始碼建置

1. 安裝 Unity 6000.0.62f1（預計 Unity 2022.3 LTS 及以上版本也可執行）。
2. 將本儲存庫作為 Unity 專案開啟（Input System 套件會自動安裝）。
3. 按下播放執行，或執行 `Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows` 建置到 `Build/AthleticGame/`。

圖片素材位於 `Assets/Resources/Sprites/`，可用同名檔案替換。也可透過 `python Tools/make_assets.py`（需要 Pillow）重新產生。
