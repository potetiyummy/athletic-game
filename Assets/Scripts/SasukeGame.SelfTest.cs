// 開発用: 起動引数 -selftest <出力フォルダ> を付けると、ステージ2を自動で開始 → 失敗 → 3Dリプレイを再生し、
// ゲーム自身の画面を PNG に保存して終了します (自分のウィンドウだけを撮影)。通常のプレイには影響しません。
using System.IO;
using UnityEngine;

public partial class SasukeGame
{
    string stDir; float stT; int stStep, stIdx = 1;

    void InitSelfTest()
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-selftest") { stDir = a[i + 1]; Directory.CreateDirectory(stDir); if (i + 2 < a.Length) int.TryParse(a[i + 2], out stIdx); }
    }

    void SelfTestStep(float dt)
    {
        if (stDir == null) return;
        stT += dt;
        if (stStep == 0 && stT > 1f) { stStep = 1; state = St.Title; idx = stIdx; total = 0; cont = 0; EnterIntro(); }
        else if (stStep == 1 && stT > 2f) { stStep = 2; StartStage(); }
        else if (stStep == 2 && stT > 5f) { stStep = 3; ScreenCapture.CaptureScreenshot(Path.Combine(stDir, "play.png")); }
        else if (stStep == 3 && stT > 5.5f) { stStep = 4; Fail("selftest"); }
        else if (stStep == 4 && stT > 8f) { stStep = 5; ScreenCapture.CaptureScreenshot(Path.Combine(stDir, "over.png")); }
        else if (stStep == 5 && stT > 8.5f) { stStep = 6; StartReplay(); ryaw = 0.75f; rpitch = 0.35f; }
        else if (stStep == 6 && stT > 11f) { stStep = 7; ScreenCapture.CaptureScreenshot(Path.Combine(stDir, "replay.png")); }
        else if (stStep == 7 && stT > 12f) { File.WriteAllText(Path.Combine(stDir, "done.txt"), "frames=" + D.Frames.Count + " voiceLines=" + vlines.Count + " failClip=" + (Resources.Load<AudioClip>("Voice/fail") != null ? Resources.Load<AudioClip>("Voice/fail").length.ToString("0.00") : "none")); Application.Quit(); }
    }
}
