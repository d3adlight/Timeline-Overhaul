// Draws the blood pictures that are built into the mod: art <output folder> <preview folder>
// blood.png: two big splatters on top, below them 4 small splatters, 2 runs, 2 drops. blood_n.png: their surface. wound.png: what a wound looks like from the middle (left) to the edge.
using System; using System.IO; using System.IO.Compression; using System.Collections.Generic;
const int S = 1024;
var h = new float[S * S];
var rnd = new Random(77);
float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
float Hash(int x, int y) { uint k = (uint)(x * 374761393 + y * 668265263); k = (k ^ (k >> 13)) * 1274126177u; return ((k ^ (k >> 16)) & 65535) / 65535f; }
float Noise(float x, float y, int wrap = 0) { int xi = (int)MathF.Floor(x), yi = (int)MathF.Floor(y); float fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); int W(int v) => wrap > 0 ? ((v % wrap) + wrap) % wrap : v; float a = Hash(xi, W(yi)), b = Hash(xi + 1, W(yi)), c = Hash(xi, W(yi + 1)), d = Hash(xi + 1, W(yi + 1)); return a + (b - a) * fx + (c + (d - c) * fx - a - (b - a) * fx) * fy; }
float Step(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

// A drop from (x,y), long along the angle, with a tail that thins out behind it. Heights add up softly like liquid does.
void Drop(int ox, int oy, int size, float x, float y, float w, float len, float ang, float high, float tail = 0)
{
    float c = MathF.Cos(ang), s = MathF.Sin(ang); float reach = MathF.Max(len, w) + 3;
    for (int py = Math.Max(0, (int)(y - reach)); py < Math.Min(size, y + reach); py++)
        for (int px = Math.Max(0, (int)(x - reach)); px < Math.Min(size, x + reach); px++)
        {
            float dx = px - x, dy = py - y, u = (dx * c + dy * s) / len, v = (-dx * s + dy * c) / w;
            float narrow = 1 - tail * (0.5f - 0.5f * u); if (narrow < 0.05f) narrow = 0.05f; v /= narrow;
            float d = MathF.Sqrt(u * u + v * v); d += (Noise(px * 0.11f + ox, py * 0.11f + oy) - 0.5f) * 0.22f * MathF.Min(1, w / 9f);
            if (d >= 1) continue;
            float bump = (1 - d * d) * high * MathF.Min(1f, 0.35f + w / 22f); int i = (oy + py) * S + ox + px;
            h[i] = h[i] + bump * (1 - 0.45f * h[i]);
        }
}
void Splat(int ox, int oy, int size, int lobes, int fingers, int specks, float body, float lean)
{
    float m = size / 2f, k = size / 512f;
    for (int i = 0; i < lobes; i++) { float a = R(0, 6.283f), d = R(0, body * 0.75f) * m; Drop(ox, oy, size, m + MathF.Cos(a) * d, m + MathF.Sin(a) * d, R(0.25f, 0.6f) * body * m, R(0.35f, 0.75f) * body * m, R(0, 6.283f), R(0.35f, 0.75f)); }
    for (int i = 0; i < fingers; i++)
    {
        float a = lean > 0 ? R(-lean, lean) : R(0, 6.283f), start = body * m * R(0.45f, 0.8f), len = R(0.06f, 0.2f) * m, w = R(9f, 20f) * k; // short and fat: thin ones look like spider legs
        float mid = start + len * 0.5f; Drop(ox, oy, size, m + MathF.Cos(a) * mid, m + MathF.Sin(a) * mid, w, MathF.Max(w, len * 0.6f), a, 0.6f, 0.15f);
        float end = start + len * R(1.3f, 2.4f); if (end < m * 0.9f && i % 2 == 0) Drop(ox, oy, size, m + MathF.Cos(a) * end, m + MathF.Sin(a) * end, w * R(0.3f, 0.65f), w * R(0.4f, 0.8f), a, 0.8f);
    }
    for (int i = 0; i < specks; i++)
    {
        float a = lean > 0 ? R(-lean, lean) * 1.1f : R(0, 6.283f), f = MathF.Pow(R(0, 1), 0.7f), d = m * (body * 0.6f + (0.95f - body * 0.6f) * f), w = (0.9f + MathF.Pow(R(0, 1), 5f) * 9f) * k * (1.25f - 0.6f * f) + 0.5f;
        if (d + w * 3 > m * 0.97f) continue; Drop(ox, oy, size, m + MathF.Cos(a) * d, m + MathF.Sin(a) * d, w, w * R(1f, 1.45f), a, 0.75f);
    }
}
void Run(int ox, int oy, float bend)
{
    // Top of the picture is where it starts, the heavy drop hangs at the bottom.
    for (int i = 0; i < 60; i++) { float t = i / 59f; float y = 16 + t * 196, x = 128 + MathF.Sin(t * 5f + bend) * 7f * t; Drop(ox, oy, 256, x, y, 11f + 5f * MathF.Sin(t * 9f + bend) * t + 7f * (1 - t), 9f, 1.57f, 0.22f); }
    Drop(ox, oy, 256, 128 + MathF.Sin(5f + bend) * 7f, 218, 24, 30, 1.57f, 0.9f);
}
// Thick lumps, half clotted.
void Clots(int ox, int oy, int size, int count, float far, float big) { float m = size / 2f; for (int i = 0; i < count; i++) { float a = R(0, 6.283f), d = MathF.Sqrt(R(0, 1)) * far * m, w = R(0.35f, 1f) * big; Drop(ox, oy, size, m + MathF.Cos(a) * d, m + MathF.Sin(a) * d, w, w * R(1f, 2.2f), R(0, 6.283f), 1.1f, R(0f, 0.5f)); } }
Splat(0, 0, 512, 18, 16, 110, 0.58f, 0); Splat(512, 0, 512, 15, 18, 130, 0.48f, 0);
Splat(0, 512, 256, 5, 7, 40, 0.38f, 0); Splat(256, 512, 256, 4, 5, 50, 0.26f, 0); Splat(512, 512, 256, 0, 0, 70, 0.08f, 0); Splat(768, 512, 256, 6, 8, 32, 0.44f, 0);
Run(0, 768, 0.4f); Run(256, 768, 2.6f);
Drop(512, 768, 256, 128, 128, 96, 100, 0.3f, 1f); for (int i = 0; i < 8; i++) { float a = R(0, 6.283f); Drop(512, 768, 256, 128 + MathF.Cos(a) * R(94, 104), 128 + MathF.Sin(a) * R(80, 92), R(12, 26), R(12, 24), a, 0.6f); }
Drop(768, 768, 256, 128, 128, 84, 92, 1.2f, 0.95f); Drop(768, 768, 256, 214, 172, 9, 12, 0.6f, 0.7f); Drop(768, 768, 256, 44, 90, 6, 7, 0.6f, 0.7f);

var col = new byte[S * S * 4]; var nor = new byte[S * S * 4]; var look = new byte[S * S * 4];
for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
{
    int i = y * S + x; float t = h[i], a = Step(0.02f, 0.13f, t);
    // Nearly the same red everywhere: with dark middles and bright rims, a heap of these turns into a leopard skin instead of one pool.
    float thick = Step(0.08f, 0.95f, t), ring = Step(0.02f, 0.10f, t) * (1 - Step(0.10f, 0.24f, t)), mott = Noise(x * 0.035f, y * 0.035f) * 0.6f + Noise(x * 0.12f, y * 0.12f) * 0.4f;
    float dark = (0.70f - 0.10f * thick) * (1 - 0.05f * ring) * (0.90f + 0.18f * mott);
    float cr = 0.52f * dark, cg = 0.02f * dark + 0.006f * (1 - thick), cb = 0.022f * dark + 0.006f;
    float alpha = a * (0.94f + 0.06f * thick);
    float At(int px, int py) => MathF.Sqrt(MathF.Min(1.2f, h[Math.Clamp(py, 0, S - 1) * S + Math.Clamp(px, 0, S - 1)]));
    float gx = (At(x - 1, y) - At(x + 1, y)) * 0.55f, gy = (At(x, y + 1) - At(x, y - 1)) * 0.55f; // green points up in the picture
    float l = MathF.Sqrt(gx * gx + gy * gy + 1); float nx = gx / l, ny = gy / l, nz = 1 / l;
    void Put(byte[] to, float r, float g, float b, float al) { to[i * 4] = (byte)(Math.Clamp(r, 0, 1) * 255 + 0.5f); to[i * 4 + 1] = (byte)(Math.Clamp(g, 0, 1) * 255 + 0.5f); to[i * 4 + 2] = (byte)(Math.Clamp(b, 0, 1) * 255 + 0.5f); to[i * 4 + 3] = (byte)(Math.Clamp(al, 0, 1) * 255 + 0.5f); }
    Put(col, cr, cg, cb, alpha); Put(nor, nx * 0.5f + 0.5f, ny * 0.5f + 0.5f, nz * 0.5f + 0.5f, 1);
    float wall = 0.62f + 0.06f * Noise(x * 0.2f, y * 0.2f), dif = 0.55f + 0.5f * MathF.Max(0, nx * -0.4f + ny * 0.5f + nz * 0.77f), sp = MathF.Pow(MathF.Max(0, nx * -0.25f + ny * 0.42f + nz * 0.87f), 90) * 0.55f;
    Put(look, wall + (cr * dif + sp - wall) * alpha, wall + (cg * dif + sp - wall) * alpha, wall * 0.96f + (cb * dif + sp - wall * 0.96f) * alpha, 1);
}

// The wound: R metal, G shade, B shine, A how much blood. Across: middle to edge. Down: around, twice.
const int W = 256; var wound = new byte[W * W * 4];
for (int y = 0; y < W; y++) for (int x = 0; x < W; x++)
{
    float d = x / (W - 1f), a = y / (float)W;
    float rough = Noise(d * 5f, a * 7f, 7) * 0.6f + Noise(d * 13f + 7, a * 17f, 17) * 0.28f + Noise(d * 36f, a * 40f, 40) * 0.12f, rays = Noise(3.3f, a * 5f, 5) * 0.6f + Noise(9.1f, a * 11f, 11) * 0.4f;
    float e = d + (rough - 0.5f) * 0.30f * Step(0, 0.25f, d) + (rays - 0.5f) * 0.24f * Step(0.05f, 0.4f, d);
    float hole = 1 - Step(0.10f, 0.17f, e), torn = Step(0.10f, 0.17f, e) * (1 - Step(0.24f, 0.34f, e));
    // Clotted, streaky and patchy: an even red looks like plastic.
    float streak = Noise(d * 4f + 3, a * 23f, 23) * 0.55f + Noise(d * 9f + 11, a * 51f, 51) * 0.45f, clot = Step(0.52f, 0.74f, Noise(d * 17f + 5, a * 26f, 26) * 0.65f + rough * 0.35f);
    float shade = 0.80f - 0.77f * hole - torn * (0.30f + 0.40f * rough) - 0.42f * streak * Step(0.2f, 0.4f, e) - 0.30f * clot;
    float ragged = e + (streak - 0.5f) * 0.20f + (rough - 0.5f) * 0.25f;
    float amount = 0.98f * (1 - Step(0.60f, 0.80f, ragged)); amount *= 1 - Step(0.9f, 0.985f, d);
    float shine = 0.80f - 0.45f * hole - 0.35f * streak * Step(0.2f, 0.4f, e) + 0.12f * clot - 0.4f * Step(0.55f, 0.85f, e);
    int i = (y * W + x) * 4; wound[i] = 0; wound[i + 1] = (byte)(Math.Clamp(shade, 0.03f, 1) * 255); wound[i + 2] = (byte)(Math.Clamp(shine, 0, 1) * 255); wound[i + 3] = (byte)(Math.Clamp(amount, 0, 1) * 255);
}
// How three ovals look on cloth, the way the game's material puts them together: a hole, the blood soaked around it, and a run.
const int P = 512; var prev = new byte[P * P * 4];
for (int y = 0; y < P; y++) for (int x = 0; x < P; x++)
{
    var ovals = new (float cx, float cy, float w, float hh, float deep)[] { (150, 170, 62, 66, 0f), (150, 182, 120, 135, 0.42f), (156, 285, 24, 150, 0.45f), (375, 170, 100, 108, 0f), (380, 300, 26, 160, 0.45f) };
    float best = 1, ang = 0; foreach (var o in ovals) { float u = (x - o.cx) / o.w, v = (y - o.cy) / o.hh, dd = MathF.Sqrt(u * u + v * v + o.deep * o.deep); if (dd < best) { best = dd; ang = MathF.Atan2(u, v) / MathF.PI; } }
    int rx = Math.Min(W - 1, (int)(best * W)), ry = ((int)MathF.Floor(ang * W) % W + W) % W, q = (ry * W + rx) * 4; float al = best > 0.999f ? 0 : wound[q + 3] / 255f, sh = wound[q + 1] / 255f, gl = wound[q + 2] / 255f;
    float cloth = 0.55f + 0.05f * MathF.Sin(x * 1.3f) * MathF.Sin(y * 1.3f), n = Noise(x * 0.06f, y * 0.06f), spec = gl > 0.6f ? Step(0.72f, 0.95f, n) * 0.25f * sh : 0; int i = (y * P + x) * 4;
    prev[i] = (byte)(Math.Clamp(cloth + (0.40f * sh + spec - cloth) * al, 0, 1) * 255); prev[i + 1] = (byte)(Math.Clamp(cloth * 1.02f + (0.02f * sh + spec - cloth * 1.02f) * al, 0, 1) * 255); prev[i + 2] = (byte)(Math.Clamp(cloth * 1.08f + (0.02f * sh + spec - cloth * 1.08f) * al, 0, 1) * 255); prev[i + 3] = 255;
}
Png(Path.Combine(args[0], "blood.png"), col, S); Png(Path.Combine(args[0], "blood_n.png"), nor, S); Png(Path.Combine(args[0], "wound.png"), wound, W); Png(Path.Combine(args[1], "look_blood.png"), look, S); Png(Path.Combine(args[1], "look_wound.png"), prev, P);

// The pool: an uneven outline, thin at the rim, thick and clotted inside, with drips around it. The surface is never quite flat, or it mirrors like a sheet of plastic.
h = new float[S * S]; rnd = new Random(1213);
float Many(float px, float py) => Noise(px, py) * 0.5f + Noise(px * 2.1f + 9, py * 2.1f + 4) * 0.26f + Noise(px * 4.3f + 1, py * 4.3f + 7) * 0.15f + Noise(px * 9f + 3, py * 9f + 2) * 0.09f;
var pool = new float[S * S];
for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
{
    float u = x / 512f - 1, v = y / 512f - 1, bx = u + (Many(u * 2.4f + 20, v * 2.4f + 20) - 0.5f) * 0.42f, by = v + (Many(u * 2.4f + 50, v * 2.4f + 35) - 0.5f) * 0.42f;
    pool[y * S + x] = 0.64f + (Many(u * 3.1f + 70, v * 3.1f + 12) - 0.5f) * 0.62f - MathF.Sqrt(bx * bx + by * by);
}
for (int i = 0; i < 170; i++) { float a = R(0, 6.283f), d = R(0.42f, 0.95f) * 512, w = 1.5f + MathF.Pow(R(0, 1), 4f) * 17f; if (d + w * 2.5f > 500) continue; Drop(0, 0, S, 512 + MathF.Cos(a) * d, 512 + MathF.Sin(a) * d, w, w * R(1f, 1.9f), a, 0.8f); }
var lumps = h; h = new float[S * S];
for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) h[y * S + x] = Step(0.60f, 0.76f, Many(x * 0.021f + 2.5f * Noise(x * 0.008f, y * 0.008f) + 40, y * 0.021f + 61)) * (0.7f + 0.6f * Noise(x * 0.09f, y * 0.09f));
var surface = new float[S * S];
for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
{
    int i = y * S + x; float f = pool[i], inside = Step(0f, 0.09f, f), wave = Many(x * 0.011f + 5, y * 0.011f + 8);
    surface[i] = MathF.Max(inside * (0.62f + 0.55f * wave) + h[i] * inside * 0.35f, lumps[i] * 0.55f);
}
var pc = new byte[S * S * 4]; var pn = new byte[S * S * 4]; var pl = new byte[S * S * 4];
for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
{
    int i = y * S + x; float f = pool[i], t = surface[i], a = MathF.Max(Step(0f, 0.018f, f), Step(0.02f, 0.10f, lumps[i]));
    float thick = Step(0.05f, 0.9f, t), clot = Step(0.25f, 0.7f, h[i]) * Step(0f, 0.09f, f), swirl = Many(x * 0.006f + Many(x * 0.01f, y * 0.01f) * 2.2f, y * 0.014f + 31), dark = (0.80f - 0.16f * thick) * (1 - 0.22f * clot) * (0.74f + 0.42f * swirl);
    float cr = 0.52f * dark, cg = 0.020f * dark, cb = 0.018f * dark + 0.003f, alpha = a * (0.88f + 0.12f * thick);
    float At(int px, int py) => surface[Math.Clamp(py, 0, S - 1) * S + Math.Clamp(px, 0, S - 1)];
    float gx = (At(x - 1, y) - At(x + 1, y)) * 2f, gy = (At(x, y + 1) - At(x, y - 1)) * 2f, l = MathF.Sqrt(gx * gx + gy * gy + 1), nx = gx / l, ny = gy / l, nz = 1 / l;
    void Put(byte[] to, float r, float g, float b, float al) { to[i * 4] = (byte)(Math.Clamp(r, 0, 1) * 255 + 0.5f); to[i * 4 + 1] = (byte)(Math.Clamp(g, 0, 1) * 255 + 0.5f); to[i * 4 + 2] = (byte)(Math.Clamp(b, 0, 1) * 255 + 0.5f); to[i * 4 + 3] = (byte)(Math.Clamp(al, 0, 1) * 255 + 0.5f); }
    Put(pc, cr, cg, cb, alpha); Put(pn, nx * 0.5f + 0.5f, ny * 0.5f + 0.5f, nz * 0.5f + 0.5f, 1);
    float floor = 0.33f + 0.05f * Noise(x * 0.2f, y * 0.2f), dif = 0.6f + 0.5f * MathF.Max(0, nx * -0.4f + ny * 0.5f + nz * 0.77f), sp = MathF.Pow(MathF.Max(0, nx * -0.25f + ny * 0.42f + nz * 0.87f), 90) * 0.55f + 0.03f;
    Put(pl, floor + (cr * dif + sp - floor) * alpha, floor * 1.04f + (cg * dif + sp - floor * 1.04f) * alpha, floor + (cb * dif + sp - floor) * alpha, 1);
}
Png(Path.Combine(args[0], "pool.png"), pc, S); Png(Path.Combine(args[0], "pool_n.png"), pn, S); Png(Path.Combine(args[1], "look_pool.png"), pl, S);

// A heap of them on top of each other, as after a dozen shots.
const int Q = 1000; var seen = new byte[Q * Q * 4]; var cc = new float[Q * Q * 3]; var nn = new float[Q * Q * 2];
for (int i = 0; i < Q * Q; i++) { float fl = 0.10f + 0.03f * Noise(i % Q * 0.2f, i / Q * 0.2f); cc[i * 3] = cc[i * 3 + 1] = cc[i * 3 + 2] = fl; }
float Lin(byte b) => MathF.Pow(b / 255f, 2.2f);
void Lay(byte[] c, byte[] n, int ox, int oy, int size, float px, float py, float half, float turn)
{
    float co = MathF.Cos(turn), si = MathF.Sin(turn);
    for (int y = Math.Max(0, (int)(py - half * 1.42f)); y < Math.Min(Q, py + half * 1.42f); y++) for (int x = Math.Max(0, (int)(px - half * 1.42f)); x < Math.Min(Q, px + half * 1.42f); x++)
    {
        float dx = (x - px) / half, dy = (y - py) / half, u = dx * co + dy * si, v = -dx * si + dy * co; if (MathF.Abs(u) >= 1 || MathF.Abs(v) >= 1) continue;
        int k = ((oy + (int)((v + 1) * 0.5f * size)) * S + ox + (int)((u + 1) * 0.5f * size)) * 4, i = y * Q + x; float a = c[k + 3] / 255f;
        cc[i * 3] += (Lin(c[k]) * 0.95f - cc[i * 3]) * a; cc[i * 3 + 1] += (Lin(c[k + 1]) - cc[i * 3 + 1]) * a; cc[i * 3 + 2] += (Lin(c[k + 2]) - cc[i * 3 + 2]) * a;
        nn[i * 2] += (n[k] / 127.5f - 1 - nn[i * 2]) * a; nn[i * 2 + 1] += (n[k + 1] / 127.5f - 1 - nn[i * 2 + 1]) * a;
    }
}
Lay(pc, pn, 0, 0, S, 620, 520, 420, 1f); Lay(pc, pn, 0, 0, S, 400, 700, 220, 3f);
for (int i = 0; i < 12; i++) { float x = R(280, 460), y = R(320, 520); Lay(col, nor, rnd.Next(2) * 512, 0, 512, x, y, R(110, 200), R(0, 6.28f)); for (int k = 0; k < 2; k++) Lay(col, nor, rnd.Next(4) * 256, 512, 256, x + R(-150, 150), y + R(-150, 150), R(40, 90), R(0, 6.28f)); }
for (int i = 0; i < 260; i++) { float a = R(0, 6.28f), d = R(0, 1) * 330; Lay(col, nor, 512 + rnd.Next(2) * 256, 768, 256, 420 + MathF.Cos(a) * d, 460 + MathF.Sin(a) * d, 5 + MathF.Pow(R(0, 1), 3f) * 34, R(0, 6.28f)); }
for (int i = 0; i < Q * Q; i++)
{
    float nx = nn[i * 2], ny = nn[i * 2 + 1], nz = MathF.Sqrt(MathF.Max(0.05f, 1 - nx * nx - ny * ny)), sp = MathF.Pow(MathF.Max(0, nx * -0.25f + ny * 0.42f + nz * 0.87f), 90) * 0.4f * (cc[i * 3 + 1] < 0.05f ? 1 : 0), dif = 0.6f + 0.5f * MathF.Max(0, nx * -0.4f + ny * 0.5f + nz * 0.77f);
    for (int k = 0; k < 3; k++) seen[i * 4 + k] = (byte)(Math.Clamp(MathF.Pow(cc[i * 3 + k] * dif + sp + 0.006f, 1 / 2.2f), 0, 1) * 255); seen[i * 4 + 3] = 255;
}
Png(Path.Combine(args[1], "look_heap.png"), seen, Q);

static void Png(string file, byte[] rgba, int size)
{
    using var f = File.Create(file); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
    var table = new uint[256]; for (uint n = 0; n < 256; n++) { uint c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; table[n] = c; }
    byte[] Big(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
    void Chunk(string type, byte[] data) { var all = new byte[4 + data.Length]; for (int i = 0; i < 4; i++) all[i] = (byte)type[i]; data.CopyTo(all, 4); uint c = 0xFFFFFFFF; foreach (var b in all) c = table[(c ^ b) & 255] ^ (c >> 8); f.Write(Big((uint)data.Length)); f.Write(all); f.Write(Big(c ^ 0xFFFFFFFF)); }
    var head = new List<byte>(); head.AddRange(Big((uint)size)); head.AddRange(Big((uint)size)); head.AddRange(new byte[] { 8, 6, 0, 0, 0 }); Chunk("IHDR", head.ToArray());
    using var ms = new MemoryStream(); using (var z = new ZLibStream(ms, CompressionLevel.SmallestSize, true)) for (int y = 0; y < size; y++) { z.WriteByte(1); for (int x = 0; x < size * 4; x++) z.WriteByte((byte)(rgba[y * size * 4 + x] - (x >= 4 ? rgba[y * size * 4 + x - 4] : 0))); }
    Chunk("IDAT", ms.ToArray()); Chunk("IEND", Array.Empty<byte>());
}
