# Athletic Game

[English](README-en.md) | [日本語](README-ja.md) | [한국어](README-ko.md) | [简体中文](README-zh-CN.md) | [繁體中文](README-zh-TW.md)

一款適用於 Windows 的六關障礙賽遊戲，支援使用任天堂 Switch Pro 控制器（也可使用鍵盤）遊玩。一次通過所有關卡，成為完全征服者。使用 Unity 製作。

> 本作為非官方的同人作品，與任何電視節目或電視台皆無關聯。

## 下載與安裝

1. 從 [Releases](../../releases) 下載安裝程式：
   - `Athletic_Game-v1.0.6-installer-64bit.exe` — 適用於 64 位元 Windows（大多數電腦）
   - `Athletic_Game-v1.0.6-installer-32bit.exe` — 適用於 32 位元 Windows
2. 執行安裝程式。安裝語言會自動依 Windows 顯示語言決定（不支援時為日文），可在第一個畫面變更（日本語 / English / 한국어 / 简体中文 / 繁體中文）。
3. 預設設定：**為所有使用者安裝** = 開啟，**建立桌面捷徑** = 關閉，安裝位置 = `<系統磁碟>:\Program Files\Athletic-Game\`（可變更）。
   - 為所有使用者安裝，或安裝到 Program Files 等受保護的資料夾，需要系統管理員權限。此時安裝按鈕上會顯示 UAC 盾牌圖示，Windows 會顯示確認視窗。取消勾選「為所有使用者安裝」並選擇自己有寫入權限的資料夾（預設 `%LOCALAPPDATA%\Programs\Athletic-Game`），即可不需系統管理員權限安裝。
4. 連接 Pro 控制器（USB 或藍牙），從開始功能表執行 **Athletic Game**。

執行環境：Windows 10/11。v1.0 中仍保留原本的 zip 版（`AthleticGame-v1.0-win64.zip`）。

更新檢查：啟動時會顯示「正在檢查更新...」，並向 GitHub Releases 查詢新版本。若有新版本，可選擇**更新**（下載對應的安裝程式，驗證 SHA-256 後執行）或**略過此版本**。離線時將直接啟動。

發行結構：每個版本包含一個很小的安裝程式（`Athletic_Game-v{version}-installer-{32|64}bit.exe`）和遊戲本體（`Athletic_Game-v{version}-app-{32|64}bit.zip`）。安裝程式一律下載**最新**版應用程式（驗證 SHA-256）。在已安裝的環境再次執行即為更新：安裝位置、桌面捷徑和適用使用者維持目前設定，只替換有變更的檔案，遊戲產生的檔案（如存檔）不會被更動。

解說與3D回放：毛豆泥（ずんだもん）會依遊戲狀況進行解說（字幕+語音，在標題畫面按 `C` 鍵開關）。失敗或通關後按 R 鍵（鍵盤為 D）可觀看**3D回放**：關卡以3D模型重建，可用搖桿旋轉鏡頭（L=慢動作，R=暫停，A=返回）。語音：VOICEVOX:ずんだもん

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
3. 按下播放執行，或執行 `Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows64` 建置到 `Build/win64/`。

圖片素材位於 `Assets/Resources/Sprites/`，可用同名檔案替換。也可透過 `python Tools/make_assets.py`（需要 Pillow）重新產生。
