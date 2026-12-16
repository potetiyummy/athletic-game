// 開発用: 起動引数 -selftest <出力フォルダ> を付けると、ステージ2を自動で開始 → 失敗 → 3Dリプレイを再生し、
// ゲーム自身の画面を PNG に保存して終了します (自分のウィンドウだけを撮影)。通常のプレイには影響しません。
using System.IO;
using UnityEngine;

public partial class SasukeGame
{
    string stDir; float stT; int stStep, stIdx = 1; bool botOn, setShot, titleShot; float rpOff = -99f; float botAcc; public bool botFlip;   // -rpoff N: 最初の見せ場の N 秒後からリプレイを始める

    // 自動操縦用: period 秒ごとに true を返し、botFlip を反転
    public bool botTick(float period) { botAcc += Time.deltaTime; if (botAcc < period) return false; botAcc -= period; botFlip = !botFlip; return true; }
    void BotInput() { if (botOn && state == St.Play) stages[idx].Bot(); NavTest(); }

    // -navtest <dir>: 設定画面の操作 (移動 / A で選択 / 横で切り替え / B でもどる) を入力注入で確かめる
    bool navTest; float navT; int navI; string navLog = "";
    void NavTest()
    {
        if (!navTest) return;
        navT += Time.deltaTime; if (navT < 0.4f) return; navT = 0f;
        // 動作ごとに 1 回の入力を注入し、その後の状態を記録する
        string[] act = { "title:right", "title:A", "set:A", "page:down", "page:left", "page:left", "page:up", "page:left", "page:B", "set:B" };
        if (navI > 0) navLog += act[navI - 1] + " -> " + state + "/p" + setPage + "/sel" + setSel + "/q" + (realQ ? "real" : "simple") + "/fps" + FpsList[fpsIdx] + "/cmt" + (cmtOn ? 1 : 0) + "\n";
        if (navI >= act.Length) { File.WriteAllText(Path.Combine(stDir, "nav.txt"), navLog); Application.Quit(); navTest = false; return; }
        if (navI == 0) { state = St.Title; titleSel = 0; }
        switch (act[navI])
        {
            case "title:right": sx = 1; break;
            case "title:A": okP = true; break;
            case "set:down": sy = 1; break;
            case "set:A": okP = true; break;
            case "page:down": sy = 1; break;
            case "page:up": sy = -1; break;
            case "page:left": sx = -1; break;
            case "page:B": backP = true; break;
            case "set:B": backP = true; break;
        }
        navI++;
    }

    void InitSelfTest()
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-bot") botOn = true;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] == "-simple") realQ = false;                       // 画質「シンプル」で試す (保存しない)
            if (a[i] == "-settingsshot") setShot = true;
            if (a[i] == "-titleshot") titleShot = true;
            if (a[i] == "-keyboard") forceKb = true;
            if (a[i] == "-navtest") navTest = true;
            float ro; if (a[i] == "-rpoff" && i + 1 < a.Length && float.TryParse(a[i + 1], out ro)) rpOff = ro;
            int f; if (a[i] == "-fps" && i + 1 < a.Length && int.TryParse(a[i + 1], out f)) { for (int k = 0; k < FpsList.Length; k++) if (FpsList[k] == f) fpsIdx = k; ApplyFps(); }
        }
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-selftest") { stDir = a[i + 1]; Directory.CreateDirectory(stDir); if (i + 2 < a.Length) int.TryParse(a[i + 2], out stIdx); }
    }

    void SelfTestStep(float dt)
    {
        if (stDir == null) return;
        stT += dt;
        if (botOn) { BotStep(); return; }
        if (navTest) return;
        if (titleShot)
        {
            if (stStep == 0 && stT > 1.5f) { stStep = 1; state = St.Title; titleSel = 1; }
            else if (stStep == 1 && stT > 2.5f) { stStep = 2; ScreenCapture.CaptureScreenshot(Path.Combine(stDir, "title.png")); }
            else if (stStep == 2 && stT > 3.5f) { Application.Quit(); }
            return;
        }
        if (setShot)
        {
            if (stStep == 0 && stT > 1f) { stStep = 1; OpenSettings(); setPage = 1; setSel = 1; fpsIdx = 12; ApplyFps(); }
            else if (stStep == 1 && stT > 2f) { stStep = 2; ScreenCapture.CaptureScreenshot(Path.Combine(stDir, "settings.png")); }
            else if (stStep == 2 && stT > 3f) { Application.Quit(); }
            return;
        }
        if (stStep == 0 && stT > 1f) { stStep = 1; state = St.Title; idx = stIdx; total = 0; cont = 0; EnterIntro(); }
        else if (stStep == 1 && stT > 2f) { stStep = 2; StartStage(); }
        else if (stStep == 2 && stT > 5f) { stStep = 3; ScreenCapture.CaptureScreenshot(Path.Combine(stDir, "play.png")); }
        else if (stStep == 3 && stT > 5.5f) { stStep = 4; Fail("selftest"); }
        else if (stStep == 4 && stT > 8f) { stStep = 5; ScreenCapture.CaptureScreenshot(Path.Combine(stDir, "over.png")); }
        else if (stStep == 5 && stT > 8.5f) { stStep = 6; StartReplay(); ryaw = 0.75f; rpitch = 0.35f; if (rpOff > -90f && rEvs.Count > 0) rp = Mathf.Max(0f, rEvs[0].t + rpOff); }
        else if (stStep == 6 && stT > 11f) { stStep = 7; ScreenCapture.CaptureScreenshot(Path.Combine(stDir, "replay.png")); }
        else if (stStep == 7 && stT > 12f) { File.WriteAllText(Path.Combine(stDir, "done.txt"), "frames=" + D.Frames.Count + " voiceLines=" + vlines.Count + " failClip=" + (Resources.Load<AudioClip>("Voice/fail") != null ? Resources.Load<AudioClip>("Voice/fail").length.ToString("0.00") : "none")); Application.Quit(); }
    }

    // -bot: ステージごとの自動操縦でクリアできるか確認する (結果と画面を保存)
    float botStart; int botShot;
    void BotStep()
    {
        if (stStep == 0 && stT > 1f) { stStep = 1; state = St.Title; idx = stIdx; total = 0; cont = 0; EnterIntro(); }
        else if (stStep == 1 && stT > 1.5f) { stStep = 2; StartStage(); botStart = stT; }
        else if (stStep == 2)
        {
            float t = stT - botStart;
            if (botShot == 0 && t > 3f) { botShot = 1; ScreenCapture.CaptureScreenshot(Path.Combine(stDir, "play.png")); }
            if (state != St.Play) { stStep = 3; botStart = stT; File.WriteAllText(Path.Combine(stDir, "result.txt"), "state=" + state + " time=" + t.ToString("0.0") + " msg=" + msg); ScreenCapture.CaptureScreenshot(Path.Combine(stDir, "end.png")); }
        }
        else if (stStep == 3 && stT > botStart + 0.5f) { stStep = 4; StartReplay(); ryaw = 0.75f; rpitch = 0.35f; if (rpOff > -90f && rEvs.Count > 0) rp = Mathf.Max(0f, rEvs[0].t + rpOff); botStart = stT; }
        else if (stStep == 4 && stT > botStart + 1.5f) { stStep = 5; ScreenCapture.CaptureScreenshot(Path.Combine(stDir, "replay.png")); botStart = stT; }
        else if (stStep == 5 && stT > botStart + 0.7f) { File.WriteAllText(Path.Combine(stDir, "done.txt"), "frames=" + D.Frames.Count); Application.Quit(); }
    }
}
