// 3Dリプレイ用の高ポリゴンなメッシュを手続き的に作る (面取りした箱・球・円柱・カプセル・釣り鐘)。
// Unity 標準のプリミティブより面数が多く、角が丸いので、ライトと影の映りが滑らかになる。
using System.Collections.Generic;
using UnityEngine;

public static class MeshGen
{
    static readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
    static readonly List<int> T = new List<int>();

    static void Flush(Mesh m)
    {
        m.Clear();
        m.indexFormat = V.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        m.SetVertices(V); m.SetNormals(N); m.SetTriangles(T, 0);
        m.RecalculateBounds();
        V.Clear(); N.Clear(); T.Clear();
    }

    // 断面 (半径, 高さ) を下から上へ並べ、Y軸まわりに回転させた形。法線は断面の隣り合う点から求める (滑らか)
    public static void Lathe(Mesh m, List<Vector2> prof, int seg)
    {
        int n = prof.Count;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = prof[Mathf.Max(0, i - 1)], b = prof[Mathf.Min(n - 1, i + 1)];
            Vector2 t = b - a; Vector2 nn = new Vector2(t.y, -t.x).normalized;
            for (int s = 0; s <= seg; s++)
            {
                float ang = s * Mathf.PI * 2f / seg, c = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                V.Add(new Vector3(prof[i].x * c, prof[i].y, prof[i].x * sn));
                N.Add(new Vector3(nn.x * c, nn.y, nn.x * sn));
            }
        }
        for (int i = 0; i < n - 1; i++)
            for (int s = 0; s < seg; s++)
            {
                int a = i * (seg + 1) + s, b = a + 1, c = a + seg + 1, d = c + 1;
                T.Add(a); T.Add(c); T.Add(b); T.Add(b); T.Add(c); T.Add(d);
            }
        Flush(m);
    }

    static void Arc(List<Vector2> p, Vector2 center, float r, float a0, float a1, int steps)
    {
        for (int i = 0; i <= steps; i++) { float a = Mathf.Lerp(a0, a1, i / (float)steps) * Mathf.Deg2Rad; p.Add(center + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a))); }
    }

    // 球 (直径1)
    public static void Sphere(Mesh m, int seg, int rings)
    {
        var p = new List<Vector2>(); Arc(p, Vector2.zero, 0.5f, -90f, 90f, rings);
        p[0] = new Vector2(0, -0.5f); p[p.Count - 1] = new Vector2(0, 0.5f);
        Lathe(m, p, seg);
    }

    // 円柱 (半径 r, 長さ len, 縁の丸み bevel)。軸は Y
    public static void Cylinder(Mesh m, float r, float len, float bevel, int seg)
    {
        float b = Mathf.Min(bevel, r * 0.9f, len * 0.45f), h = len * 0.5f;
        var p = new List<Vector2>();
        p.Add(new Vector2(0, -h));
        if (b > 1e-4f) { Arc(p, new Vector2(r - b, -h + b), b, -90f, 0f, 4); Arc(p, new Vector2(r - b, h - b), b, 0f, 90f, 4); }
        else { p.Add(new Vector2(r, -h)); p.Add(new Vector2(r, h)); }
        p.Add(new Vector2(0, h));
        Lathe(m, p, seg);
    }

    // カプセル (半径 r、両端の半球の中心の間隔 L)。軸は Y
    public static void Capsule(Mesh m, float r, float L, int seg, int rings)
    {
        var p = new List<Vector2>(); float h = L * 0.5f;
        Arc(p, new Vector2(0, -h), r, -90f, 0f, rings);
        Arc(p, new Vector2(0, h), r, 0f, 90f, rings);
        p[0] = new Vector2(0, -h - r); p[p.Count - 1] = new Vector2(0, h + r);
        Lathe(m, p, seg);
    }

    // 釣り鐘 (幅 w, 高さ h)
    public static void Bell(Mesh m, float w, float h, int seg)
    {
        float[,] q = { { 0f, -0.44f }, { 0.44f, -0.44f }, { 0.50f, -0.50f }, { 0.49f, -0.42f }, { 0.44f, -0.28f }, { 0.38f, -0.10f }, { 0.30f, 0.10f }, { 0.22f, 0.28f }, { 0.12f, 0.40f }, { 0.05f, 0.46f }, { 0f, 0.50f } };
        var p = new List<Vector2>();
        for (int i = 0; i < q.GetLength(0); i++) p.Add(new Vector2(q[i, 0] * 2f * (w * 0.5f), q[i, 1] * h));
        for (int pass = 0; pass < 2; pass++)   // 角を丸めて滑らかにする (両端は固定)
        {
            var n = new List<Vector2> { p[0] };
            for (int i = 0; i < p.Count - 1; i++) { n.Add(Vector2.Lerp(p[i], p[i + 1], 0.25f)); n.Add(Vector2.Lerp(p[i], p[i + 1], 0.75f)); }
            n.Add(p[p.Count - 1]); p = n;
        }
        Lathe(m, p, seg);
    }

    // 面取りした箱 (半寸法 hx,hy,hz / 角の丸み r / 丸みの分割数 S)
    public static void Box(Mesh m, float hx, float hy, float hz, float bevel, int S)
    {
        float[] h = { hx, hy, hz };
        float r = Mathf.Min(bevel, Mathf.Min(hx, Mathf.Min(hy, hz)) * 0.9f);
        var node = new float[3][];
        for (int a = 0; a < 3; a++)
        {
            var l = new List<float>();
            for (int k = 0; k <= S; k++) l.Add(-h[a] + r * k / S);
            for (int k = 0; k <= S; k++) l.Add(h[a] - r + r * k / S);
            node[a] = l.ToArray();
        }
        for (int a = 0; a < 3; a++)
            for (int sg = -1; sg <= 1; sg += 2)
            {
                int b = (a + 1) % 3, c = (a + 2) % 3, nb = node[b].Length, nc = node[c].Length, i0 = V.Count;
                for (int i = 0; i < nb; i++)
                    for (int j = 0; j < nc; j++)
                    {
                        var p = new float[3]; p[a] = sg * h[a]; p[b] = node[b][i]; p[c] = node[c][j];
                        var inner = new float[3]; for (int k = 0; k < 3; k++) inner[k] = Mathf.Clamp(p[k], -(h[k] - r), h[k] - r);
                        Vector3 d = new Vector3(p[0] - inner[0], p[1] - inner[1], p[2] - inner[2]);
                        Vector3 nrm = d.sqrMagnitude > 1e-12f ? d.normalized : Vector3.zero;
                        V.Add(new Vector3(inner[0], inner[1], inner[2]) + nrm * r); N.Add(nrm);
                    }
                for (int i = 0; i < nb - 1; i++)
                    for (int j = 0; j < nc - 1; j++)
                    {
                        int q0 = i0 + i * nc + j, q1 = q0 + 1, q2 = q0 + nc, q3 = q2 + 1;
                        AddTri(q0, q2, q1); AddTri(q1, q2, q3);
                    }
            }
        Flush(m);
    }

    static void AddTri(int a, int b, int c)   // 法線の向きに合わせて巻き方向を決める
    {
        Vector3 cr = Vector3.Cross(V[b] - V[a], V[c] - V[a]);
        if (Vector3.Dot(cr, N[a] + N[b] + N[c]) >= 0) { T.Add(a); T.Add(b); T.Add(c); } else { T.Add(a); T.Add(c); T.Add(b); }
    }
}
