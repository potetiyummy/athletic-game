using System.Collections.Generic;
using UnityEngine;
using static Gfx;

public abstract class Stage
{
    public string name; public float limit; public string[] hint;
    protected SasukeGame G { get { return SasukeGame.I; } }
    protected Gfx D { get { return Gfx.I; } }
    public abstract void Init();
    public abstract void Update(float dt);
    public abstract void Draw();
    public virtual void Bot() { }   // 自動テスト用の操作 (通常のプレイでは呼ばれない)
}

// 1. クインタプルステップ : 長押しでパワーを溜めてジャンプ
public class S1 : Stage
{
    class Plat { public float x, w, lim, st = -1; public bool start, goal; }
    List<Plat> plats; int i; float px, ch, cdir; int mode; /*0 stand 1 jump 2 splash*/ float jt, jx0, jx1; bool armed;
    public S1() { name = "クインタプルステップ"; limit = 30; hint = new[] { "下ボタン(B)を長押しでパワーを溜めて、離すとジャンプ！", "沈み始める足場の上に長居は禁物。ゴールまで跳び渡れ" }; }
    Plat P(float x, float w, float lim, bool start = false, bool goal = false) { return new Plat { x = x, w = w, lim = lim, start = start, goal = goal }; }
    public override void Init()
    {
        plats = new List<Plat> { P(90, 110, 0, true), P(270, 84, 2.2f), P(450, 84, 2.0f), P(590, 76, 1.8f), P(770, 80, 1.7f), P(930, 170, 0, false, true) };
        i = 0; px = 90; mode = 0; ch = 0; cdir = 1; armed = false;
    }
    float Off(Plat p) { return p.st < 0 ? 0 : Mathf.Min(130f, p.st * (45f / p.lim)); }
    public override void Update(float dt)
    {
        foreach (var p in plats) if (p.st >= 0) p.st += dt;
        if (!G.act && !G.actR) armed = true;   // スタートのボタンを「離した」フレームは受け付けない (ジャンプしてしまうため)
        if (mode == 0)
        {
            var cur = plats[i];
            if (cur.st >= 0 && cur.st > cur.lim) { G.Fail("足場が沈んだ！"); return; }
            if (G.act && armed)
            {
                ch += cdir * dt / 0.9f;
                if (ch >= 1) { ch = 1; cdir = -1; }
                if (ch <= 0) { ch = 0; cdir = 1; }
            }
            if (G.actR && armed) { jx0 = px; jx1 = px + 40 + ch * 260; jt = 0; mode = 1; ch = 0; cdir = 1; G.Beep(500, 0.1f); }
        }
        else if (mode == 1)
        {
            jt += dt / 0.55f; px = jx0 + (jx1 - jx0) * Mathf.Min(1, jt);
            if (jt >= 1)
            {
                int hit = -1;
                for (int k = 0; k < plats.Count; k++) { var p = plats[k]; if (Mathf.Abs(jx1 - p.x) < p.w / 2 && !(p.st >= 0 && p.st > p.lim)) hit = k; }
                if (hit < 0) { mode = 2; G.Fail("着水！"); return; }
                i = hit; mode = 0; var q = plats[hit];
                if (!q.start && !q.goal && q.st < 0) q.st = 0;
                G.Beep(300, 0.06f); G.Rumble(0.3f, 80);
                if (q.goal) G.Clear();
            }
        }
    }
    public override void Draw()
    {
        D.Bg(); D.Water();
        float cam = Mathf.Max(0, px - 300);
        D.Push(-cam, 0);
        foreach (var p in plats)
        {
            float o = Off(p), r = p.st >= 0 ? Mathf.Min(1, p.st / p.lim) : 0;
            if (!D.ImgRect(p.goal ? "platform_goal" : "platform", p.x - p.w / 2, 400 + o, p.w, 18, Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f), r)))
            {
                D.FillRect(p.x - p.w / 2, 400 + o, p.w, 18, p.goal ? Hx("#ffd24a") : Rgb(90 + r * 150, 110 - r * 60, 140 - r * 90));
                D.FillRect(p.x - p.w / 2, 400 + o, p.w, 4, new Color(1, 1, 1, 0.25f));
            }
            if (p.goal) D.Txt("GOAL", p.x, 385, 22, Hx("#ffd24a"));
        }
        float py = 400 + Off(plats[i]);
        if (mode == 1) py = 400 - Mathf.Sin(Mathf.PI * Mathf.Min(1, jt)) * 110;
        if (mode == 2) py = 400;
        D.Ninja(px, py + G.Fo(), mode == 1 ? 0.4f : 0, mode == 0 ? ch : 0, mode == 1 ? 2 : 0);
        if (mode == 0 && G.act && armed)
        {
            D.Bar(px - 40, py - 130, 80, 12, ch, Hx("#ffd24a"));
            D.FillRect(px + 40 + ch * 260, 380, 2, 40, new Color(1, 1, 1, 0.6f));
        }
        D.Pop();
    }
}

// 2. ログバランス : 左スティックでバランス
public class S2 : Stage
{
    float th, om, t, dz, cd; const float need = 14f;
    const float DeadZone = 0.6f;   // ゲージの赤い範囲 (|傾き| がこれ以上)
    const float DeadLimit = 1f;    // デッドゾーンに居続けてよい秒数
    const float Cooldown = 0.5f;   // デッドゾーンから出た後、再突入すると即アウトになる秒数
    const float Fall = 0.85f;      // ゲージの端 (これ以上は傾かない)
    public S2() { name = "ログバランス"; limit = 20; hint = new[] { "左スティックで体勢を立て直せ！", "傾いている方向にスティックを倒すと戻る。赤いゾーンに1秒いるとアウト。出ても0.5秒は再突入できない。14秒耐えれば突破" }; }
    public override void Init() { th = 0.05f; om = 0; t = 0; dz = 0; cd = 0; }
    public override void Update(float dt)
    {
        t += dt;
        float a = 2.4f * th + 1.6f * Mathf.Sin(t * 2.1f) + 1.1f * Mathf.Sin(t * 3.7f + 1) * (t / need + 0.3f) - 7.5f * G.sx;
        om += a * dt; om *= 1 - 0.9f * dt; th += om * dt;
        // ゲージの端に達しても即アウトにはしない (端で止まる)。アウトになるのはデッドゾーン滞在が1秒に達したときだけ
        if (Mathf.Abs(th) > Fall) { th = Mathf.Sign(th) * Fall; if (om * th > 0) om = 0; }
        if (Mathf.Abs(th) >= DeadZone)
        {
            if (cd > 0) { G.Fail("クールダウン中にデッドゾーンへ…バランスを崩した！"); return; }
            if (dz == 0) G.Say("dz_in");
            dz += dt;
            if (dz >= DeadLimit) { G.Fail("デッドゾーンに1秒…バランスを崩した！"); return; }
        }
        else
        {
            if (dz > 0) { dz = 0; cd = Cooldown; G.Say("dz_out"); }   // 抜け出した → クールダウン開始
            else if (cd > 0) cd = Mathf.Max(0, cd - dt);
        }
        if (t >= need) G.Clear();
    }
    public override void Draw()
    {
        D.Bg(); D.Water();
        float cx = 480, cy = 410, r = 60;
        if (!D.Img("log", cx, cy, 0.5f, 0.5f, t * 2.2f))
        {
            D.Push(cx, cy, t * 2.2f);
            D.Circle(0, 0, r, Hx("#8a5a2b"));
            for (int k = 1; k < 4; k++) D.Circle(0, 0, k * 14, new Color(0.36f, 0.23f, 0.1f, 0.35f));
            D.Line(0, 0, r - 4, 0, 4, Hx("#5b3a1a"));
            D.Pop();
        }
        D.Ninja(cx, cy - r + 4 + G.Fo(), th * 1.3f, 0.3f, 1);
        D.Ui = true;
        D.FillRect(280, 70, 400, 16, new Color(0, 0, 0, 0.5f));
        float zw = 200f - DeadZone / Fall * 200f;   // 赤ゾーンの幅
        D.FillRect(280, 70, zw, 16, new Color(1, 0.35f, 0.35f, 0.5f)); D.FillRect(680 - zw, 70, zw, 16, new Color(1, 0.35f, 0.35f, 0.5f));
        D.FillRect(480 + th / Fall * 200 - 4, 64, 8, 28, Color.white);
        if (dz > 0)
        {
            float left = Mathf.Max(0, DeadLimit - dz);
            D.Bar(380, 126, 200, 10, left / DeadLimit, Hx("#ff5a5a"));
            D.Txt("DANGER  " + left.ToString("0.00"), 480, 156, 24, Hx("#ff5a5a"));
        }
        else if (cd > 0)
        {
            D.Bar(380, 126, 200, 10, cd / Cooldown, Hx("#facc15"));
            D.Txt("COOLDOWN  " + cd.ToString("0.00") + "  赤ゾーン禁止", 480, 156, 20, Hx("#facc15"));
        }
        D.Bar(280, 102, 400, 10, t / need, Hx("#4ade80"));
        D.Txt("BALANCE", 480, 62, 14, Hx("#9fd0ff"));
    }
}

// 3. サーモンラダー : スティックを下→上に弾く
public class S3 : Stage
{
    int r; bool needUp; float lim, by; const int top = 8;
    public S3() { name = "サーモンラダー"; limit = 20; hint = new[] { "左スティックを「下→上」と素早く弾いてバーを1段ずつ押し上げろ！", "一段ごとに制限時間あり。止まると握力切れ" }; }
    public override void Init() { r = 0; needUp = false; lim = 3; by = 440; }
    public override void Update(float dt)
    {
        lim -= dt;
        if (!needUp && G.sy > 0.7f) { needUp = true; G.Beep(220, 0.05f); }
        else if (needUp && G.sy < -0.7f)
        {
            r++; needUp = false; lim = Mathf.Max(1.5f, 2.6f - r * 0.1f); G.Beep(500 + r * 60, 0.08f); G.Rumble(0.4f, 80);
            if (r >= top) { G.Clear(); return; }
        }
        if (lim <= 0) { G.Fail("握力が尽きた…"); return; }
        float target = 440 - r * 46 + (needUp ? 16 : 0);
        by += (target - by) * Mathf.Min(1, dt * 14);
    }
    public override void Draw()
    {
        D.Bg(); D.Water();
        if (!D.ImgRect("rail", 296, 60, 8, 410)) { D.FillRect(296, 60, 8, 410, Hx("#555566")); D.FillRect(656, 60, 8, 410, Hx("#555566")); }
        else D.ImgRect("rail", 656, 60, 8, 410);
        for (int k = 0; k <= top; k++)
        {
            float y = 440 - k * 46; Color c = k == top ? Hx("#ffd24a") : Hx("#9999aa");
            Color tn = k == top ? Hx("#ffd24a") : Color.white;
            if (!D.ImgRect("peg", 284, y, 22, 6, tn)) { D.FillRect(284, y, 22, 6, c); D.FillRect(654, y, 22, 6, c); }
            else D.ImgRect("peg", 654, y, 22, 6, tn);
        }
        D.Txt("GOAL", 480, 52, 20, Hx("#ffd24a"));
        if (!D.ImgRect("bar", 270, by - 4, 420, 8)) D.FillRect(270, by - 4, 420, 8, Hx("#ccccdd"));
        D.NinjaHang(480, by + 4 + G.Fo(), 0, needUp ? 10 : -4);
        D.Ui = true;
        D.Bar(380, 100, 200, 10, lim / 2.6f, lim < 0.7f ? Hx("#ff5a5a") : Hx("#ffd24a"));
        D.Txt(needUp ? "↑ 上に押し上げろ！" : "↓ 下に引け", 480, 92, 18, Color.white);
        D.Txt(r + " / " + top, 840, 120, 36, Color.white);
    }
}

// 4. ジャンプハング : 振り子の頂点でボタン
public class S4 : Stage
{
    int n; float ph, w, A, px, tw, fromX; const int goal = 5;
    public S4() { name = "ジャンプハング"; limit = 20; hint = new[] { "振り子が前方に振れきった瞬間に下ボタン(B)！", "早すぎても遅すぎても落下。成功するごとに加速する" }; }
    public override void Init() { n = 0; ph = 0; w = 3.4f; A = 0.75f; px = 130; tw = 0; fromX = 130; }
    float Ang() { return A * Mathf.Sin(ph); }
    public override void Update(float dt)
    {
        ph += w * dt;
        if (tw > 0) { tw -= dt; float u = 1 - Mathf.Max(0, tw) / 0.3f; px = fromX + (130 + n * 150 - fromX) * u; return; }
        if (G.actP)
        {
            if (Ang() > 0.88f * A)
            {
                fromX = px; n++; tw = 0.3f; w *= 1.07f; G.Beep(600 + n * 70, 0.1f); G.Rumble(0.5f, 100);
                if (n >= goal) G.Clear();
            }
            else G.Fail(Ang() > 0 ? "タイミングが合わなかった！" : "逆方向に飛んだ！");
        }
    }
    public override void Draw()
    {
        D.Bg(); D.Water();
        if (!D.ImgRect("beam", 40, 100, 880, 8)) D.FillRect(40, 100, 880, 8, Hx("#444455"));
        for (int i = 0; i <= goal; i++)
        {
            float x = 130 + i * 150;
            if (!D.Img("handle", x, 108, 0.5f, 0f, 0f, 1f, 1f, i == goal ? Hx("#ffd24a") : Color.white))
            { D.Circle(x, 130, 9, i == goal ? Hx("#ffd24a") : Hx("#ccccdd")); D.FillRect(x - 2, 108, 4, 22, Hx("#ccccdd")); }
        }
        float a = Ang();
        D.NinjaHang(px, 130 + G.Fo(), G.state == St.FailAnim ? 0 : -a, a * 20);
        bool inWin = a > 0.88f * A;
        D.Ui = true;
        D.FillRect(330, 490, 300, 14, new Color(0, 0, 0, 0.5f));
        D.FillRect(330 + 300 * (0.5f + 0.88f / 2), 490, 300 * 0.06f, 14, inWin ? Hx("#4ade80") : Hx("#666677"));
        D.FillRect(330 + 300 * (0.5f + a / A / 2) - 3, 484, 6, 26, Color.white);
        if (inWin) D.Txt("NOW!", 480, 470, 30, Hx("#4ade80"));
        D.Txt(n + " / " + goal, 860, 180, 34, Color.white);
    }
}

// 5. そり立つ壁 : L/R交互連打で加速→ジャンプ→連打でよじ登る
public class S5 : Stage
{
    const float wx = 720f;
    float x, s, jt, jx0, cd; int last, phase /*0 run 1 jump 2 climb*/, cl, need;
    public S5() { name = "そり立つ壁"; limit = 18; hint = new[] { "L と R(または ZL / ZR)を交互に連打して加速！", "緑のゾーンで下ボタンでジャンプ → 最後は連打でよじ登れ" }; }
    public override void Init() { x = 60; s = 0; last = 0; phase = 0; cl = 0; cd = 3; jt = 0; need = 4; jx0 = 0; }
    public override void Update(float dt)
    {
        if (phase == 0)
        {
            int pr = G.lP ? 1 : G.rP ? 2 : 0;
            if (pr != 0) { s = Mathf.Min(1, s + (pr != last ? 0.085f : 0.02f)); last = pr; G.Beep(200 + s * 400, 0.03f, 0, 0.03f); }
            s = Mathf.Max(0, s - 0.3f * dt);
            x += s * 340 * dt;
            if (G.actP)
            {
                if (x >= wx - 110 && x <= wx - 15)
                {
                    if (s >= 0.6f) { phase = 1; jt = 0; jx0 = x; need = s > 0.85f ? 2 : 4; G.Beep(660, 0.1f); }
                    else G.Fail("スピード不足…壁を登れなかった！");
                }
                else if (x < wx - 110) G.Fail("ジャンプが早すぎた！");
            }
            if (x > wx - 10 && G.state == St.Play) G.Fail("ジャンプし損ねた！");
        }
        else if (phase == 1) { jt += dt * 2.2f; if (jt >= 1) { jt = 1; phase = 2; cd = 3.2f; } }
        else
        {
            cd -= dt; if (G.actP) { cl++; G.Beep(500 + cl * 80, 0.05f); G.Rumble(0.3f, 60); }
            if (cl >= need) G.Clear(); else if (cd <= 0) G.Fail("手が届かず落下！");
        }
    }
    static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float t) { float u = 1 - t; return u * u * a + 2 * u * t * b + t * t * c; }
    public override void Draw()
    {
        D.Bg();
        float px = x, py = 420;
        if (phase == 1) { px = jx0 + (wx + 105 - jx0) * jt; py = 420 - 290 * Mathf.Sin(jt * Mathf.PI / 2); }
        float cam = Mathf.Max(0, Mathf.Min(px - 250, 120));
        D.Push(-cam, 0);
        if (!D.ImgRect("ground", -50, 420, 1200, 120)) D.FillRect(-50, 420, 1200, 120, Hx("#1b2a3a"));
        bool wallImg = D.ImgRect("wall", wx - 80, 120, 340, 300);
        Vector2 p0 = new Vector2(wx - 80, 420), p1 = new Vector2(wx + 90, 420), p2 = new Vector2(wx + 110, 120);
        Color wc = Hx("#7a4a2a");
        for (int k = 0; k < 40 && !wallImg; k++)
        {
            Vector2 a = Bez(p0, p1, p2, k / 40f), b = Bez(p0, p1, p2, (k + 1) / 40f);
            D.FillRect(a.x, a.y, Mathf.Max(2f, b.x - a.x + 1.5f), 420 - a.y, wc);
        }
        if (!wallImg) { D.FillRect(wx + 110, 120, 150, 300, wc); D.FillRect(wx + 110, 114, 150, 8, Hx("#ffd24a")); }
        D.Txt("GOAL", wx + 190, 100, 20, Hx("#ffd24a"));
        if (phase == 0) { D.FillRect(wx - 110, 400, 95, 20, new Color(0.29f, 0.87f, 0.5f, 0.35f)); D.Txt("JUMP", wx - 62, 392, 14, Hx("#4ade80")); }
        if (phase == 0) D.Ninja(x, py + G.Fo(), 0.6f, 0, 0, G.clock * (6 + s * 20));
        else if (phase == 1) D.Ninja(px, py + G.Fo(), 0.5f, 0, 2);
        else D.NinjaHang(wx + 112, 128 + (1 - (float)cl / need) * 40 + G.Fo(), 0, 6);
        D.Pop();
        D.Ui = true;
        if (phase == 0)
        {
            D.Bar(300, 70, 360, 16, s, s >= 0.6f ? Hx("#4ade80") : Hx("#ffd24a"));
            D.FillRect(300 + 360 * 0.6f - 2, 66, 4, 24, Color.white);
            D.Txt("SPEED  (L / R を交互に連打)", 480, 62, 14, Hx("#9fd0ff"));
        }
        if (phase == 2)
        {
            D.Txt("下ボタン連打！", 480, 150, 30, Hx("#ffd24a")); D.Txt(cl + " / " + need, 480, 190, 28, Color.white);
            D.Bar(380, 205, 200, 10, cd / 3.2f, Hx("#ff5a5a"));
        }
    }
}

// 6. ロープクライム : L/R交互連打
public class S6 : Stage
{
    float p, grip, sw; int last;
    public S6() { name = "ファイナル・ロープクライム"; limit = 22; hint = new[] { "L と R(または ZL / ZR)を交互に連打して登れ！", "同じ側の連打は握力ダウン。頂上のベルを鳴らせば完全制覇！" }; }
    public override void Init() { p = 0; grip = 100; last = 0; sw = 0; }
    public override void Update(float dt)
    {
        grip -= (14 + p * 10) * dt;
        int pr = G.lP ? 1 : G.rP ? 2 : 0;
        if (pr != 0)
        {
            if (pr != last) { p += 0.02f; grip = Mathf.Min(100, grip + 2.6f); G.Beep(300 + p * 500, 0.04f, 1, 0.05f); }
            else grip -= 5;
            last = pr; sw = pr == 1 ? -1 : 1;
        }
        sw *= 1 - Mathf.Min(1, dt * 6);
        if (grip <= 0) { G.Fail("握力が尽きた…"); return; }
        if (p >= 1) { p = 1; G.Clear(); }
    }
    public override void Draw()
    {
        D.Bg();
        if (!D.ImgRect("ground", 0, 480, W, 60)) D.FillRect(0, 480, W, 60, Hx("#1b2a3a"));
        if (!D.ImgRect("rope", 477, 60, 6, 420)) D.FillRect(477, 60, 6, 420, Hx("#c9a36a"));
        if (!D.Img("bell", 480, 36, 0.5f, 0.05f, Mathf.Sin(G.clock * 4f) * 0.12f))
            D.Circle(480, 58, 20 + Mathf.Sin(G.clock * 6) * 1.5f, Hx("#ffd24a"));
        D.Txt("BELL", 480, 90, 16, Hx("#ffd24a"));
        float hy = 130 + (1 - p) * 200;
        D.NinjaHang(480 + sw * 3, hy + G.Fo(), sw * 0.06f, sw * 8);
        D.Ui = true;
        D.FillRect(80, 420 - 300 * grip / 100, 24, 300 * grip / 100, grip < 30 ? Hx("#ff5a5a") : Hx("#4ade80"));
        D.Txt("握力", 92, 108, 16, Hx("#9fd0ff"));
        D.Txt(Mathf.RoundToInt(p * 100) + "%", 840, 200, 40, Color.white);
        D.Txt("L / R 交互に連打！", 840, 240, 16, Hx("#9fd0ff"));
    }
}

// 7. リバースコンベアー : L/R交互連打で逆走するベルトを走り、ハードルは下ボタンでジャンプ
public class S7 : Stage
{
    const float Goal = 2300f, Belt0 = 135f, Belt1 = 175f, Run = 430f;
    static readonly float[] Hurdles = { 700f, 1150f, 1600f, 1950f };
    float x, s, jt; int last;
    public S7() { name = "リバースコンベアー"; limit = 24; hint = new[] { "L と R(または ZL / ZR)を交互に連打して、逆走するベルトを走り抜けろ！", "迫るハードルは下ボタンでジャンプ。後ろに流されたら落水" }; }
    public override void Init() { x = 260; s = 0.4f; jt = -1; last = 0; }
    public override void Update(float dt)
    {
        int pr = G.lP ? 1 : G.rP ? 2 : 0;
        if (pr != 0) { s = Mathf.Min(1, s + (pr != last ? 0.085f : 0.02f)); last = pr; G.Beep(200 + s * 400, 0.03f, 0, 0.03f); }
        s = Mathf.Max(0, s - 0.3f * dt);
        x += (s * Run - Mathf.Lerp(Belt0, Belt1, x / Goal)) * dt;
        if (G.actP && jt < 0) { jt = 0; G.Beep(660, 0.08f); }
        if (jt >= 0) { jt += dt / 0.55f; if (jt >= 1) jt = -1; }
        float h = jt >= 0 ? 90f * Mathf.Sin(jt * Mathf.PI) : 0f;
        foreach (var hx in Hurdles) if (Mathf.Abs(x - hx) < 20f && h < 32f) { G.Fail("ハードルにつまずいた！"); return; }
        if (x < 40) { G.Fail("ベルトに流された…"); return; }
        if (x >= Goal) G.Clear();
    }
    float JumpH() { return jt >= 0 ? 90f * Mathf.Sin(jt * Mathf.PI) : 0f; }
    public override void Draw()
    {
        D.Bg(); D.Water();
        float cam = Mathf.Clamp(x - 300, 0, Goal - 600);
        D.Push(-cam, 0);
        D.FillRect(0, 420, Goal + 300, 34, Hx("#3a3f4f"));
        float belt = Mathf.Lerp(Belt0, Belt1, x / Goal);
        float off = -((G.clock * belt) % 70f);
        for (float sx = -70; sx < Goal + 300; sx += 70) D.FillRect(sx + off + 70, 428, 26, 6, Hx("#ffd24a", 0.55f));
        D.FillRect(0, 454, Goal + 300, 6, Hx("#222633"));
        foreach (var hx in Hurdles) { D.FillRect(hx - 10, 376, 20, 44, Hx("#ff5a5a")); D.FillRect(hx - 14, 372, 28, 8, Hx("#ffd0d0")); }
        D.FillRect(Goal, 300, 10, 120, Hx("#ffd24a")); D.FillRect(Goal + 90, 300, 10, 120, Hx("#ffd24a")); D.FillRect(Goal, 292, 100, 10, Hx("#ffd24a"));
        D.Txt("GOAL", Goal + 50, 280, 20, Hx("#ffd24a"));
        D.Ninja(x, 420 - JumpH() + G.Fo(), 0.6f, 0, JumpH() > 5 ? 2 : 0, JumpH() > 5 ? float.NaN : G.clock * (6 + s * 20));
        D.Pop();
        D.Ui = true;
        D.Bar(300, 70, 360, 16, s, s * Run > Mathf.Lerp(Belt0, Belt1, x / Goal) ? Hx("#4ade80") : Hx("#ff5a5a"));
        D.Txt("SPEED  (L / R を交互に連打)  ジャンプ: 下ボタン", 480, 62, 14, Hx("#9fd0ff"));
        D.Txt(Mathf.RoundToInt(100f * Mathf.Clamp01(x / Goal)) + "%", 860, 120, 34, Color.white);
    }
    public override void Bot()
    {
        if (G.botTick(0.13f)) { if (G.botFlip) G.lP = true; else G.rP = true; }
        foreach (var hx in Hurdles) if (hx > x + 20 && hx - x < 70 && jt < 0) G.actP = true;
    }
}

// 8. ジャンピングスパイダー : L+R を押し続けて壁を突っ張り、スティックを上に弾いて登る。風には踏ん張る
public class S8 : Stage
{
    float p, t, nextGust, gust, gdir, bad, loose, grace; bool up; const int steps = 13;
    public S8() { name = "ジャンピングスパイダー"; limit = 22; hint = new[] { "L と R を同時に押し続けて壁を突っ張り、左スティックを上に弾いて登れ！", "風が吹いたら、矢印の向きにスティックを倒して踏ん張る。手が離れたら落下" }; }
    public override void Init() { p = 0; t = 0; nextGust = 2.4f; gust = 0; gdir = Random.value < 0.5f ? -1f : 1f; bad = 0; loose = 0; grace = 1.2f; up = false; }
    public bool Warning { get { return nextGust < 0.7f && nextGust > 0; } }
    public bool Blowing { get { return gust > 0; } }
    public float Dir { get { return gdir; } }
    public override void Update(float dt)
    {
        t += dt; grace -= dt;
        bool both = G.lH && G.rH;
        if (!both) loose += dt; else loose = Mathf.Max(0, loose - dt * 2f);
        if (loose > 0.35f && grace <= 0) { G.Fail("手が離れた！"); return; }
        if (both)
        {
            if (!up && G.sy < -0.7f) { up = true; p += 1f / steps; G.Beep(420 + p * 400, 0.06f); G.Rumble(0.3f, 60); }
            if (G.sy > -0.25f) up = false;
        }
        bool warnBefore = Warning;
        if (nextGust > 0) { nextGust -= dt; if (nextGust <= 0) gust = 1.0f; }   // 向きは警告の前に決めてある (警告と同じ向きに吹く)
        else { gust -= dt; if (gust <= 0) { nextGust = Random.Range(1.6f, 2.4f); gdir = Random.value < 0.5f ? -1f : 1f; } }
        if (!warnBefore && Warning) G.Say("wind");
        if (Blowing && G.sx * gdir < 0.5f) bad += dt; else bad = Mathf.Max(0, bad - dt * 1.5f);
        if (bad > 0.5f) { G.Fail("風に飛ばされた！"); return; }
        if (p >= 0.999f) { p = 1; G.Clear(); }
    }
    public override void Draw()
    {
        D.Bg(); D.Water();
        D.FillRect(240, 60, 44, 410, Hx("#3a4258")); D.FillRect(676, 60, 44, 410, Hx("#3a4258"));
        for (int k = 0; k < 10; k++) { D.FillRect(240, 90 + k * 40, 44, 3, Hx("#555e7a")); D.FillRect(676, 90 + k * 40, 44, 3, Hx("#555e7a")); }
        D.FillRect(284, 60, 392, 8, Hx("#ffd24a")); D.Txt("GOAL", 480, 52, 20, Hx("#ffd24a"));
        float y = 450 - p * 350, sway = Blowing ? gdir * 8f * Mathf.Sin(G.clock * 25f) : 0f;
        D.Ninja(480 + sway, y + G.Fo(), 0, 0.7f, 1);
        D.Ui = true;
        if (Blowing || Warning)
        {
            Color c = Blowing ? Hx("#ff5a5a") : Hx("#ffd24a");
            D.Txt((gdir < 0 ? "← " : "") + (Blowing ? "風！ " : "風が来る… ") + (gdir > 0 ? " →" : ""), 480, 140, 30, c);
            D.Txt(gdir < 0 ? "スティックを左へ" : "スティックを右へ", 480, 176, 18, Color.white);
        }
        D.Bar(380, 100, 200, 10, 1f - Mathf.Clamp01(bad / 0.5f), bad > 0.2f ? Hx("#ff5a5a") : Hx("#4ade80"));
        D.Txt((G.lH && G.rH) ? "L+R: ホールド中" : "L と R を同時に押し続けろ！", 480, 92, 16, (G.lH && G.rH) ? Hx("#4ade80") : Hx("#ff5a5a"));
        D.Txt(Mathf.RoundToInt(p * steps) + " / " + steps, 860, 120, 34, Color.white);
    }
    int botUp;
    public override void Bot()
    {
        G.lH = true; G.rH = true;
        if (Blowing || Warning) G.sx = gdir;
        botUp++; G.sy = (botUp % 10 < 5) ? -1f : 0f;
    }
}

// 9. ドラゴングライダー : レールを滑りながらスティックで体を振り、Aで離して奥の足場へ着地
public class S9 : Stage
{
    const float Gv = 900f, Len = 110f, T = 4.2f, GoalY = 390f, Gx0 = 510f, Gx1 = 770f;
    static readonly Vector2 A = new Vector2(90, 100), B = new Vector2(480, 190);
    float u, th, om; int mode; Vector2 pos, vel;
    public S9() { name = "ドラゴングライダー"; limit = 12; hint = new[] { "滑りながら左スティックで体を振って勢いをつけろ！", "下ボタンで手を離す。黄色い印が着地予測。金の足場に届けばクリア" }; }
    public override void Init() { u = 0; th = 0; om = 0; mode = 0; }
    Vector2 Hang() { return Vector2.Lerp(A, B, u); }
    Vector2 Feet() { return Hang() + Len * new Vector2(Mathf.Sin(th), Mathf.Cos(th)); }
    Vector2 SlideVel() { return (B - A) / T; }
    static float Predict(Vector2 p, Vector2 v)
    {
        float disc = v.y * v.y + 2f * Gv * (GoalY - p.y);
        if (disc < 0) return p.x;
        float tf = (-v.y + Mathf.Sqrt(disc)) / Gv;
        return p.x + v.x * tf;
    }
    Vector2 ReleaseVel() { return SlideVel() + Len * om * new Vector2(Mathf.Cos(th), -Mathf.Sin(th)); }
    public float PredictNow() { return Predict(Feet(), ReleaseVel()); }
    public bool Sliding { get { return mode == 0; } }
    public float Progress { get { return u; } }
    public bool InGoal(float x) { return x > Gx0 + 25 && x < Gx1 - 25; }
    public override void Update(float dt)
    {
        if (mode == 0)
        {
            u += dt / T;
            om += (-(Gv / Len) * Mathf.Sin(th) + 4.5f * G.sx - 0.15f * om) * dt; th += om * dt;
            if (Mathf.Abs(th) > 1.4f) { th = Mathf.Sign(th) * 1.4f; om = 0f; }
            if (G.actP) { pos = Feet(); vel = ReleaseVel(); mode = 1; G.Beep(700, 0.08f); return; }
            if (u >= 1) G.Fail("レールの終点でタイミングを逃した！");
        }
        else if (mode == 1)
        {
            vel.y += Gv * dt; pos += vel * dt;
            if (pos.y >= GoalY && pos.x > Gx0 && pos.x < Gx1) { pos.y = GoalY; mode = 2; G.Rumble(0.5f, 120); G.Clear(); }
            else if (pos.y >= 480) G.Fail("着地に失敗！水に落ちた！");
        }
    }
    public override void Draw()
    {
        D.Bg(); D.Water();
        D.FillRect(60, 120, 30, 350, Hx("#3a4258")); D.FillRect(A.x - 12, A.y - 8, 28, 10, Hx("#555e7a"));
        D.Line(A.x, A.y, B.x + 40, B.y + 13, 8, Hx("#8890aa"));
        D.FillRect(Gx0, GoalY, Gx1 - Gx0, 22, Hx("#ffd24a")); D.FillRect(Gx0, GoalY + 22, Gx1 - Gx0, 70, Hx("#3a4258")); D.Txt("GOAL", (Gx0 + Gx1) / 2, GoalY - 12, 20, Hx("#ffd24a"));
        if (mode == 0)
        {
            Vector2 h = Hang();
            D.FillRect(h.x - 12, h.y - 10, 24, 12, Hx("#ccccdd"));
            D.NinjaHang(h.x, h.y + 2 + G.Fo(), -th, 0);
            float px = PredictNow();
            D.Ui = true;
            D.Circle(Mathf.Clamp(px, 20, 940), GoalY - 4, 7, InGoal(px) ? Hx("#4ade80") : Hx("#ffd24a"));
            D.Txt("下ボタンで離す", 480, 92, 18, Color.white);
            D.Bar(380, 100, 200, 10, 1f - u, Hx("#ffd24a"));
        }
        else
        {
            D.Ninja(pos.x, pos.y + G.Fo(), 0.3f, 0, 2);
        }
    }
    float botSwing;
    public override void Bot()
    {
        if (mode != 0) return;
        G.sx = om >= 0 ? 1f : -1f;          // 共振させて振れ幅を稼ぐ
        float px = PredictNow();
        if (InGoal(px) && u > 0.3f) G.actP = true;
        else if (u > 0.55f && om > 2f && th > -0.3f && th < 0.6f) G.actP = true;   // 勢いが付いたら離す
        else if (u > 0.97f) G.actP = true;
    }
}

// 10. ウォールリフティング : A連打で壁を持ち上げながら、スティックで下をくぐり抜ける
public class S10 : Stage
{
    static readonly float[] Panels = { 330f, 540f, 750f };
    const float Half = 48f, Need = 0.57f;
    float x, h; bool botGo;
    public S10() { name = "ウォールリフティング"; limit = 18; hint = new[] { "下ボタン(A)を連打して壁を持ち上げろ！手を止めると落ちてくる", "持ち上げたまま左スティックで右へ進み、3枚の壁をくぐり抜けろ" }; }
    public override void Init() { x = 110; h = 0; botGo = false; }
    public override void Update(float dt)
    {
        if (G.actP) { h = Mathf.Min(1, h + 0.25f); G.Beep(300 + h * 500, 0.03f, 1, 0.04f); }
        h = Mathf.Max(0, h - 0.75f * dt);   // 1秒に約3回の連打で壁を保てる
        x += G.sx * 130f * dt; x = Mathf.Clamp(x, 60, 900);
        foreach (var px in Panels) if (Mathf.Abs(x - px) < Half && h < Need) { G.Fail("壁に押しつぶされた！"); return; }
        if (x >= 880) G.Clear();
    }
    public override void Draw()
    {
        D.Bg();
        D.FillRect(0, 420, W, 120, Hx("#1b2a3a"));
        float yb = 420 - 150f * h;
        foreach (var px in Panels)
        {
            D.FillRect(px - Half, 40, Half * 2, yb - 40, Hx("#7a4a2a")); D.FillRect(px - Half, yb - 8, Half * 2, 8, Hx("#ffd24a"));
            D.FillRect(px - 6, 40, 12, yb - 40, Hx("#5b3a1a", 0.6f));
        }
        D.FillRect(880, 300, 8, 120, Hx("#ffd24a")); D.Txt("GOAL", 886, 290, 18, Hx("#ffd24a"));
        D.Ninja(x, 420 + G.Fo(), 0.4f, 0, 0, G.sx != 0 ? G.clock * 14f : float.NaN);
        D.Ui = true;
        D.Bar(300, 70, 360, 16, h, h >= Need ? Hx("#4ade80") : Hx("#ff5a5a"));
        D.FillRect(300 + 360 * Need - 2, 66, 4, 24, Color.white);
        D.Txt("LIFT  (下ボタン連打)  ← → で移動", 480, 62, 14, Hx("#9fd0ff"));
    }
    public override void Bot()
    {
        if (h >= 0.8f) botGo = true;           // まず壁を持ち上げてから歩き出す
        G.sx = botGo ? 1f : 0f;
        if (G.botTick(botGo ? 0.28f : 0.12f)) G.actP = true;   // 歩きながらは約3.5回/秒
    }
}
