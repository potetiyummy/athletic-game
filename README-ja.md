# Athletic Game

[English](README-en.md) | [日本語](README-ja.md) | [한국어](README-ko.md) | [简体中文](README-zh-CN.md) | [繁體中文](README-zh-TW.md)

Nintendo Switch の Pro Controller（キーボードも可）で遊べる、Windows 向けの 6 ステージ制アスレチックゲームです。全ステージを一度も落ちずに駆け抜けて完全制覇を目指しましょう。Unity 製です。

> 本作は非公式のファンメイド作品です。特定のテレビ番組・放送局とは一切関係ありません。

## ダウンロードと起動

1. [Releases](../../releases) から `AthleticGame-v1.0-win64.zip` をダウンロードします。
2. zip をフォルダごと展開します（zip の中から直接 exe を起動しないでください）。
3. Pro Controller を接続（USB または Bluetooth）して、`AthleticGame.exe` を起動します。

動作環境: Windows 10/11 (64bit)

## ステージ

| # | ステージ | 遊び方 |
|---|---|---|
| 1 | クインタプルステップ | ボタン長押しでパワーを溜め、離してジャンプ。沈む足場を渡る |
| 2 | ログバランス | 傾いた方向に左スティックを倒して 14 秒間バランスを保つ |
| 3 | サーモンラダー | 左スティックを「下→上」に弾いて 8 段登る |
| 4 | ジャンプハング | 振り子が前方の頂点に来た瞬間にボタン |
| 5 | そり立つ壁 | L/R を交互に連打して加速し、緑のゾーンでジャンプ。最後は連打でよじ登る |
| 6 | ロープクライム | L/R を交互に連打して登る。同じ側の連打は握力ダウン |

失敗するとそのステージの最初からやり直しです。ベストタイムはコンティニューなしでクリアした場合のみ保存されます。

## 操作

| 操作 | Pro Controller | キーボード |
|---|---|---|
| 決定 / ジャンプ | B / A / Y / X | Space, Enter, Z |
| バランス / ラダー | 左スティック（十字キー可） | 矢印キー |
| 連打 | L / ZL と R / ZR | A と D |
| タイトルへ戻る | + ボタン | Esc |

成功・失敗時にコントローラーが振動します。

## ソースからビルド

1. Unity 6000.0.62f1 をインストールします（Unity 2022.3 LTS 以降でも動作する想定です）。
2. このリポジトリを Unity プロジェクトとして開きます（Input System パッケージは自動で入ります）。
3. 再生ボタンで実行、または `Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildWindows` で `Build/AthleticGame/` にビルドできます。

画像素材は `Assets/Resources/Sprites/` にあり、同名ファイルで差し替え可能です。`python Tools/make_assets.py`（Pillow が必要）で再生成もできます。
