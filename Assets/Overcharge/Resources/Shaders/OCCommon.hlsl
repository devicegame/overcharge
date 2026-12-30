#ifndef OC_COMMON_INCLUDED
#define OC_COMMON_INCLUDED
// Shared look of Project: Overcharge. This file only uses the subset of HLSL that is easy to read and port.
// Globals are written every frame by Atmosphere.cs.

float4 _OCSun;      // xyz: direction to the sun, w: intensity
float4 _OCSunCol;   // rgb
float4 _OCFog;      // x: density, y: height falloff, z: start, w: max opacity
float4 _OCMood;     // x: karma -1..1, y: storm 0..1 (blackout / overcharge weather), z: time, w: lightning flash
float4 _OCPowerA;   // power of districts 0-3, 0..1
float4 _OCPowerB;   // power of districts 4-7

float OCHash1(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float3 OCHash3(float2 p) { return float3(OCHash1(p), OCHash1(p + 17.17), OCHash1(p + 41.7)); }
float OCNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(OCHash1(i), OCHash1(i + float2(1, 0)), f.x), lerp(OCHash1(i + float2(0, 1)), OCHash1(i + float2(1, 1)), f.x), f.y);
}
float OCFbm(float2 p) { return OCNoise(p) * 0.52 + OCNoise(p * 2.03 + 11.3) * 0.27 + OCNoise(p * 4.1 + 5.1) * 0.14 + OCNoise(p * 8.3 + 1.7) * 0.07; }

float OCPower(float district)
{
    float d = floor(district + 0.5);
    float4 m = 1.0 - saturate(abs(float4(0, 1, 2, 3) - fmod(d, 4.0)));
    return d < 3.5 ? dot(_OCPowerA, m) : dot(_OCPowerB, m);
}

// Clear sky colour in direction d, without clouds and without the sun disc.
float3 OCSkyBase(float3 d)
{
    float y = max(d.y, 0.0);
    float2 h = normalize(d.xz + 0.0001), s2 = normalize(_OCSun.xz);
    float s = saturate(dot(h, s2) * 0.5 + 0.5);
    float s3 = s * s * s;
    float3 zen = float3(0.075, 0.165, 0.36);
    float3 mid = lerp(float3(0.27, 0.34, 0.53), float3(0.72, 0.41, 0.27), s * s);
    float3 hor = lerp(float3(0.54, 0.42, 0.48), float3(1.38, 0.60, 0.20), s3);
    float3 c = lerp(hor, mid, smoothstep(0.0, 0.20, y));
    c = lerp(c, zen, smoothstep(0.06, 0.78, y));
    float m = saturate(dot(d, _OCSun.xyz));
    float m8 = m * m; m8 *= m8; m8 *= m8;
    float m64 = m8 * m8; m64 *= m64; m64 *= m64;
    c += _OCSunCol.rgb * (m8 * 0.07 + m64 * 0.20);
    // karma shifts the evening: rescuer = cleaner and bluer, destroyer = blood red
    float k = _OCMood.x;
    c *= lerp(float3(1, 1, 1), float3(1.16, 0.74, 0.66), saturate(-k));
    c *= lerp(float3(1, 1, 1), float3(0.94, 1.02, 1.10), saturate(k));
    float g = dot(c, float3(0.3, 0.55, 0.15));
    c = lerp(c, float3(0.40, 0.47, 0.62) * g * 0.72, _OCMood.y * 0.85);
    return c;
}

float3 OCSky(float3 d, float disc)
{
    float3 c = OCSkyBase(d);
    float m = saturate(dot(d, _OCSun.xyz));
    float sunVis = 1.0 - _OCMood.y * 0.9;
    if (d.y > 0.004)
    {
        // two cloud decks: high streaky cirrus and lower lit banks
        float2 u = d.xz / (d.y + 0.16);
        float t = _OCMood.z * 0.0045;
        float hi = OCFbm(u * float2(0.9, 2.6) + float2(t, t * 0.4));
        float lo = OCFbm(u * 0.72 + float2(-t * 1.6, t));
        float lo2 = OCFbm(u * 0.72 + float2(-t * 1.6, t) + normalize(_OCSun.xz) * 0.16);
        float cover = lerp(0.52, 0.30, _OCMood.y);
        float a1 = smoothstep(0.50, 0.86, hi) * 0.62 * smoothstep(0.02, 0.2, d.y);
        float a2 = smoothstep(cover, cover + 0.26, lo) * smoothstep(0.004, 0.09, d.y) * 0.92;
        float lit = saturate((lo - lo2) * 3.2 + 0.42);
        float3 warm = lerp(float3(0.98, 0.58, 0.45), float3(2.1, 0.92, 0.36), m * m);
        float3 cold = lerp(float3(0.30, 0.31, 0.44), float3(0.62, 0.36, 0.33), m);
        float3 cl = lerp(cold, warm, lit * lit);
        cl *= lerp(1.0, 0.34, _OCMood.y);
        cl = lerp(cl, float3(0.33, 0.36, 0.44) * lit * 0.6, _OCMood.y * 0.8);
        cl += _OCMood.w * float3(1.4, 1.7, 2.6) * saturate(lo * 1.6 - 0.3);
        c = lerp(c, warm * 0.85 + c * 0.25, a1 * (1.0 - _OCMood.y));
        c = lerp(c, cl, a2);
        sunVis *= 1.0 - a2 * 0.82;
    }
    float sd = smoothstep(0.99972, 0.99986, m);
    float m512 = pow(m, 700.0);
    c += _OCSunCol.rgb * (sd * 34.0 * disc + m512 * 2.2) * sunVis;
    return c;
}

// Aerial perspective: everything far away melts into the sky colour behind it.
float3 OCFogApply(float3 col, float3 posWS, float3 camWS)
{
    float3 v = posWS - camWS; float dist = length(v); float3 d = v / max(dist, 0.001);
    float h0 = max(camWS.y, 0.0), h1 = max(posWS.y, 0.0);
    float hf = exp(-min(h0, h1) * _OCFog.y) * 0.65 + exp(-max(h0, h1) * _OCFog.y) * 0.35;
    float a = (1.0 - exp(-max(dist - _OCFog.z, 0.0) * _OCFog.x * hf)) * _OCFog.w;
    float3 fd = normalize(float3(d.x, max(d.y, 0.0) * 0.6 + 0.035, d.z));
    float3 fc = OCSkyBase(fd) * 0.92 + _OCMood.w * float3(0.10, 0.13, 0.2);
    return lerp(col, fc, saturate(a));
}

// ---------------------------------------------------------------- windows
float3 OCSafe(float3 d) { return float3(abs(d.x) < 0.0001 ? 0.0001 : d.x, abs(d.y) < 0.0001 ? 0.0001 : d.y, abs(d.z) < 0.0001 ? 0.0001 : d.z); }
struct OCWin { float3 albedo; float3 emission; float gloss; float metal; float glass; float3 nrm; };

float3 OCFrameColor(float k)
{
    if (k < 0.5) return float3(0.86, 0.84, 0.80);
    if (k < 1.5) return float3(0.07, 0.23, 0.46);
    if (k < 2.5) return float3(0.08, 0.36, 0.44);
    if (k < 3.5) return float3(0.26, 0.14, 0.075);
    return float3(0.10, 0.11, 0.12);
}

// uv: 0..1 in the opening, size in metres, code: frame colour * 4 + kind, v: view direction in opening space (x right, y up, z into the wall)
OCWin OCWindow(float2 uv, float2 size, float frame, float kind, float seed, float power, float3 v, float3 wall)
{
    OCWin o; float2 p = uv * size; float recess = kind > 3.5 ? 0.07 : 0.17;
    o.nrm = float3(0, 0, 0); o.metal = 0.0; o.glass = 0.0; o.emission = float3(0, 0, 0); o.gloss = 0.3;
    float vz = max(v.z, 0.05);
    float2 q = p + v.xy / vz * recess; // where the ray meets the glass plane
    float2 over = max(-q, q - size);
    if (max(over.x, over.y) > 0.0)
    {   // the reveal: plaster sides of the opening
        float2 e = max(over, 0.0);
        float shade = e.y > e.x ? (q.y > 0.0 ? 0.42 : 0.95) : 0.66;
        o.albedo = wall * shade; o.gloss = 0.12;
        o.nrm = e.y > e.x ? float3(0, q.y > 0.0 ? -1.0 : 1.0, 0) : float3(q.x > 0.0 ? -1.0 : 1.0, 0, 0);
        return o;
    }
    float3 fc = OCFrameColor(frame);
    float fw = kind > 2.5 ? 0.055 : 0.062;
    float nx = max(1.0, floor(size.x / (kind > 2.5 ? 1.25 : 0.62) + 0.35)), ny = kind > 2.5 ? 1.0 : max(1.0, floor(size.y / 0.85 + 0.2));
    if (kind > 4.5) { nx = max(2.0, floor(size.x / 0.9)); ny = 2.0; }
    float2 cell = q / size * float2(nx, ny), f = frac(cell), cs = size / float2(nx, ny);
    float2 edge = min(f, 1.0 - f) * cs;
    float bar = min(edge.x, edge.y), outer = min(min(q.x, size.x - q.x), min(q.y, size.y - q.y));
    bool isFrame = outer < fw || bar < (kind > 2.5 ? 0.02 : 0.017);
    if (kind > 3.5 && kind < 4.5)
    {   // rolled-down shutter
        float s = abs(frac(q.y * 9.0) - 0.5) * 2.0; o.albedo = lerp(float3(0.36, 0.38, 0.39), float3(0.50, 0.44, 0.36), seed) * (0.55 + 0.45 * s); o.metal = 0.45; o.gloss = 0.42; o.nrm = float3(0, (frac(q.y * 9.0) - 0.5) * 0.7, 0); return o;
    }
    if (isFrame) { o.albedo = fc * (outer < fw ? 1.0 : 0.85); o.gloss = 0.38; return o; }
    // room behind the glass (interior mapping of one box)
    float depth = kind > 2.5 ? 4.2 : 3.2; float2 rs = float2(max(size.x, 2.4), max(size.y + 0.9, 2.6)); float2 rp = q - (size - rs) * 0.5;
    float3 dir = float3(v.x, v.y, vz); float3 tm = (float3(dir.x > 0.0 ? rs.x : 0.0, dir.y > 0.0 ? rs.y : 0.0, depth) - float3(rp, 0.0)) / OCSafe(dir);
    float t = min(tm.x, min(tm.y, tm.z)); float3 hit = float3(rp, 0.0) + dir * t;
    float3 h3 = OCHash3(float2(seed * 91.7, seed * 37.3 + 3.1));
    float3 wc = lerp(float3(0.72, 0.52, 0.34), float3(0.52, 0.60, 0.56), h3.x); wc = lerp(wc, float3(0.80, 0.70, 0.56), h3.y * 0.6);
    float3 room; float ao = saturate(1.15 - hit.z / depth * 0.55); bool back = t == tm.z, flat = !back && t == tm.y; float2 b = back ? hit.xy / rs : float2(hit.z / depth, hit.y / rs.y);
    if (flat) { room = dir.y > 0.0 ? wc * 1.05 : float3(0.30, 0.19, 0.12) * (0.75 + 0.25 * step(0.5, frac((floor(hit.x * 2.2) + floor(hit.z * 2.2)) * 0.5))); if (dir.y > 0.0 && kind > 2.5) room += 2.2 * smoothstep(0.16, 0.10, length(float2(frac(hit.x * 0.7) - 0.5, frac(hit.z * 0.6) - 0.5))); }
    else
    {
        room = back ? wc : wc * 0.78;
        if (kind > 2.5)
        {   // shelves full of goods on every wall, a dark counter below
            float2 g = float2(b.x * (back ? rs.x : depth) * 5.5, b.y * 5.6); float2 id = floor(g), gf = frac(g); float3 rnd = OCHash3(id + seed * 50.0 + (back ? 0.0 : 31.0)); float h = 0.35 + 0.5 * rnd.x;
            float3 goods = lerp(float3(0.62, 0.30, 0.13), float3(0.72, 0.60, 0.36), rnd.y); goods = lerp(goods, float3(0.16, 0.34, 0.38), step(0.72, rnd.z)); goods = lerp(goods, float3(0.60, 0.13, 0.10), step(0.88, rnd.y));
            float edgeS = smoothstep(0.02, 0.12, gf.x) * smoothstep(0.98, 0.88, gf.x); float3 cellc = gf.y < 0.10 ? wc * 0.62 : (gf.y < 0.10 + h ? goods * (0.45 + 0.55 * edgeS) : wc * 0.20); room = b.y > 0.90 ? wc * 0.9 : cellc; if (b.y < 0.32) room = float3(0.20, 0.11, 0.06) * (0.8 + 0.4 * step(0.93, b.y / 0.32));
        }
        else { float2 pc = abs(b - float2(0.35 + 0.3 * h3.z, 0.62)); if (pc.x < 0.13 && pc.y < 0.10) room = lerp(float3(0.12, 0.16, 0.22), float3(0.5, 0.22, 0.12), h3.y); if (b.y < 0.30) room *= 0.42; }
    }
    float2 lamp = hit.xy - float2(rs.x * (0.35 + 0.3 * h3.x), rs.y * 0.86);
    float lit = step(kind > 2.5 ? 0.18 : 0.46, frac(seed * 7.31 + 0.13)); lit *= smoothstep(frac(seed * 3.7) * 0.75, frac(seed * 3.7) * 0.75 + 0.12, power);
    if (kind > 4.5) lit *= step(0.55, frac(seed * 5.1));
    float flick = power < 0.5 ? 0.75 + 0.25 * step(0.35, OCNoise(float2(_OCMood.z * 9.0, seed * 100.0))) : 1.0;
    float3 lc = lerp(float3(1.0, 0.62, 0.28), float3(1.0, 0.83, 0.60), h3.z); if (frac(seed * 17.0) > 0.93) lc = float3(0.45, 0.68, 1.0);
    float3 em = room * lc * ao * (kind > 2.5 ? 0.55 + 0.75 * saturate(b.y * 1.3) : 0.45 + 1.5 * exp(-dot(lamp, lamp) * 1.3)) * lit * flick;
    // curtains
    float cur = 0.0; if (kind < 1.5 && h3.y > 0.35) { float w = 0.18 + 0.22 * h3.x; float cx = q.x / size.x; float fold = 0.5 + 0.5 * sin(q.x * 42.0 + sin(q.y * 3.0) * 0.6); if (cx < w || cx > 1.0 - w) { cur = 1.0; float3 cc = lerp(float3(0.92, 0.88, 0.80), float3(0.72, 0.32, 0.24), step(0.8, h3.z)); em = cc * lc * (0.35 + 0.35 * fold) * lit * flick * 0.9; room = cc * (0.5 + 0.5 * fold); } }
    o.emission = em * (kind > 2.5 ? 1.5 : 1.35);
    o.albedo = room * (cur > 0.5 ? 0.34 : 0.17) + 0.012;
    float2 wob = (float2(OCNoise(cell * 1.3 + seed * 40.0), OCNoise(cell * 1.3 + seed * 71.0)) - 0.5) * 0.035 + (OCHash3(floor(cell) + seed * 13.0).xy - 0.5) * 0.030;
    o.nrm = float3(wob, 0.0); o.gloss = 0.94; o.glass = 1.0;
    return o;
}

// ---------------------------------------------------------------- water
float3 OCWaterNormal(float2 p, float t, float dist)
{
    float2 g = float2(0, 0); float k = 1.0; float a = 1.0;
    float2 d0 = normalize(float2(0.86, 0.34)), d1 = normalize(float2(0.62, -0.71)), d2 = normalize(float2(0.20, 0.97)), d3 = normalize(float2(-0.52, 0.42));
    float fade = 1.0 / (1.0 + dist * 0.004);
    g += d0 * cos(dot(p, d0) * 0.21 + t * 0.95) * 0.036;
    g += d1 * cos(dot(p, d1) * 0.38 + t * 1.25) * 0.032;
    g += d2 * cos(dot(p, d2) * 0.83 + t * 1.75) * 0.028 * fade;
    g += d3 * cos(dot(p, d3) * 1.45 + t * 2.4) * 0.024 * fade;
    return normalize(float3(-g.x, 1.0, -g.y));
}
#endif
