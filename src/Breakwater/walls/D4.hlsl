// D4 Silk Current

float3 scene(float2 uv, float2 p, float t)
{
    float a = TAU * wrap(t, 24.0) / 24.0;

    a += 0.115 * sin(a - 0.63)
       + 0.035 * sin(2.0 * a + 0.84);

    // The longitudinal axis rises gently towards the upper right.
    float2 A = normalize(float2(1.0, 0.37));
    float2 B = float2(-A.y, A.x);

    float2 q = p - float2(0.43, -0.035);

    float u = dot(A, q);
    float v = dot(B, q);

    float phi = 2.84 * u + 0.45 + 0.30 * sin(a + 0.37);
    float psi = 1.73 * u - a + 1.54;

    float centre = 0.194 * sin(phi) + 0.082 * sin(psi);

    float centreSlope =
        0.55096 * cos(phi) + 0.14186 * cos(psi);

    float b = 2.38 * u + 0.38 + 0.31 * sin(a - 0.75);

    float twist = 1.28 * sin(b);
    float twistSlope = 3.0464 * cos(b);

    float width = 0.46 * (0.10 + 0.90 * cos(twist));

    float widthSlope =
        -0.414 * sin(twist) * twistSlope;

    // Analytic inverse mapping and its continuous gradient.
    float r = (v - centre) / width;

    float2 dr = (
        B - A * (centreSlope + r * widthSlope)
    ) / width;

    float k = 2.17 * u + a;

    float s = r + 0.066 * sin(2.4 * r) * cos(k);

    float2 ds =
        (1.0 + 0.1584 * cos(2.4 * r) * cos(k)) * dr
        - 0.14322 * sin(2.4 * r) * sin(k) * A;

    // Folded three-dimensional supporting surface.
    float z =
        0.27 * cos(phi - 0.41) +
        0.51 * sin(twist) * s +
        0.093 * s * s;

    float2 dz =
        (-0.7668 * sin(phi - 0.41) +
         0.51 * cos(twist) * twistSlope * s) * A +
        (0.51 * sin(twist) + 0.186 * s) * ds;

    float3 N = normalize(float3(-dz, 1.0));

    float2 axis = normalize(float2(ds.y, -ds.x));

    float3 T = normalize(float3(
        axis,
        dot(axis, dz)
    ));

    float3 C = normalize(cross(N, T));

    // Fifty-two individually resolved cylindrical filaments.
    float pitch = 1.0 / (26.0 * length(ds));

    float index = 26.0 * s + 25.5;
    float id = clamp(floor(index + 0.5), 0.0, 51.0);

    float dx = (index - id) * pitch;

    float radius = min(
        0.32 * pitch,
        0.0042 + 0.00032 * sin(id * 2.39996)
    );

    float aa = 0.00146;

    float coverage =
        smoothstep(-aa, aa, abs(dx) + radius) -
        smoothstep(-aa, aa, abs(dx) - radius);

    float edge = (abs(s) - 1.0) / length(ds);

    float envelope = 1.0 - smoothstep(-aa, aa, edge);

    float resolved = smoothstep(0.0034, 0.0065, pitch);

    coverage = lerp(
        envelope * 2.0 * radius / pitch,
        coverage,
        resolved
    );

    float fx = clamp(dx / radius, -0.985, 0.985);

    float3 fibreNormal =
        N * sqrt(1.0 - fx * fx) + C * fx;

    float3 L = normalize(float3(-0.76, 0.91, 0.69));
    float3 H = normalize(L + float3(0.0, 0.0, 1.0));

    float nl = max(dot(N, L), 0.0);

    float diffuse = lerp(
        0.63 * nl + 0.16,
        max(dot(fibreNormal, L), 0.0),
        resolved
    );

    float fill = max(
        dot(N, normalize(float3(0.47, 0.16, 0.83))),
        0.0
    );

    // Longitudinal satin reflection and individual fibre glints.
    float tangentLight = dot(T, H);

    float satin = exp(
        -19.0 * tangentLight * tangentLight
    );

    float glint = lerp(
        0.19 * satin,
        pow(max(dot(fibreNormal, H), 0.0), 17.0),
        resolved
    );

    float silver = smoothstep(
        0.08,
        0.97,
        0.14 +
        0.65 * id / 51.0 +
        0.21 * sin(2.25 * u + 0.47 * sin(a)) +
        0.16 * nl
    );

    float3 pigment = lerp(
        float3(0.008, 0.046, 0.035),
        float3(0.112, 0.155, 0.151),
        silver
    );

    float3 sheen = lerp(
        float3(0.057, 0.175, 0.139),
        float3(0.395, 0.461, 0.455),
        silver
    );

    float3 silk =
        pigment * (0.24 + 0.64 * diffuse + 0.17 * fill) +
        sheen * (
            0.34 * satin * (0.35 + 0.65 * nl) +
            0.23 * exp(-63.0 * tangentLight * tangentLight) +
            0.46 * glint +
            0.14 * pow(1.0 - N.z, 4.0)
        );

    float strandVariation =
        0.055 * sin(id * 2.39996 + 0.31) +
        0.035 * cos(id * 0.9127);

    silk *= 0.91 + resolved * strandVariation;

    silk *= 0.70 + 0.30 * smoothstep(
        -0.83,
        0.72,
        dot(fibreNormal, L)
    );

    silk *= 0.43 + 0.57 * smoothstep(-0.37, 0.69, z);

    float haze = exp(
        -0.58 * q.x * q.x
        -1.22 * q.y * q.y
    );

    float3 col = float3(0.009, 0.025, 0.022)
             * haze
             * (1.0 - 0.65 * exp(-max(edge, 0.0) * 9.5));

    col += float3(0.002, 0.0076, 0.0064)
         * envelope
         * exp(-abs(dx) / (0.46 * pitch));

    col += 1.80 * silk * coverage;

    float left = smoothstep(0.12, 0.425, uv.x);

    float top = 1.0 - 0.96 * smoothstep(0.73, 0.94, uv.y);

    float dock = exp(
        -2.95 * p.x * p.x
        -29.0 * (p.y + 0.99) * (p.y + 0.99)
    );

    return float3(0.0065, 0.0085, 0.0098)
         + col * left * top * (1.0 - 0.87 * dock);
}
