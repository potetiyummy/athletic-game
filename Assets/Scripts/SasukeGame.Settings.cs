// 設定画面 (タイトルで Rボタン / D キー): 設定 > ビデオ > 品質 (シンプル / リアル)・フレームレート (10〜120fps / 無制限)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Gfx;

public partial class SasukeGame
{
    public bool realQ = true;                  // 3Dリプレイの品質: false = シンプル / true = リアル
    static readonly int[] FpsList = { 10, 20, 30, 40, 50, 60, 70, 80, 90, 100, 110, 120, 0 };   // 0 = 無制限
    int fpsIdx = 5, setPage, setSel, setPrevV, setPrevH;

    void InitSettings()
    {
        realQ = PlayerPrefs.GetInt("quality", 1) == 1;
        int f = PlayerPrefs.GetInt("fps", 60); fpsIdx = 5;
        for (int i = 0; i < FpsList.Length; i++) if (FpsList[i] == f) fpsIdx = i;
        ApplyFps();
    }
    void ApplyFps()
    {
        QualitySettings.vSyncCount = 0;        // フレームレート上限を効かせるため
        Application.targetFrameRate = FpsList[fpsIdx] == 0 ? -1 : FpsList[fpsIdx];
    }
    void SaveSettings() { PlayerPrefs.SetInt("quality", realQ ? 1 : 0); PlayerPrefs.SetInt("fps", FpsList[fpsIdx]); PlayerPrefs.Save(); }
    void OpenSettings() { state = St.Settings; setPage = 0; setSel = 0; setPrevV = 0; setPrevH = 0; Beep(660, 0.06f); }
    string FpsText() { return FpsList[fpsIdx] == 0 ? "無制限" : FpsList[fpsIdx] + " fps"; }

    // ---- メインメニュー (タイトル): [プレイ] [設定] のボタン ----
    int titleSel, titlePrevX, titlePrevY;
    static readonly string[] TitleItems = { "プレイ", "設定" };
    void TitleStep()
    {
        int h = sx < -0.5f ? -1 : sx > 0.5f ? 1 : 0, v = sy < -0.5f ? -1 : sy > 0.5f ? 1 : 0;
        int d = (h != 0 && h != titlePrevX) ? h : (v != 0 && v != titlePrevY) ? v : 0;
        titlePrevX = h; titlePrevY = v;
        if (d != 0) { titleSel = (titleSel + d + TitleItems.Length) % TitleItems.Length; Beep(500, 0.03f); }
        bool mAct = false;
        if (!PadOn)   // マウス: ボタンの上に乗せると選択、左クリックで決定
            for (int i = 0; i < TitleItems.Length; i++)
            {
                float cx = W / 2 + (i - 0.5f) * 230;
                if (!MouseOverRect(cx - 100, 383, cx + 100, 433)) continue;
                if ((mPos - mPosPrev).sqrMagnitude > 0.01f || mClick) titleSel = i;
                if (mClick) mAct = true;
            }
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) ToggleCommentary();
        if (rP) { OpenSettings(); return; }                              // 従来の近道 (R ボタン / D キー)
        if (!okP && !mAct) return;     // A ボタンだけで決定 (B ボタンでは始まらない)
        if (titleSel == 0) { idx = 0; total = 0; cont = 0; EnterIntro(); Beep(660, 0.1f); }
        else OpenSettings();
    }
    void MenuButton(string label, float cx, float cy, float w, float h, bool sel)
    {
        float bob = sel ? Mathf.Sin(clock * 6f) * 1.5f : 0f;
        D.FillRect(cx - w / 2 - 3, cy - h / 2 - 3 + bob, w + 6, h + 6, sel ? Hx("#ff8a1f") : Hx("#445066"));
        D.FillRect(cx - w / 2, cy - h / 2 + bob, w, h, sel ? Hx("#ffd24a") : Hx("#10192e"));
        D.Txt(label, cx, cy + 10 + bob, 28, sel ? Hx("#2a1500") : Color.white);
    }
    void RenderTitleMenu()
    {
        for (int i = 0; i < TitleItems.Length; i++) MenuButton(TitleItems[i], W / 2 + (i - 0.5f) * 230, 408, 200, 50, i == titleSel);
        D.Txt(PadOn ? "←→: えらぶ　　Aボタン: 決定" : "←→ / マウス: えらぶ　　Space / 左クリック: 決定", W / 2, 452, 14, Hx("#9fd0ff"));
    }

    // ---- 操作の呼び方: コントローラー接続時はボタン名、非接続時はキー・マウスの名前で表示する ----
    static readonly string[,] KeyWords = {
        { "スティック: カメラの角度  L: スロー  R: 一時停止  A: もどる", "←↑↓→: カメラの角度  A: スロー  D: 一時停止  Space: もどる" },
        { "Aボタン / Space", "Space" }, { "Aボタン", "Space" }, { "下ボタン(B)", "Space" }, { "下ボタン(A)", "Space" }, { "下ボタン", "Space" }, { "+ボタン", "Esc" }, { "Bボタン", "X" },
        { "Rボタン(D)", "D" }, { "Rボタン", "D" }, { "L と R(または ZL / ZR)", "A と D" }, { "L と R", "A と D" }, { "L / R", "A / D" },
        { "左スティック", "矢印キー" }, { "スティック", "矢印キー" },
    };
    static readonly string[,] PadWords = { { "Aボタン / Space", "Aボタン" }, { "Rボタン(D)", "Rボタン" } };
    readonly Dictionary<string, string> opsCache = new Dictionary<string, string>();
    public string Ops(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        string key = (PadOn ? "P" : "K") + s, r;
        if (opsCache.TryGetValue(key, out r)) return r;
        r = s; var t = PadOn ? PadWords : KeyWords;
        for (int i = 0; i < t.GetLength(0); i++) r = r.Replace(t[i, 0], t[i, 1]);
        if (opsCache.Count > 800) opsCache.Clear();
        opsCache[key] = r; return r;
    }

    void SettingsStep()
    {
        int items = 3;
        int v = sy < -0.5f ? -1 : sy > 0.5f ? 1 : 0, h = sx < -0.5f ? -1 : sx > 0.5f ? 1 : 0;
        if (v != 0 && v != setPrevV) { setSel = (setSel + v + items) % items; Beep(500, 0.03f); }
        int hd = (h != 0 && h != setPrevH) ? h : 0;
        setPrevV = v; setPrevH = h;
        bool ok = okP, mOk = false;
        if (!PadOn)   // マウス: 行の上に乗せると選択、左クリックで決定 / 右クリック・ホイールで値を変更
        {
            for (int i = 0; i < items; i++)
                if (MouseOverRect(W / 2 - 300, 220 + i * 70 - 40, W / 2 + 300, 220 + i * 70 + 16))
                {
                    if ((mPos - mPosPrev).sqrMagnitude > 0.01f || mClick || mRight) setSel = i;
                    if (setSel == i) { if (mClick) { ok = true; mOk = true; } if (mRight) hd = -1; else if (mWheel > 0.1f) hd = -1; else if (mWheel < -0.1f) hd = 1; }
                }
        }
        // スティック・十字キー: 項目の移動 / 横: 値の切り替え / A: 項目の選択 / B: 1画面もどる
        if (setPage == 0)
        {
            if (backP) { state = St.Title; Beep(500, 0.04f); return; }
            if (setSel == 0 && ok) { setPage = 1; setSel = 0; Beep(700, 0.05f); }
            else if (setSel == 1 && (hd != 0 || mOk)) ToggleCommentary();
            else if (setSel == 2 && ok) { state = St.Title; Beep(500, 0.04f); }
        }
        else
        {
            if (backP) { setPage = 0; setSel = 0; Beep(500, 0.04f); return; }
            if (setSel == 0 && (hd != 0 || mOk)) { realQ = !realQ; Beep(realQ ? 800 : 600, 0.05f); SaveSettings(); }
            else if (setSel == 1 && (hd != 0 || mOk))
            {
                int d = hd != 0 ? hd : 1;
                fpsIdx = (fpsIdx + d + FpsList.Length) % FpsList.Length; ApplyFps(); SaveSettings(); Beep(600, 0.04f);
            }
            else if (setSel == 2 && ok) { setPage = 0; setSel = 0; Beep(500, 0.04f); }
        }
    }

    void RenderSettingsMenu()
    {
        D.Bg(); D.Water(); D.UiFit();
        D.FillRect(0, 0, W, W, new Color(0, 0, 0, 0.45f));
        D.Txt(setPage == 0 ? "設定" : "設定 > ビデオ", W / 2, 120, 44, Hx("#ffd24a"));
        string[] names, vals;
        if (setPage == 0) { names = new[] { "ビデオ", "実況", "もどる" }; vals = new[] { "", cmtOn ? "ON" : "OFF", "" }; }
        else { names = new[] { "品質", "フレームレート", "もどる" }; vals = new[] { realQ ? "リアル" : "シンプル", FpsText(), "" }; }
        for (int i = 0; i < names.Length; i++)
        {
            float y = 220 + i * 70; bool sel = i == setSel;
            if (sel) D.FillRect(W / 2 - 300, y - 40, 600, 56, new Color(1f, 0.82f, 0.29f, 0.22f));
            D.Txt(names[i], W / 2 - 240, y, 32, sel ? Hx("#ffd24a") : Color.white, 0);
            bool arrows = sel && (setPage == 1 ? i < 2 : i == 1);
            if (vals[i].Length > 0) D.Txt((arrows ? "◀  " : "") + vals[i] + (arrows ? "  ▶" : ""), W / 2 + 270, y, 32, sel ? Hx("#4ade80") : Hx("#9fd0ff"), 2);
        }
        string help = setPage == 1 && setSel == 0 ? "シンプル: 軽い 3D リプレイ　リアル: 細かい 3D モデルと影" : setPage == 1 && setSel == 1 ? "10 〜 120 fps、または無制限 (高いほどなめらか)" : "";
        D.Txt(help, W / 2, 440, 18, Hx("#9fd0ff"));
        if (setShot)   // テスト専用: 長い文字が折り返されて画面に収まるかの確認
        {
            D.Txt("これはとても長い文字列で、画面の幅をこえてしまうので、折り返して表示されなければなりません。折り返されないと端で見切れます。", W / 2, 360, 26, Color.white);
            D.Txt("右寄せの長い文字列も、画面の外に出ないで、ちゃんと折り返されるはずです。右寄せの長い文字列も確認します。", W - 14, 28, 18, Hx("#ffd24a"), 2);
            D.Txt("左寄せの長い文字列も、画面の右端から出ないで、ちゃんと折り返されるはずです。左寄せの長い文字列も確認します。", 14, 80, 18, Hx("#4ade80"), 0);
        }
        D.Txt(PadOn ? "↑↓: 移動　←→: 切り替え　Aボタン: 選択　Bボタン: もどる　+ボタン: タイトルへ" : "↑↓: 移動　←→: 切り替え　Space: 選択　X: もどる　Esc: タイトルへ　　マウス: クリック=選択 / 右クリック・ホイール=切り替え", W / 2, 505, 16, Hx("#778899"));
    }
}
