// ATHLETIC GAME for Unity (Input System package required)
// シーン設定不要: このスクリプトがあるだけで再生時に自動起動します。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Gfx;

public enum St { Title, Intro, Play, FailAnim, Over, ClearAnim, Win, Checking, UpdatePrompt, Downloading, UpdateError, Replay, Settings }

public partial class SasukeGame : MonoBehaviour
{
    public static SasukeGame I;
    Gfx D;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (I != null) return;
        new GameObject("SasukeGame").AddComponent<SasukeGame>();
    }

    // ---------------- Input ----------------
    public float sx, sy; public bool act, actP, actR, lP, rP, startP, lH, rH;
    bool pvAct, pvL, pvR, pvSt;
    Gamepad pad;
    bool forceKb;   // テスト用: -keyboard でコントローラーを無視する
    public bool okP, backP; bool pvOkB, pvBackB;   // A ボタン(決定) / B ボタン(もどる) だけの押した瞬間 (メニュー用)
    public bool PadOn { get { return pad != null; } }
    // マウス: 位置は UI の論理座標。クリックは押した瞬間だけ true (Step の最初の1回だけ有効)
    Vector2 mPos, mPosPrev; bool mClick, mRight, mBlock; float mWheel;
    bool MouseOverRect(float x0, float y0, float x1, float y1) { return mPos.x >= x0 && mPos.x <= x1 && mPos.y >= y0 && mPos.y <= y1; }
    static float Dz(float v) { return Mathf.Abs(v) < 0.25f ? 0f : v; }

    void Poll()
    {
        pad = forceKb ? null : Gamepad.current; var kb = Keyboard.current;
        float x = 0, y = 0; bool a = false, l = false, r = false, st = false, okNow = false, backNow = false;
        if (pad != null)
        {
            Vector2 s = pad.leftStick.ReadValue(); x = Dz(s.x); y = Dz(-s.y); // y: 下が正
            a = pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed;
            l = pad.leftShoulder.isPressed || pad.leftTrigger.isPressed;
            r = pad.rightShoulder.isPressed || pad.rightTrigger.isPressed;
            st = pad.startButton.isPressed;
            bool nin = pad.layout.IndexOf("Switch", System.StringComparison.OrdinalIgnoreCase) >= 0;   // 任天堂配列は A=右 / B=下、それ以外は A=下 / B=右
            okNow = nin ? pad.buttonEast.isPressed : pad.buttonSouth.isPressed; backNow = nin ? pad.buttonSouth.isPressed : pad.buttonEast.isPressed;
            if (pad.dpad.left.isPressed) x = -1;
            if (pad.dpad.right.isPressed) x = 1;
            if (pad.dpad.up.isPressed) y = -1;
            if (pad.dpad.down.isPressed) y = 1;
        }
        if (kb != null)
        {
            if (kb.leftArrowKey.isPressed) x = -1;
            if (kb.rightArrowKey.isPressed) x = 1;
            if (kb.upArrowKey.isPressed) y = -1;
            if (kb.downArrowKey.isPressed) y = 1;
            a |= kb.spaceKey.isPressed || kb.enterKey.isPressed || kb.zKey.isPressed;
            okNow |= kb.spaceKey.isPressed || kb.enterKey.isPressed || kb.zKey.isPressed; backNow |= kb.xKey.isPressed || kb.backspaceKey.isPressed;
            l |= kb.aKey.isPressed; r |= kb.dKey.isPressed; st |= kb.escapeKey.isPressed;
        }
        var ms = Mouse.current; mClick = mRight = false; mWheel = 0f;
        if (ms != null)
        {
            mPosPrev = mPos; mPos = D.ToUi(ms.position.ReadValue());
            mClick = ms.leftButton.wasPressedThisFrame; mRight = ms.rightButton.wasPressedThisFrame; mWheel = ms.scroll.ReadValue().y;
            bool menuSt = state == St.Title || state == St.Settings;
            if (!ms.leftButton.isPressed) mBlock = false; else if (menuSt) mBlock = true;   // メニューで押したクリックを、次の画面の決定に持ち越さない
            if (!menuSt && !mBlock) a |= ms.leftButton.isPressed;    // 左クリック = 決定 / ジャンプ(下ボタン)
        }
        sx = x; sy = y;
        okP = okNow && !pvOkB; backP = backNow && !pvBackB; pvOkB = okNow; pvBackB = backNow;
        actP = a && !pvAct; actR = !a && pvAct; lP = l && !pvL; rP = r && !pvR; startP = st && !pvSt;
        act = a; pvAct = a; pvL = l; pvR = r; pvSt = st; lH = l; rH = r;
    }

    float rumbleEnd;
    public void Rumble(float amt, float ms)
    {
        if (pad == null) return;
        try { pad.SetMotorSpeeds(amt, amt); rumbleEnd = Time.time + ms / 1000f; } catch { }
    }

    // ---------------- Sound ----------------
    AudioSource src;
    public void Beep(float f, float d = 0.1f, int type = 0, float v = 0.07f)
    {
        int sr = 44100, n = (int)(sr * d); var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr, ph = (t * f) % 1f, s;
            s = type == 0 ? (ph < 0.5f ? 1f : -1f) : type == 1 ? (Mathf.Abs(ph * 4f - 2f) - 1f) : (ph * 2f - 1f);
            data[i] = s * v * 2f * Mathf.Pow(0.001f, t / d);
        }
        var clip = AudioClip.Create("b", n, 1, sr, false); clip.SetData(data, 0);
        src.PlayOneShot(clip); Destroy(clip, d + 1f);
    }
    void Fanfare() { float[] fs = { 523, 659, 784, 1047 }; for (int i = 0; i < 4; i++) { float f = fs[i]; StartCoroutine(Delay(i * 0.12f, () => Beep(f, 0.25f, 1, 0.09f))); } }
    System.Collections.IEnumerator Delay(float d, System.Action a) { yield return new WaitForSeconds(d); a(); }

    // ---------------- Game state ----------------
    public St state = St.Checking;
    int idx, cont; float total, stTime, failT, lastT, best; public float clock; bool newBest; string msg = "";
    Stage[] stages;

    public float Fo() { return state == St.FailAnim ? failT * failT * 350f : 0f; }

    public void Fail(string r)
    {
        if (state != St.Play) return;
        D.MarkEvent(2); state = St.FailAnim; failT = 0; msg = r; Beep(180, 0.5f, 2, 0.1f); Rumble(1f, 500);
        if (r.Contains("タイムアップ")) Say("fail_time");
        else if (r.Contains("デッドゾーン") || r.Contains("クールダウン")) Say("fail_dz");
        else SayOne("fail", "fail2");
    }
    public void Clear()
    {
        if (state != St.Play) return;
        D.MarkEvent(1); total += stTime; lastT = stTime; stTime = 0; state = St.ClearAnim; failT = 0; Fanfare(); Rumble(0.7f, 300);
        if (idx < stages.Length - 1) SayOne("clear", "clear2");
    }
    void EnterIntro() { state = St.Intro; stTime = 0; stages[idx].Init(); Say("intro" + (idx + 1)); }
    void StartStage() { state = St.Play; stTime = 0; stages[idx].Init(); saidHalf = saidHurry = false; D.ClearFrames(); SayOne("start", "start2"); }
    void Finish()
    {
        state = St.Win; newBest = false; Say("win");
        if (cont == 0 && (best <= 0 || total < best)) { best = total; newBest = true; PlayerPrefs.SetFloat("sasukeBest", best); }
    }

    void Awake()
    {
        I = this; DontDestroyOnLoad(gameObject);
        src = gameObject.AddComponent<AudioSource>();
        D = new Gfx(gameObject);
        InitVoice(); InitSettings(); InitSelfTest();
        best = PlayerPrefs.GetFloat("sasukeBest", 0f);
        stages = new Stage[] { new S1(), new S2(), new S3(), new S4(), new S5(), new S6(), new S7(), new S8(), new S9(), new S10() };
        StartCoroutine(CheckUpdate());   // 起動時の更新確認
    }

    void Update()
    {
        float dt = Mathf.Min(0.25f, Time.deltaTime); clock += dt;
        Poll(); BotInput();
        if (rumbleEnd > 0 && Time.time > rumbleEnd) { rumbleEnd = 0; try { if (pad != null) pad.SetMotorSpeeds(0, 0); } catch { } }
        D.Recording = state == St.Play || state == St.FailAnim || state == St.ClearAnim;
        CommentaryStep(dt);
        int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.034f)); float sub = dt / n;   // 低fpsでも速さが変わらないよう、細かく刻んで進める
        for (int k = 0; k < n; k++)
        {
            Step(sub); SelfTestStep(sub);
            actP = false; actR = false; lP = false; rP = false; startP = false; mClick = false; mRight = false; mWheel = 0f; okP = false; backP = false;   // 押した瞬間の判定は最初の1回だけ
        }
        D.Begin(); Render(); D.End();
    }

    void Step(float dt)
    {
        if (UpdateStep()) return;
        if (startP && state != St.Title) { if (state == St.Replay) ExitReplay(); state = St.Title; return; }
        switch (state)
        {
            case St.Title:
                TitleStep(); break;
            case St.Intro: if (actP) { StartStage(); Beep(880, 0.15f); } break;
            case St.Play:
                stTime += dt; stages[idx].Update(dt);
                if (state == St.Play && stTime >= stages[idx].limit) Fail("タイムアップ！");
                break;
            case St.FailAnim: failT += dt; if (failT > 1.4f) state = St.Over; break;
            case St.Over:
                if (rP) StartReplay();
                else if (actP) { cont++; EnterIntro(); }
                break;
            case St.Replay: ReplayStep(dt); break;
            case St.Settings: SettingsStep(); break;
            case St.ClearAnim:
                failT += dt;
                if (rP) { StartReplay(); break; }
                if (failT > 3f) { if (idx >= stages.Length - 1) Finish(); else { idx++; EnterIntro(); } }
                break;
            case St.Win: if (actP) state = St.Title; break;
        }
    }

    // ---------------- Rendering ----------------
    static string Fmt(float t) { return t.ToString("0.00") + "s"; }

    void Hud()
    {
        var s = stages[idx];
        D.FillRect(0, 0, W, 46, new Color(0, 0, 0, 0.5f));
        D.Txt("STAGE " + (idx + 1) + "/" + stages.Length + "  " + s.name, 14, 30, 20, Hx("#ffd24a"), 0);
        bool showSt = state == St.Play || state == St.FailAnim || state == St.Over;
        D.Txt("TOTAL " + Fmt(total + (showSt ? stTime : 0)), W / 2 + 40, 30, 18, Hx("#9fd0ff"));
        float t = Mathf.Max(0, s.limit - stTime);
        D.Txt(t.ToString("0.0"), W - 14, 34, 30, (t < 5 && state == St.Play) ? Hx("#ff5a5a") : Color.white, 2);
    }
    struct Ln { public string s; public float size, step; public Color c; }
    static Ln L(string s, float size, float step, Color? c = null) { return new Ln { s = s, size = size, step = step, c = c ?? Color.white }; }
    void Panel(List<Ln> lines, string sub)
    {
        D.FillRect(0, 0, W, H, new Color(0, 0, 0, 0.65f));
        float y = 190;
        foreach (var l in lines) { D.Txt(l.s, W / 2, y, l.size, l.c); y += l.step; }
        if (sub != null) D.Txt(sub, W / 2, 470 + Mathf.Sin(clock * 5) * 3, 22, Hx("#ffd24a"));
    }

    void Render()
    {
        if (RenderUpdate()) return;
        if (state == St.Title)
        {
            D.Bg(); D.Water(); D.UiFit();
            D.Txt("ATHLETIC GAME", W / 2, 190, 76, Hx("#ff8a1f"));
            D.Txt("～ 完全制覇への" + stages.Length + "ステージ ～", W / 2, 235, 24, Hx("#ffd24a"));
            D.Txt(pad != null ? "接続中: " + pad.displayName : "キーボード・マウスで操作中 (コントローラーのボタンを押すと切り替わります)", W / 2, 300, 18, pad != null ? Hx("#4ade80") : Hx("#9fd0ff"));
            RenderTitleMenu();
            if (best > 0) D.Txt("BEST  " + Fmt(best), W / 2, 476, 20, Hx("#ffd24a"));
            if (!PadOn) D.Txt("キーボード: ←↑↓→=移動 / Space=決定・ジャンプ / A,D=L,R / Esc=タイトル　マウス: 左クリック=決定・ジャンプ", W / 2, 515, 14, Hx("#778899"));
            D.Ninja(W / 2, 372, 0, 0, 2);
            D.Txt("実況 " + (cmtOn ? "ON" : "OFF") + (PadOn ? " (設定で切替)" : " (Cキーで切替)") + "　VOICEVOX:ずんだもん", W / 2, 490, 14, Hx("#778899"));
            return;
        }
        if (state == St.Settings) { RenderSettingsMenu(); return; }
        if (state == St.Replay) { RenderReplay(); return; }
        var s = stages[idx];
        s.Draw(); D.Ui = true; Hud();
        if (state == St.Intro)
        {
            Panel(new List<Ln> {
                L("STAGE " + (idx + 1), 24, 40, Hx("#ffd24a")), L(s.name, 46, 70), L(s.hint[0], 22, 40), L(s.hint[1], 18, 36, Hx("#ccccdd")), L("制限時間 " + s.limit + "秒", 18, 40, Hx("#9fd0ff")) },
                "Aボタンでスタート");
        }
        else if (state == St.FailAnim || state == St.Over)
        {
            D.FillRect(0, 0, W, H, new Color(0.63f, 0, 0, state == St.Over ? 0.55f : Mathf.Min(0.4f, failT)));
            D.Txt(msg, W / 2, 280, 44, Color.white);
            if (state == St.Over)
            {
                D.Txt("FAILED", W / 2, 200, 70, Hx("#ff5a5a"));
                D.Txt("Aボタン: やり直し　　Rボタン(D): 3Dリプレイ　　+ボタン: タイトルへ", W / 2, 400 + Mathf.Sin(clock * 5) * 3, 22, Hx("#ffd24a"));
            }
        }
        else if (state == St.ClearAnim)
        {
            D.Txt("CLEAR!", W / 2, 250, 90, Hx("#ffd24a")); D.Txt("STAGE TIME  " + Fmt(lastT), W / 2, 310, 28, Color.white);
            if (idx < stages.Length - 1) D.Txt("Rボタン(D): 3Dリプレイ", W / 2, 370, 22, Hx("#9fd0ff"));
        }
        else if (state == St.Win)
        {
            string rec = newBest ? "NEW RECORD! (ノーコンティニュー)" : (best > 0 ? "BEST " + Fmt(best) + (cont > 0 ? "  ※記録はノーコンティニューのみ" : "") : "");
            Panel(new List<Ln> { L("完全制覇！", 80, 80, Hx("#ffd24a")), L("TOTAL  " + Fmt(total), 36, 60), L("コンティニュー " + cont + "回", 22, 44, Hx("#9fd0ff")), L(rec, 22, 40, Hx("#ffd24a")) },
                "Aボタンでタイトルへ");
        }
        Subtitle();
    }
}
