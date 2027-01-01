// D5 Ember Tide

float d5_height(float2 q, float a)
{
    float x = q.x;
    float z = q.y;

    float bend =
        0.36 * sin(1.72 * x + 0.43 * z + 0.54 * sin(a)) +
        0.094 * sin(2.43 * x - 1.31 * z - a + 0.73);

    float u = z - 0.31 * x + bend;

    float v = z + 0.04 * x
            + 0.21 * sin(1.14 * x + 1.24 * z + a + 1.2);

    return 0.100 * sin(3.10 * u + a)
         + 0.046 * sin(5.49 * v - a + 1.53)
         + 0.011 * sin(8.47 * u + 0.67 * v + 2.0 * a + 0.37)
         + 0.004 * sin(11.81 * v - 1.4 * x + a + 0.62);
}

float3 d5_strip(
    float3 reflection,
    float3 light,
    float3 axis,
    float span,
    float width,
    float blur,
    float aa
)
{
    float3 v = normalize(cross(light, axis));
    float3 u = cross(v, light);

    float denominator = max(0.05, dot(reflection, light));

    float2 q = float2(
        dot(reflection, u),
        dot(reflection, v)
    ) / denominator;

    float ends = 1.0 - smoothstep(
        0.48 * span,
        span,
        abs(q.x)
    );

    // A hard leading edge and a long feathered trailing edge.
    float lead =
        smoothstep(-width - aa, -width + aa, q.y) *
        (1.0 - smoothstep(-width * 0.34, width + blur, q.y));

    float soft = exp(
        -q.y * q.y / (blur * blur * 3.0)
    );

    float rim = (
        1.0 - smoothstep(
            0.0,
            1.6 * aa,
            abs(q.y + width + 0.004)
        )
    ) * 0.019 / aa;

    return float3(lead, soft, rim)
         * ends
         * smoothstep(0.08, 0.40, dot(reflection, light));
}

float3 scene(float2 uv, float2 p, float t)
{
    float a = TAU * wrap(t, 24.0) / 24.0;

    a += 0.11 * sin(a + 0.42);

    // Orthographic camera looking down at 35 degrees.
    float3 rd = float3(0.0, -0.5735764, 0.819152);

    float k = 0.7002075;
    float z0 = p.y / 0.5735764;

    float z = z0 - 0.36;
    float lo = z;

    for (int i = 0; i < 36; ++i)
    {
        float gap = (z0 - z) * k
                  - d5_height(float2(p.x, z), a);

        if (gap <= 0.0)
            break;

        lo = z;

        z += max(0.002, 0.94 * gap / (k + 1.26));
    }

    for (int i = 0; i < 3; ++i)
    {
        float mid = (lo + z) * 0.5;

        if ((z0 - mid) * k > d5_height(float2(p.x, mid), a))
            lo = mid;
        else
            z = mid;
    }

    float2 q = float2(p.x, z);
    float2 e = float2(0.006, 0.0);

    float lower = d5_height(q - e.yx, a);
    float upper = d5_height(q + e.yx, a);

    float slope = (upper - lower) / (2.0 * e.x);

    // Curvature controls the reflected light's pixel footprint.
    float curvature = abs(
        lower + upper - 2.0 * d5_height(q, a)
    ) / (e.x * e.x);

    float projection = max(
        0.10,
        0.5735764 + 0.819152 * slope
    );

    float aa = clamp(
        0.0029 * curvature /
        (projection * (1.0 + slope * slope)),
        0.019,
        0.14
    );

    float3 N = normalize(float3(
        d5_height(q - e, a) - d5_height(q + e, a),
        2.0 * e.x,
        lower - upper
    ));

    float3 R = reflect(rd, N);

    float3 key = d5_strip(
        R,
        normalize(float3(-0.29, 0.56, 0.91)),
        float3(1.0, 0.24, 0.0),
        1.10,
        0.062,
        0.19,
        aa
    );

    float3 fill = d5_strip(
        R,
        normalize(float3(0.08, 0.97, 0.09)),
        float3(1.0, -0.27, 0.0),
        1.95,
        0.058,
        0.20,
        aa
    );

    float nv = clamp(dot(-rd, N), 0.0, 1.0);
    float fresnel = pow(1.0 - nv, 5.0);

    // All visible colour comes from the reflected studio.
    float3 room = float3(0.042, 0.006, 0.010)
              * (0.42 + 0.58 * R.y * R.y);

    float3 col = room;

    col += float3(0.170, 0.014, 0.025) * key.y;
    col += float3(0.400, 0.230, 0.217) * key.x;

    col += float3(0.099, 0.009, 0.020) * fill.y;
    col += float3(0.190, 0.077, 0.082) * fill.x;

    col *= 0.82 + 0.74 * fresnel;

    // Amber is confined to the narrow leading reflection.
    col += float3(1.0, 0.816, 0.541) * 0.35 * key.z;

    float pool = exp(
        -0.46 * (p.x - 0.46) * (p.x - 0.46)
        -1.06 * (p.y + 0.11) * (p.y + 0.11)
    );

    float dock = exp(
        -2.8 * p.x * p.x
        -27.0 * (p.y + 0.98) * (p.y + 0.98)
    );

    float edge =
        smoothstep(0.035, 0.43, uv.x) *
        (1.0 - smoothstep(0.66, 0.93, uv.y));

    return float3(0.0067, 0.0075, 0.009)
         + col
         * (0.007 + 0.993 * pool * edge)
         * (1.0 - 0.88 * dock);
}
