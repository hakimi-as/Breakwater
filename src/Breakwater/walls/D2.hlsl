// D2 Smoke Glass

float d2_sheet(float3 p, float2 turn)
{
    float x = p.x;

    float h = 0.08
            + 0.19 * x
            - 0.115 * x * x
            + 0.055 * turn.y;

    float radius = 0.500
                 - 0.115 * x
                 + 0.045 * turn.x;

    float y = p.y - h;

    float z = p.z
            - 0.24 * x * x
            + 0.12 * x * turn.x
            + 0.14 * sin(2.8 * x + turn.y + 2.4 * p.y);

    float angle = 0.13 + 0.76 * x + 0.21 * turn.y;

    float2 endDirection = float2(sin(angle), cos(angle));

    // Circular upper fold, continuous with the standing back.
    float arc = abs(length(float2(y, z)) - radius);

    float cut = z * endDirection.x - y * endDirection.y;

    if (y < 0.0)
        arc = min(abs(z + radius), max(arc, 0.19 - z));

    cut = min(cut, z + 0.13);

    // The glass thickens towards its supporting foot.
    float thickness =
        0.026 +
        0.025 * (0.5 + 0.5 * cos(3.7 * x - 2.8 * y + turn.x)) +
        0.065 * smoothstep(0.06, 0.87, -y);

    float3 d = float3(
        arc - thickness,
        abs(x) - 0.962,
        max(cut, -0.641 - p.y)
    ) + 0.014;

    return length(max(d, 0.0))
         + min(0.0, max(d.x, max(d.y, d.z)))
         - 0.014;
}

float3 d2_normal(float3 p, float2 m)
{
    float2 e = float2(0.0012, 0.0);

    return normalize(float3(
        d2_sheet(p + e.xyy, m) - d2_sheet(p - e.xyy, m),
        d2_sheet(p + e.yxy, m) - d2_sheet(p - e.yxy, m),
        d2_sheet(p + e.yyx, m) - d2_sheet(p - e.yyx, m)
    ));
}

float d2_panel(float3 d, float3 l, float2 size)
{
    float3 u = normalize(cross(float3(0.0, 1.0, 0.0), l));
    float3 v = cross(l, u);

    float2 q = abs(float2(dot(d, u), dot(d, v)))
           / max(0.04, dot(d, l)) - size;

    return smoothstep(0.0, 0.15, dot(d, l))
         * (1.0 - smoothstep(-0.09, 0.14, max(q.x, q.y)));
}

float3 d2_studio(float3 d)
{
    float key = d2_panel(
        d,
        normalize(float3(-0.76, 0.94, 0.46)),
        float2(0.91, 0.23)
    );

    float rim = d2_panel(
        d,
        normalize(float3(0.62, 0.38, -0.97)),
        float2(0.16, 1.18)
    );

    float bounce = pow(
        max(0.0, dot(d, normalize(float3(-0.51, -0.28, -1.0)))),
        12.0
    );

    return float3(0.021, 0.052, 0.057) * (0.7 + 0.53 * d.y)
         + float3(0.048, 0.128, 0.120) * bounce
         + float3(0.62, 0.81, 0.80) * key
         + float3(0.18, 0.40, 0.44) * rim;
}

float3 scene(float2 uv, float2 p, float t)
{
    float a = TAU * wrap(t, 24.0) / 24.0;

    float2 m = float2(
        sin(a + 0.24),
        cos(a - 0.36)
    );

    float yaw = 0.64 + 0.18 * m.x;

    float3 W = float3(sin(yaw), 0.0, cos(yaw));
    float3 U = float3(W.z, 0.0, -W.x);
    float3 V = float3(0.0, 1.0, 0.0);

    float3 cam = 0.975 * W + 0.2222 * V;
    float3 up = 0.975 * V - 0.2222 * W;

    float3 ro = 3.4 * cam;

    float3 rd = normalize(
        (p.x - 0.47) * U +
        (p.y + 0.025) * up - ro
    );

    float3 base = float3(0.005, 0.006, 0.0075);

    float floorT = (ro.y + 0.641) / max(-rd.y, 0.001);
    float3 floorP = ro + rd * floorT;

    bool mirror = floorT < 4.9;

    float s = 2.03;
    float gap = 1.0;
    float closest = 1.0;
    float best = s;

    float3 pos = ro;

    // Fold rays at the floor to obtain its reflected image.
    for (int i = 0; i < 52; ++i)
    {
        pos = ro + rd * s;

        if (mirror && s > floorT)
            pos.y = -1.282 - pos.y;

        gap = d2_sheet(pos, m);

        if (gap < closest)
        {
            closest = gap;
            best = s;
        }

        if (gap < 0.00065 || s > 5.1)
            break;

        s += max(0.0006, 0.55 * gap);
    }

    s = best;
    pos = ro + rd * s;

    bool reflected = mirror && s > floorT;

    if (reflected)
        pos.y = -1.282 - pos.y;

    float3 col = float3(0.011, 0.023, 0.027) * exp(
        -0.83 * (p.x - 0.54) * (p.x - 0.54)
        -1.3 * p.y * p.y
    );

    if (floorT < 8.0)
    {
        float floorGlow = exp(
            -0.63 * dot(floorP.xz, floorP.xz)
        );

        col += float3(0.014, 0.025, 0.029) * floorGlow;

        col *= 0.26 + 0.74 * smoothstep(
            0.0,
            0.48,
            d2_sheet(floorP, m)
        );
    }

    if (closest < 0.0035)
    {
        if (reflected)
            rd.y = -rd.y;

        float3 N = d2_normal(pos, m);

        float nv = clamp(dot(-rd, N), 0.0, 1.0);
        float F = 0.042 + 0.958 * pow(1.0 - nv, 5.0);

        float3 T = refract(rd, N, 1.0 / 1.52);

        // Trace inside the solid to measure optical thickness.
        float travel = 0.003;

        for (int j = 0; j < 19; ++j)
        {
            float ds = -d2_sheet(pos + travel * T, m);

            if (ds < 0.00025)
                break;

            travel += max(0.00025, ds * 0.65);
        }

        float3 exitN = d2_normal(pos + travel * T, m);

        float3 outRay = refract(T, -exitN, 1.52);

        float exitWeight = smoothstep(
            0.753,
            0.79,
            dot(T, exitN)
        );

        float3 environment = lerp(
            d2_studio(reflect(T, exitN)),
            d2_studio(outRay),
            exitWeight
        );

        float3 transmission = exp(
            -float3(25.0, 9.0, 8.2) * travel
        );

        float3 colour =
            F * d2_studio(reflect(rd, N)) +
            (1.0 - F) * transmission *
            (environment + float3(0.004, 0.012, 0.016));

        // Only illuminated changes of surface direction catch light.
        float bevel = smoothstep(
            0.79,
            1.0,
            1.0 - abs(dot(N, exitN))
        );

        float bevelLight = max(
            dot(N, normalize(float3(-0.8, 0.9, 0.25))),
            0.0
        );

        colour += float3(0.13, 0.22, 0.21)
                * bevel * bevelLight;

        if (reflected)
        {
            col += colour * 0.26 * exp(-3.0 * (s - floorT));
        }
        else
        {
            float coverage = 1.0 - smoothstep(
                0.0005,
                0.0035,
                closest
            );

            col = lerp(col, colour, coverage);
        }
    }

    float dock = exp(
        -2.8 * p.x * p.x
        -29.0 * (p.y + 1.0) * (p.y + 1.0)
    );

    float left = 0.15 + 0.85 * smoothstep(0.02, 0.44, uv.x);
    float top = 1.0 - 0.88 * smoothstep(0.8, 0.97, uv.y);

    return base + col * left * top * (1.0 - 0.76 * dock);
}
