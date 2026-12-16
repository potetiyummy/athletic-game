// 960x540 の論理座標(y下向き)で描くと、実際の Camera + SpriteRenderer / uGUI Text に変換する描画層。
// スプライトはすべて実行時に生成するので外部アセット不要。
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Gfx
{
    public static Gfx I;
    public const float W = 960f, H = 540f;
    const float U = 0.01f;   // 論理1px = ワールド0.01unit (カメラ ortho size = 2.7)

    Sprite sqr, cir; Font font;
    Transform root; Camera cam, bgCam; RectTransform canvasRt;
    readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
    readonly List<Text> tpool = new List<Text>();
    int n, prevN, tn, prevT;
    Matrix4x4 M = Matrix4x4.identity;
    readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();

    public static Color Hx(string h, float a = 1f) { Color c; ColorUtility.TryParseHtmlString(h, out c); c.a = a; return c; }
    public static Color Rgb(float r, float g, float b, float a = 1f) { return new Color(r / 255f, g / 255f, b / 255f, a); }

    public Gfx(GameObject host)
    {
        I = this;
        root = new GameObject("World").transform; root.SetParent(host.transform, false);

        var tex = new Texture2D(4, 4); tex.filterMode = FilterMode.Point;
        var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.white;
        tex.SetPixels(px); tex.Apply();
        sqr = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);

        int sz = 64; var ct = new Texture2D(sz, sz, TextureFormat.RGBA32, false); ct.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < sz; y++) for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(sz / 2f, sz / 2f));
                ct.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(sz / 2f - d)));
            }
        ct.Apply();
        cir = Sprite.Create(ct, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), sz);

        font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Gothic", "Meiryo", "MS Gothic", "Hiragino Sans", "Noto Sans CJK JP" }, 32);

        // レターボックス用の黒背景カメラ
        var bgGo = new GameObject("BackgroundCamera"); bgGo.transform.SetParent(host.transform, false);
        bgCam = bgGo.AddComponent<Camera>(); bgCam.clearFlags = CameraClearFlags.SolidColor; bgCam.backgroundColor = Color.black;
        bgCam.cullingMask = 0; bgCam.depth = -10;

        // メインカメラ (正投影)
        cam = Camera.main;
        if (cam == null) { var cg = new GameObject("Main Camera") { tag = "MainCamera" }; cam = cg.AddComponent<Camera>(); }
        cam.orthographic = true; cam.orthographicSize = H * U / 2f;
        cam.transform.position = new Vector3(0, 0, -10); cam.transform.rotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.depth = 0;

        // 文字用 Canvas (Screen Space - Camera)
        var cvGo = new GameObject("TextCanvas"); cvGo.transform.SetParent(host.transform, false);
        var cv = cvGo.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 1f; cv.sortingOrder = 100;
        var sc = scaler = cvGo.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(W, H); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; sc.matchWidthOrHeight = 0.5f;
        canvasRt = cvGo.GetComponent<RectTransform>();
        UpdateViewport();
    }

    // 画面の比率が 16:9 と違うときは、黒い帯を出さず拡大して画面全体を埋める (はみ出す部分は見えなくなる)
    float offX, offY, ortho = H * U / 2f; CanvasScaler scaler;
    public float VisX0 { get { return offX; } }  public float VisX1 { get { return W - offX; } }
    public float VisY0 { get { return offY; } }  public float VisY1 { get { return H - offY; } }
    void UpdateViewport()
    {
        float sa = (float)Screen.width / Mathf.Max(1, Screen.height), ta = W / H;
        float visW = sa > ta ? W : H * sa, visH = sa > ta ? W / sa : H;   // 画面に見える論理座標の範囲
        offX = (W - visW) / 2f; offY = (H - visH) / 2f; ortho = visH * U / 2f;
        cam.rect = new Rect(0, 0, 1, 1);
        if (cam.orthographic) cam.orthographicSize = ortho;
        if (scaler != null) scaler.matchWidthOrHeight = sa > ta ? 0f : 1f;
    }

    // ---- frame ----
    public void Begin() { UpdateViewport(); n = 0; tn = 0; M = Matrix4x4.identity; stack.Clear(); cur.Clear(); ui = false; uiFit = false; uiS = 1f; sup = 0; }
    // ---- 3Dリプレイ用: 描画命令を 30Hz で記録する (スプライトではなく「何を描いたか」を残す) ----
    // k: 0=矩形(a,b=x,y c,d=w,h) 1=円(a,b=中心 c=半径) 2=線(a,b→c,d  e=太さ) 3=画像(m=変換 a,b=中心 c,d=幅高 nm=名前)
    //    5=立ち姿(a,b=足元 c=lean d=crouch e=arms f=leg) 6=ぶら下がり(a,b=手元 c=角度 d=kick)
    public struct Cmd { public int k; public string nm; public Matrix4x4 m; public float a, b, c, d, e, f; public Color col; }
    public bool Recording; int sup;
    bool ui; public bool Ui { get { return ui; } set { ui = value; if (value) UiFit(); } }
    // UI (文字・パネル・ゲージ) は、拡大で切れないように、見える範囲に収まる大きさに縮めて配置する
    bool uiFit; float uiS = 1f;
    // 画面上の位置(ピクセル, 左下原点) → UI の論理座標 (UiFit 後の座標系)
    public Vector2 ToUi(Vector2 sp)
    {
        float visW = W - 2 * offX, visH = H - 2 * offY, s = Mathf.Min(visW / W, visH / H);
        float x = offX + sp.x / Mathf.Max(1, Screen.width) * visW, y = offY + (1f - sp.y / Mathf.Max(1, Screen.height)) * visH;
        return new Vector2((x - W / 2f) / s + W / 2f, (y - H / 2f) / s + H / 2f);
    }
    public void UiFit()
    {
        if (uiFit) return; uiFit = true;
        float visW = W - 2 * offX, visH = H - 2 * offY; uiS = Mathf.Min(visW / W, visH / H);
        M = Matrix4x4.Translate(new Vector3(W / 2f, H / 2f, 0)) * Matrix4x4.Scale(new Vector3(uiS, uiS, 1)) * Matrix4x4.Translate(new Vector3(-W / 2f, -H / 2f, 0));
    }
    public readonly List<Cmd[]> Frames = new List<Cmd[]>();
    public readonly List<float> FrameT = new List<float>();   // 各フレームの記録時刻(秒)。fps が変わってもリプレイの速さを保つ
    float recClock;
    public float EvT = -1; public int EvKind;   // ミス(2)・クリア(1)の瞬間 (リプレイの演出に使う)
    public void MarkEvent(int kind) { if (Recording) { EvT = recClock; EvKind = kind; } }
    public void ClearFrames() { Frames.Clear(); FrameT.Clear(); recClock = 0; recT = 0; EvT = -1; EvKind = 0; }
    readonly List<Cmd> cur = new List<Cmd>(); float recT;
    public Camera Cam { get { return cam; } }
    public Sprite GetSprite(string name) { return Spr(name); }
    public void ResetCam()
    {
        cam.orthographic = true; cam.orthographicSize = ortho;
        cam.transform.position = new Vector3(0, 0, -10); cam.transform.rotation = Quaternion.identity;
    }
    bool On { get { return Recording && sup == 0 && !Ui; } }
    void Rec(int k, string nm, Matrix4x4 m, float a, float b, float c, float d, float e, float f, Color col)
    {
        if (On) cur.Add(new Cmd { k = k, nm = nm, m = m, a = a, b = b, c = c, d = d, e = e, f = f, col = col });
    }
    public void End()
    {
        if (Recording)
        {
            recT += Time.unscaledDeltaTime; recClock += Time.unscaledDeltaTime;
            if ((Frames.Count == 0 || recT >= 1f / 30f) && Frames.Count < 1800) { recT = 0; Frames.Add(cur.ToArray()); FrameT.Add(recClock); }
        }
        for (int i = n; i < prevN; i++) pool[i].enabled = false;
        for (int i = tn; i < prevT; i++) tpool[i].gameObject.SetActive(false);
        prevN = n; prevT = tn;
    }

    public void Push(float x, float y, float angRad = 0f)
    {
        stack.Push(M);
        M = M * Matrix4x4.TRS(new Vector3(x, y, 0), Quaternion.Euler(0, 0, angRad * Mathf.Rad2Deg), Vector3.one);
    }
    public void Pop() { M = stack.Pop(); }

    SpriteRenderer Get(Sprite s)
    {
        if (n == pool.Count)
        {
            var go = new GameObject("s"); go.transform.SetParent(root, false);
            pool.Add(go.AddComponent<SpriteRenderer>());
        }
        var r = pool[n]; r.sprite = s; r.sortingOrder = n; r.enabled = true; n++;
        return r;
    }
    void Place(SpriteRenderer r, float cx, float cy, float w, float h, Color c)
    {
        Vector3 ctr = M.MultiplyPoint3x4(new Vector3(cx, cy, 0));
        Vector3 ax = M.MultiplyVector(new Vector3(1, 0, 0)), ay = M.MultiplyVector(new Vector3(0, 1, 0));
        float ang = -Mathf.Atan2(ax.y, ax.x) * Mathf.Rad2Deg;
        var t = r.transform;
        t.localPosition = new Vector3((ctr.x - W / 2f) * U, (H / 2f - ctr.y) * U, 0);
        t.localRotation = Quaternion.Euler(0, 0, ang);
        Vector3 b = r.sprite.bounds.size;
        t.localScale = new Vector3(w * ax.magnitude * U / b.x, h * ay.magnitude * U / b.y, 1);
        r.color = c;
    }

    // ---- 画像素材 (Resources/Sprites/<name>.png, 論理サイズ=画像サイズ/2。無ければ false を返す) ----
    readonly Dictionary<string, Sprite> imgs = new Dictionary<string, Sprite>();
    Sprite Spr(string name)
    {
        Sprite s;
        if (imgs.TryGetValue(name, out s)) return s;
        var t = Resources.Load<Texture2D>("Sprites/" + name);
        s = t != null ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 200f) : null;
        imgs[name] = s; return s;
    }
    public bool Has(string name) { return Spr(name) != null; }
    // 矩形(左上x,y と幅高さ)に引き伸ばして描く
    public bool ImgRect(string name, float x, float y, float w, float h, Color? tint = null)
    {
        var s = Spr(name); if (s == null) return false;
        Rec(3, name, M, x + w / 2f, y + h / 2f, w, h, 0, 0, tint ?? Color.white);
        Place(Get(s), x + w / 2f, y + h / 2f, w, h, tint ?? Color.white); return true;
    }
    // 等倍で描く。(x,y)=画像上の基準点(pvx,pvy は 0..1, 左上原点)の位置。rot はその点まわり
    public bool Img(string name, float x, float y, float pvx, float pvy, float rot = 0f, float sx = 1f, float sy = 1f, Color? tint = null)
    {
        var s = Spr(name); if (s == null) return false;
        float w = s.texture.width / 2f, h = s.texture.height / 2f;
        Push(x, y, rot);
        Rec(3, name, M, (0.5f - pvx) * w * sx, (0.5f - pvy) * h * sy, w * sx, h * sy, 0, 0, tint ?? Color.white);
        Place(Get(s), (0.5f - pvx) * w * sx, (0.5f - pvy) * h * sy, w * sx, h * sy, tint ?? Color.white);
        Pop(); return true;
    }

    public void FillRect(float x, float y, float w, float h, Color c)
    {
        if (uiFit && stack.Count == 0)   // 画面の端までのパネルは、見える範囲の端まで伸ばす
        {
            float x0 = (offX - W / 2f) / uiS + W / 2f, x1 = (W - offX - W / 2f) / uiS + W / 2f, y0 = (offY - H / 2f) / uiS + H / 2f, y1 = (H - offY - H / 2f) / uiS + H / 2f;
            float r = x + w, b = y + h;
            if (x <= 0.5f) x = Mathf.Min(x, x0 - 1f); if (r >= W - 0.5f) r = Mathf.Max(r, x1 + 1f);
            if (y <= 0.5f) y = Mathf.Min(y, y0 - 1f); if (b >= H - 0.5f) b = Mathf.Max(b, y1 + 1f);
            w = r - x; h = b - y;
        }
        Rec(0, null, M, x, y, w, h, 0, 0, c); Place(Get(sqr), x + w / 2f, y + h / 2f, w, h, c);
    }
    public void Circle(float x, float y, float r, Color c) { Rec(1, null, M, x, y, r, 0, 0, 0, c); Place(Get(cir), x, y, r * 2f, r * 2f, c); }
    public void Line(float x1, float y1, float x2, float y2, float wd, Color c)
    {
        Rec(2, null, M, x1, y1, x2, y2, wd, 0, c);
        sup++;
        float dx = x2 - x1, dy = y2 - y1, len = Mathf.Sqrt(dx * dx + dy * dy);
        if (len > 0.01f) { Push(x1, y1, Mathf.Atan2(dy, dx)); FillRect(0, -wd / 2f, len, wd, c); Pop(); }
        Circle(x1, y1, wd / 2f, c); Circle(x2, y2, wd / 2f, c);
        sup--;
    }

    // al: 0=左 1=中央 2=右。y は文字のおおよその基準線
    public void Txt(string s, float x, float y, float sz, Color c, int al = 1)
    {
        if (tn == tpool.Count)
        {
            var go = new GameObject("t", typeof(RectTransform)); go.transform.SetParent(canvasRt, false);
            var t = go.AddComponent<Text>(); t.font = font; t.fontStyle = FontStyle.Bold; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0, 1);
            tpool.Add(t);
        }
        s = SasukeGame.I.Ops(s);   // コントローラー / キーボードで操作の呼び方を切り替える
        sz *= M.lossyScale.x;   // UI の縮小に合わせて文字も縮める
        var tx = tpool[tn++]; tx.gameObject.SetActive(true);
        Vector3 p = M.MultiplyPoint3x4(new Vector3(x, y, 0));
        tx.text = s; tx.fontSize = Mathf.RoundToInt(sz); tx.color = c;
        tx.alignment = al == 0 ? TextAnchor.UpperLeft : al == 1 ? TextAnchor.UpperCenter : TextAnchor.UpperRight;
        var rt = tx.rectTransform; rt.pivot = new Vector2(al == 0 ? 0f : al == 1 ? 0.5f : 1f, 1f);
        // 画面からはみ出す文字は、使える幅に収まるように折り返す (どの画面サイズでも見切れないように)
        const float Mg = 12f;
        float lo = offX + Mg, hi = W - offX - Mg;
        float avail = al == 0 ? hi - p.x : al == 1 ? 2f * Mathf.Min(p.x - lo, hi - p.x) : p.x - lo;
        avail = Mathf.Max(avail, 120f);
        float yy = p.y - sz * 0.85f;
        if (MeasureW(tx, s, sz) > avail)
        {
            tx.horizontalOverflow = HorizontalWrapMode.Wrap;
            rt.sizeDelta = new Vector2(avail, 2000f);
            float ph = tx.preferredHeight;
            rt.sizeDelta = new Vector2(avail, ph);
            if (yy + ph > H - offY - Mg) yy = Mathf.Max(offY + Mg, H - offY - Mg - ph);      // 下にはみ出すなら上へずらす
        }
        else { tx.horizontalOverflow = HorizontalWrapMode.Overflow; rt.sizeDelta = new Vector2(1400, sz * 1.5f); }
        rt.anchoredPosition = new Vector2(p.x - offX, -(yy - offY));
    }
    readonly Dictionary<string, float> measured = new Dictionary<string, float>();
    float MeasureW(Text tx, string s, float sz)
    {
        string key = s + "|" + sz; float w;
        if (measured.TryGetValue(key, out w)) return w;
        tx.horizontalOverflow = HorizontalWrapMode.Overflow; w = tx.preferredWidth;
        if (measured.Count > 600) measured.Clear();
        measured[key] = w; return w;
    }

    public void Bar(float x, float y, float w, float h, float v, Color c)
    {
        sup++;
        FillRect(x, y, w, h, new Color(0, 0, 0, 0.55f));
        FillRect(x, y, w * Mathf.Clamp01(v), h, c);
        FillRect(x, y, w, 2, Color.white); FillRect(x, y + h - 2, w, 2, Color.white);
        FillRect(x, y, 2, h, Color.white); FillRect(x + w - 2, y, 2, h, Color.white);
        sup--;
    }

    // ---- stage art ----
    public void Bg()
    {
        if (ImgRect("bg", 0, 0, W, H)) return;
        float clock = SasukeGame.I.clock;
        Color top = Hx("#04060f"), bot = Hx("#13203b");
        for (int i = 0; i < 27; i++) FillRect(0, i * 20, W, 20, Color.Lerp(top, bot, i / 26f));
        for (int i = 0; i < 5; i++)
        {
            float x = 100 + i * 190 + Mathf.Sin(clock * 0.7f + i) * 40f;
            for (int k = 0; k < 6; k++) FillRect(x - 6 - k * 14, 0, 12 + k * 28, H, new Color(1, 0.94f, 0.78f, 0.012f));
        }
    }
    public void Water()
    {
        float y0 = 470, clock = SasukeGame.I.clock;
        if (ImgRect("water", -20 + Mathf.Sin(clock * 1.5f) * 10f, y0, 1000, 70)) return;
        FillRect(0, y0, W, H - y0, Hx("#0a3159"));
        for (int x = 0; x < W; x += 20) FillRect(x, y0 + Mathf.Sin(x * 0.03f + clock * 2f) * 3f, 20, 2, new Color(0.55f, 0.78f, 1f, 0.6f));
    }

    // 立ち姿: 足元 (x,y)。arms: 0=下 1=横 2=上
    public void Ninja(float x, float y, float lean = 0, float crouch = 0, int arms = 0, float leg = float.NaN)
    {
        Rec(5, null, M, x, y, lean, crouch, arms, leg, Color.white);
        sup++; NinjaDraw(x, y, lean, crouch, arms, leg); sup--;
    }
    void NinjaDraw(float x, float y, float lean, float crouch, int arms, float leg)
    {
        bool run = !float.IsNaN(leg);
        string nm = run ? (Mathf.Sin(leg) > 0 ? "ninja_run1" : "ninja_run2") : crouch > 0.5f ? "ninja_crouch" : arms == 1 ? "ninja_out" : arms == 2 ? "ninja_up" : "ninja_stand";
        if (Img(nm, x, y, 0.5f, 142f / 150f, run ? 0f : lean * 0.3f)) return;
        Push(x, y);
        float hipY = -40 + crouch * 10, shY = -76 + crouch * 18, lx = lean * 28;
        Color dark = Hx("#222222"), body = Hx("#ff7a18"), arm = Hx("#ff9a3c");
        if (float.IsNaN(leg)) { Line(0, hipY, -10, 0, 9, dark); Line(0, hipY, 10, 0, 9, dark); }
        else
        {
            float a = Mathf.Sin(leg) * 18f;
            Line(0, hipY, a, -Mathf.Abs(Mathf.Cos(leg)) * 10f, 9, dark); Line(0, hipY, -a, -Mathf.Abs(Mathf.Sin(leg)) * 10f, 9, dark);
        }
        Line(0, hipY, lx, shY, 12, body);
        if (arms == 1) { Line(lx, shY + 4, lx - 34, shY - 6, 7, arm); Line(lx, shY + 4, lx + 34, shY - 6, 7, arm); }
        else if (arms == 2) { Line(lx, shY + 4, lx - 20, shY - 28, 7, arm); Line(lx, shY + 4, lx + 20, shY - 28, 7, arm); }
        else { Line(lx, shY + 4, lx - 16 - lean * 10, shY + 24, 7, arm); Line(lx, shY + 4, lx + 16 - lean * 10, shY + 24, 7, arm); }
        Circle(lx * 1.2f, shY - 14, 11, Hx("#ffd7b0"));
        FillRect(lx * 1.2f - 11, shY - 20, 22, 5, Color.white);
        Pop();
    }
    // ぶら下がり姿: 手元 (x,y)
    public void NinjaHang(float x, float y, float ang = 0, float kick = 0)
    {
        Rec(6, null, M, x, y, ang, kick, 0, 0, Color.white);
        sup++; NinjaHangDraw(x, y, ang, kick); sup--;
    }
    void NinjaHangDraw(float x, float y, float ang, float kick)
    {
        if (Img(kick > 3f ? "ninja_hang_b" : "ninja_hang_a", x, y, 0.5f, 6f / 130f, ang)) return;
        Push(x, y, ang);
        Color dark = Hx("#222222"), body = Hx("#ff7a18"), arm = Hx("#ff9a3c");
        Line(-7, 0, -4, 34, 7, arm); Line(7, 0, 4, 34, 7, arm);
        Line(0, 34, 0, 76, 12, body);
        Line(0, 76, -6 + kick, 112, 9, dark); Line(0, 76, 6 + kick, 112, 9, dark);
        Circle(0, 24, 11, Hx("#ffd7b0")); FillRect(-11, 18, 22, 5, Color.white);
        Pop();
    }
}
