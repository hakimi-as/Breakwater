// D1 Night Swell

float d1_sea(vec2 x, float a)
{
    x *= 1.32;

    vec2 warp = sin(vec2(
        dot(x, vec2(1.12, 0.54)) + a,
        dot(x, vec2(-0.65, 1.01)) - a + 1.6
    ));

    x.y += dot(warp, vec2(0.23, 0.165));

    vec4 phase =
        x.x * vec4(-0.86, 0.63, -1.73, 1.42) +
        x.y * vec4(3.05, 4.37, 6.82, 8.31) +
        vec4(a + 1.7, -a + 0.4, 2.0 * a + 0.8, a + 2.4);

    vec4 swell = sin(phase);

    swell += 0.24 * (swell * swell - 0.5);

    vec3 ripple = sin(
        x.x * vec3(-3.54, 2.48, -8.74) +
        x.y * vec3(12.5, 16.8, 33.3) +
        vec3(2.0 * a, -2.0 * a + 2.8, 3.0 * a + 0.6)
    );

    return 0.80 * dot(swell, vec4(0.119, 0.064, 0.027, 0.012))
         + dot(ripple, vec3(0.006, 0.0034, 0.0023));
}

vec3 scene(vec2 uv, vec2 p, float t)
{
    float a = TAU * mod(t, 24.0) / 24.0;
    a += 0.11 * sin(a + 0.7);

    vec3 base = vec3(0.005, 0.006, 0.0075);

    vec3 rd = normalize(vec3(
        p.x,
        p.y * 0.964 - 0.55,
        1.978 + p.y * 0.267
    ));

    float k = max(0.04, -rd.y / rd.z);
    vec2 dir = vec2(rd.x / rd.z, 1.0);

    float sky = exp(
        -6.0 * (p.y - 0.43) * (p.y - 0.43)
        -0.68 * (p.x - 0.28) * (p.x - 0.28)
    );

    vec3 air = vec3(0.009, 0.024, 0.038) * sky;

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

    vec2 x = dir * z;

    // Distance-dependent normal footprint.
    float e = 0.002 + 0.00055 * z * z;
    vec2 b = vec2(e, 0.0);

    vec2 gradient = vec2(
        d1_sea(x + b, a) - d1_sea(x - b, a),
        d1_sea(x + b.yx, a) - d1_sea(x - b.yx, a)
    ) / (2.0 * e);

    vec3 N = normalize(vec3(-gradient.x, 1.0, -gradient.y));
    vec3 R = reflect(rd, N);

    float nv = clamp(dot(N, -rd), 0.0, 1.0);
    float F = 0.025 + 0.975 * pow(1.0 - nv, 5.0);

    float h = 1.2 - k * z;
    float crest = smoothstep(-0.15, 0.16, h);

    vec3 L = normalize(vec3(-0.24, 0.36, 1.0));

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

    vec3 U = normalize(vec3(L.z, 0.0, -L.x));

    vec2 st = vec2(
        dot(R, U),
        dot(R, cross(L, U))
    ) / denominator;

    vec2 rect = abs(st) - vec2(0.38, 0.105);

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

    vec3 col = vec3(0.002, 0.004, 0.007);

    col += vec3(0.008, 0.036, 0.054)
         * crest * (0.25 + 0.75 * nl);

    col += vec3(0.014, 0.052, 0.083)
         * max(0.0, R.y)
         * (0.3 + 0.7 * crest);

    col += (
        vec3(0.068, 0.18, 0.25) * glow +
        vec3(0.48, 0.80, 0.95) * softbox
    ) * (0.14 + 0.86 * F)
      * (0.22 + 0.78 * visibility)
      * (0.2 + 0.8 * path)
      * (1.0 - 0.92 * compression);

    col = mix(col, air, smoothstep(3.4, 13.0, z));

    float dock = exp(
        -2.8 * p.x * p.x
        -32.0 * (p.y + 1.0) * (p.y + 1.0)
    );

    return base + col * edge * (1.0 - 0.74 * dock);
}
