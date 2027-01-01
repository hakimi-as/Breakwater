// D1 Night Swell

float d1_sea(float2 x, float a)
{
    x *= 1.32;

    float2 warp = sin(float2(
        dot(x, float2(1.12, 0.54)) + a,
        dot(x, float2(-0.65, 1.01)) - a + 1.6
    ));

    x.y += dot(warp, float2(0.23, 0.165));

    float4 phase =
        x.x * float4(-0.86, 0.63, -1.73, 1.42) +
        x.y * float4(3.05, 4.37, 6.82, 8.31) +
        float4(a + 1.7, -a + 0.4, 2.0 * a + 0.8, a + 2.4);

    float4 swell = sin(phase);

    swell += 0.24 * (swell * swell - 0.5);

    float3 ripple = sin(
        x.x * float3(-3.54, 2.48, -8.74) +
        x.y * float3(12.5, 16.8, 33.3) +
        float3(2.0 * a, -2.0 * a + 2.8, 3.0 * a + 0.6)
    );

    return 0.80 * dot(swell, float4(0.119, 0.064, 0.027, 0.012))
         + dot(ripple, float3(0.006, 0.0034, 0.0023));
}

float3 scene(float2 uv, float2 p, float t)
{
    float a = TAU * wrap(t, 24.0) / 24.0;
    a += 0.11 * sin(a + 0.7);

    float3 base = float3(0.005, 0.006, 0.0075);

    float3 rd = normalize(float3(
        p.x,
        p.y * 0.964 - 0.55,
        1.978 + p.y * 0.267
    ));

    float k = max(0.04, -rd.y / rd.z);
    float2 dir = float2(rd.x / rd.z, 1.0);

    float sky = exp(
        -6.0 * (p.y - 0.43) * (p.y - 0.43)
        -0.68 * (p.x - 0.28) * (p.x - 0.28)
    );

    float3 air = float3(0.009, 0.024, 0.038) * sky;

    float edge = 0.12 + 0.88 * smoothstep(0.035, 0.51, uv.x);

    float z = 0.90 / k;
    float lo = z;

    if (z >= 13.0)
        return base + air * edge;

    // Heightfield intersection from a camera 1.2 units above water.
    for (int i = 0; i < 60; ++i)
    {
        if (z >= 14.0)
            break;

        float gap = 1.2 - k * z - d1_sea(dir * z, a);

        if (gap <= 0.0)
            break;

        lo = z;
        z += max(0.006, 0.93 * gap / (k + 1.3));
    }

    for (int i = 0; i < 3; ++i)
    {
        float mid = 0.5 * (lo + z);

        if (1.2 - k * mid > d1_sea(dir * mid, a))
            lo = mid;
        else
            z = mid;
    }

    float2 x = dir * z;

    // Distance-dependent normal footprint.
    float e = 0.002 + 0.00055 * z * z;
    float2 b = float2(e, 0.0);

    float2 gradient = float2(
        d1_sea(x + b, a) - d1_sea(x - b, a),
        d1_sea(x + b.yx, a) - d1_sea(x - b.yx, a)
    ) / (2.0 * e);

    float3 N = normalize(float3(-gradient.x, 1.0, -gradient.y));
    float3 R = reflect(rd, N);

    float nv = clamp(dot(N, -rd), 0.0, 1.0);
    float F = 0.025 + 0.975 * pow(1.0 - nv, 5.0);

    float h = 1.2 - k * z;
    float crest = smoothstep(-0.15, 0.16, h);

    float3 L = normalize(float3(-0.24, 0.36, 1.0));

    // Neighbouring swells occlude the low studio light.
    float visibility = 1.0;

    for (int j = 1; j <= 7; ++j)
    {
        float d = 0.055 * float(j * j);

        float clearance =
            (h - d1_sea(x + d * L.xz, a)) / d + L.y;

        visibility = min(
            visibility,
            smoothstep(-0.21, 0.22, clearance)
        );
    }

    // Project the reflection onto a rectangular sky light.
    float denominator = max(0.15, dot(R, L));

    float3 U = normalize(float3(L.z, 0.0, -L.x));

    float2 st = float2(
        dot(R, U),
        dot(R, cross(L, U))
    ) / denominator;

    float2 rect = abs(st) - float2(0.38, 0.105);

    float roughness = smoothstep(3.0, 11.0, z);
    float compression = 1.0 - smoothstep(0.027, 0.14, nv);

    roughness += 0.52 * compression;

    float softbox = 1.0 - smoothstep(
        -0.045 - 0.14 * roughness,
         0.135 + 0.15 * roughness,
         max(rect.x, rect.y)
    );

    float glow = exp(
        -3.5 * st.x * st.x
        -7.0 * st.y * st.y
    );

    float path = exp(
        -1.05 * (p.x - 0.21) * (p.x - 0.21)
    );

    float nl = max(dot(N, L), 0.0);

    float3 col = float3(0.002, 0.004, 0.007);

    col += float3(0.008, 0.036, 0.054)
         * crest * (0.25 + 0.75 * nl);

    col += float3(0.014, 0.052, 0.083)
         * max(0.0, R.y)
         * (0.3 + 0.7 * crest);

    col += (
        float3(0.068, 0.18, 0.25) * glow +
        float3(0.48, 0.80, 0.95) * softbox
    ) * (0.14 + 0.86 * F)
      * (0.22 + 0.78 * visibility)
      * (0.2 + 0.8 * path)
      * (1.0 - 0.92 * compression);

    col = lerp(col, air, smoothstep(3.4, 13.0, z));

    float dock = exp(
        -2.8 * p.x * p.x
        -32.0 * (p.y + 1.0) * (p.y + 1.0)
    );

    return base + col * edge * (1.0 - 0.74 * dock);
}
