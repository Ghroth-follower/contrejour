// Ported from lilToon (lilVoronoi, lilCalcGlitter), Copyright (c) 2020-2024 lilxyzw, MIT License. See THIRD_PARTY_NOTICES.md
// Changed: integer hash replaced, parameters split up.
struct CJGlitterCell
{
    float3 id;      // random value of the nearest particle
    float2 offset;  // from the particle center
    float dist;     // squared distance
};

float3 CJHash(int2 cell)
{
    uint3 v = uint3(asuint(cell.x), asuint(cell.y), 2654435769u);
    v = v * 1664525u + 1013904223u;
    v.x += v.y * v.z;
    v.y += v.z * v.x;
    v.z += v.x * v.y;
    v = v ^ (v >> 16);
    v.x += v.y * v.z;
    v.y += v.z * v.x;
    v.z += v.x * v.y;
    return float3(v) * (1.0 / 4294967296.0);
}

CJGlitterCell CJFindGlitter(float2 pos, float sizeRandom)
{
    CJGlitterCell cell;
    cell.id = 0;
    cell.offset = 0;
    cell.dist = 1000;
    float2 origin = floor(pos);
    [unroll]
    for (int i = 0; i < 4; i++)
    {
        int2 corner = int2(i % 2, i / 2);
        float3 id = CJHash(int2(origin) + corner);
        float2 offset = pos - origin - corner + 0.5 - id.xy;
        float dist = dot(offset, offset);
        dist = lerp(dist, dist / max(id.z, 0.001), sizeRandom);
        if (dist < cell.dist)
        {
            cell.id = id;
            cell.offset = offset;
            cell.dist = dist;
        }
    }
    return cell;
}

// Merges cells in the distance so that glitter does not turn into noise
float2 CJGlitterPosition(float2 uv, float2 tiling)
{
    float2 pos = uv * tiling;
    float2 dd = fwidth(pos);
    float rnd = frac(sin(dot(floor(pos / floor(dd + 3.0)), float2(12.9898,78.233))) * 46203.4357) + 0.5;
    float2 merge = floor(dd + rnd * 0.5);
    return pos / max(1.0, merge) + tiling * merge;
}

float CJTwinkle(CJGlitterCell cell, float3 viewDirection, float size, float speed, float sensitivity, float contrast, float postContrast)
{
    float3 facet = abs(frac(cell.id * 14.274 + SCTime_Div20() * speed) * 2.0 - 1.0);
    facet = normalize(facet * 2.0 - 1.0);
    float twinkle = dot(facet, viewDirection);
    twinkle = abs(frac(twinkle * sensitivity + sensitivity) - 0.5) * 4.0 - 1.0;
    twinkle = saturate(1.0 - (twinkle * contrast + contrast));
    twinkle = pow(max(twinkle, 0.000001), max(postContrast, 0.001));
    return twinkle * saturate((size - cell.dist) / max(fwidth(cell.dist), 0.00001));
}

float4 CJGlitterShape(Texture2D tex, CJGlitterCell cell, float2 pos, float size, float sizeRandom, float2 atlas, float scale, bool rotate)
{
    atlas = max(atlas, 1.0);
    size = max(size, 0.001);
    float randomScale = lerp(1.0, 1.0 / sqrt(max(cell.id.z, 0.001)), sizeRandom);
    float uvScale = scale * randomScale / size;
    float2 uv = cell.offset * uvScale;
    if (rotate)
    {
        float si, co;
        sincos(cell.id.z * 785.238, si, co);
        uv = float2(uv.x * co - uv.y * si, uv.x * si + uv.y * co);
    }
    uv += 0.5;
    bool inside = uv.x == saturate(uv.x) && uv.y == saturate(uv.y);
    uv = (uv + floor(cell.id.xy * atlas)) / atlas;
    float2 dx = ddx(pos) * uvScale / atlas;
    float2 dy = ddy(pos) * uvScale / atlas;
    float4 shape = tex.SampleGrad(sampler_linear_clamp, uv, dx, dy);
    shape.a = inside ? shape.a : 0;
    return shape;
}
