// 設定画面 (タイトルで Rボタン / D キー): 設定 > ビデオ > 品質 (シンプル / リアル)・フレームレート (10〜120fps / 無制限)
using System.Collections.Generic;
using UnityEngine;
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

    void SettingsStep()
    {
        int items = 3;
        int v = sy < -0.5f ? -1 : sy > 0.5f ? 1 : 0, h = sx < -0.5f ? -1 : sx > 0.5f ? 1 : 0;
        if (v != 0 && v != setPrevV) { setSel = (setSel + v + items) % items; Beep(500, 0.03f); }
        int hd = (h != 0 && h != setPrevH) ? h : 0;
        setPrevV = v; setPrevH = h;
        if (setPage == 0)
        {
            if (actP || hd != 0)
            {
                if (setSel == 0 && actP) { setPage = 1; setSel = 0; Beep(700, 0.05f); }
                else if (setSel == 1) { ToggleCommentary(); }
                else if (setSel == 2 && actP) state = St.Title;
            }
        }
        else
        {
            if (setSel == 0 && (actP || hd != 0)) { realQ = !realQ; Beep(realQ ? 800 : 600, 0.05f); SaveSettings(); }
            else if (setSel == 1 && (actP || hd != 0))
            {
                int d = hd != 0 ? hd : 1;
                fpsIdx = (fpsIdx + d + FpsList.Length) % FpsList.Length; ApplyFps(); SaveSettings(); Beep(600, 0.04f);
            }
            else if (setSel == 2 && actP) { setPage = 0; setSel = 0; }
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
            if (vals[i].Length > 0) D.Txt((sel && setPage == 1 ? "◀  " : "") + vals[i] + (sel && setPage == 1 ? "  ▶" : ""), W / 2 + 270, y, 32, sel ? Hx("#4ade80") : Hx("#9fd0ff"), 2);
        }
        string help = setPage == 1 && setSel == 0 ? "シンプル: 軽い 3D リプレイ　リアル: 細かい 3D モデルと影" : setPage == 1 && setSel == 1 ? "10 〜 120 fps、または無制限 (高いほどなめらか)" : "";
        D.Txt(help, W / 2, 440, 18, Hx("#9fd0ff"));
        if (setShot)   // テスト専用: 長い文字が折り返されて画面に収まるかの確認
        {
            D.Txt("これはとても長い文字列で、画面の幅をこえてしまうので、折り返して表示されなければなりません。折り返されないと端で見切れます。", W / 2, 360, 26, Color.white);
            D.Txt("右寄せの長い文字列も、画面の外に出ないで、ちゃんと折り返されるはずです。右寄せの長い文字列も確認します。", W - 14, 28, 18, Hx("#ffd24a"), 2);
            D.Txt("左寄せの長い文字列も、画面の右端から出ないで、ちゃんと折り返されるはずです。左寄せの長い文字列も確認します。", 14, 80, 18, Hx("#4ade80"), 0);
        }
        D.Txt("↑↓: えらぶ　←→: 変更　Aボタン: 決定　+ボタン: タイトルへ", W / 2, 505, 16, Hx("#778899"));
    }
}
