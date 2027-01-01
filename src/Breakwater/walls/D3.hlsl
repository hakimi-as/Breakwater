// D3 Harbour Light

float d3_mist(float2 q, float depth, float a)
{
    float2 orbit = float2(
        cos(a + depth * 1.73),
        sin(a + depth * 1.73)
    );

    float2 drift = float2(0.255, 0.119) * orbit;

    float3 r = float3(
        q * float2(1.24, 2.08) + drift,
        4.31 * depth + 0.13 * sin(a + depth)
    );

    float warp = cloud(r * 0.73 + float3(3.17, 1.92, 5.31));

    r.xy += float2(0.49, 0.29) * (warp - 0.5);

    float n = 0.55 * cloud(r);

    r.xy = mul(r.xy, float2x2(0.80, 0.60, -0.60, 0.80));

    n += 0.265 * cloud(r * 2.07 + float3(1.3, 7.1, 2.2));
    n += 0.130 * cloud(r * 4.19 + float3(6.2, 2.5, 8.4));
    n += 0.055 * cloud(r * 8.27 + float3(2.8, 9.4, 4.7));

    return smoothstep(0.17, 0.84, n);
}

float d3_box(float2 q, float2 b)
{
    float2 d = abs(q) - b;
    float sd = length(max(d, ((float2)(0.0))))
             + min(max(d.x, d.y), 0.0);

    return 1.0 - smoothstep(-0.0016, 0.0016, sd);
}

float3 scene(float2 uv, float2 p, float t)
{
    float a = TAU * (wrap(t, 24.0) / 24.0);
    float turn = a + 0.135 * sin(a + 0.83);

    float3 black = float3(0.0060, 0.0068, 0.0082);

    float horizon = -0.295;
    float2 lamp = float2(1.185, -0.012);

    float2 q = p - lamp;

    float reach = max(-q.x, 0.0);

    float azimuth = 0.83 * sin(turn + 0.73);
    float elevation = 0.088
                    + 0.092 * sin(turn - 0.58)
                    + 0.019 * sin(2.0 * turn + 0.49);

    float axis = elevation * reach;

    float beamWidth = 0.0095
                    + reach * (0.058 + 0.021 * cos(azimuth));

    float beamDistance = q.y - axis;

    float cone = exp(
        -0.84 * beamDistance * beamDistance /
        (beamWidth * beamWidth)
    );

    float penumbra = exp(
        -0.31 * beamDistance * beamDistance /
        (beamWidth * beamWidth)
    );

    float beamMask = smoothstep(0.0, 0.036, -q.x);

    float attenuation =
        exp(-0.59 * reach) /
        (1.0 + 0.39 * reach * reach);

    float transmittance = 1.0;
    float3 atmosphere = ((float3)(0.0));
    float scatteredBeam = 0.0;

    for (int i = 0; i < 6; ++i)
    {
        float layer = (float(i) + 0.5) / 6.0;

        float2 samplePoint =
            p * (0.71 + 0.64 * layer) +
            float2(1.73 * layer, -0.51 * layer);

        float density = d3_mist(samplePoint, layer, a);

        float bankHeight = horizon + 0.055
                         + 0.265 * layer;

        float bank = exp(
            -2.65 * (p.y - bankHeight) * (p.y - bankHeight)
        );

        float extinction = (0.045 + 0.145 * density)
                         * (0.34 + 0.66 * bank);

        float alpha = 1.0 - exp(-extinction);

        float3 fogColour = lerp(
            float3(0.013, 0.018, 0.039),
            float3(0.045, 0.059, 0.102),
            layer
        );

        float beamDepth = 0.51
                        + 0.20 * sin(azimuth)
                        + 0.072 * reach * sin(azimuth);

        float depthWidth = 0.125 + 0.078 * reach;

        float depthWeight = exp(
            -(layer - beamDepth) * (layer - beamDepth) /
            (depthWidth * depthWidth)
        );

        atmosphere += transmittance * alpha
                    * fogColour * (0.44 + 0.76 * bank);

        scatteredBeam += transmittance
                       * alpha
                       * depthWeight
                       * (0.43 + 1.25 * density);

        transmittance *= 1.0 - alpha;
    }

    float horizonHaze = exp(
        -10.8 * (p.y - horizon - 0.065)
              * (p.y - horizon - 0.065)
    );

    atmosphere += transmittance *
        (float3(0.003, 0.005, 0.014) +
         float3(0.009, 0.014, 0.026) * horizonHaze);

    float3 beamColour = float3(0.405, 0.493, 0.675);

    float beam = (0.79 * cone + 0.21 * penumbra)
               * attenuation * beamMask
               * scatteredBeam;

    atmosphere += beamColour * beam;

    float towerY = p.y - horizon;
    float towerHeight = lamp.y - horizon - 0.021;

    float towerWidth = lerp(
        0.031,
        0.0155,
        clamp(towerY / towerHeight, 0.0, 1.0)
    );

    float tower =
        (1.0 - smoothstep(
            towerWidth - 0.0016,
            towerWidth + 0.0016,
            abs(q.x)
        )) *
        smoothstep(-0.0016, 0.0016, towerY) *
        (1.0 - smoothstep(
            towerHeight - 0.0016,
            towerHeight + 0.0016,
            towerY
        ));

    float balcony = d3_box(
        q - float2(0.0, -0.021),
        float2(0.029, 0.0044)
    );

    float lantern = d3_box(
        q - float2(0.0, -0.004),
        float2(0.016, 0.014)
    );

    float roofHeight = 0.024 - 0.69 * abs(q.x);

    float roof =
        smoothstep(0.008, 0.0112, q.y) *
        (1.0 - smoothstep(
            roofHeight - 0.0016,
            roofHeight + 0.0016,
            q.y
        ));

    float islandHeight = horizon
        + 0.012
        + 0.017 * exp(-14.0 * q.x * q.x)
        + 0.007 * cloud(float3(p.x * 11.0, 2.37, 1.42));

    float island =
        smoothstep(0.84, 1.06, p.x) *
        smoothstep(horizon - 0.004, horizon, p.y) *
        (1.0 - smoothstep(
            islandHeight - 0.0016,
            islandHeight + 0.0016,
            p.y
        ));

    float silhouette = max(
        max(tower, balcony),
        max(max(lantern, roof), island)
    );

    float towerLight = 1.0 - smoothstep(
        -0.009,
        0.013,
        q.x
    );

    float3 structure =
        float3(0.0015, 0.0025, 0.0055) +
        float3(0.005, 0.008, 0.013) * towerLight * tower;

    atmosphere = lerp(atmosphere, structure, silhouette * 0.94);

    float3 amber = float3(1.0, 0.816, 0.541);

    float lampRadius = length(q);

    float lampCore =
        1.0 - smoothstep(0.0048, 0.0082, lampRadius);

    float lampHalo =
        0.185 * exp(-lampRadius * 43.0) +
        0.033 * exp(-lampRadius * 10.5);

    atmosphere += amber * (1.06 * lampCore + lampHalo);

    float waterDepth = max(horizon - p.y, 0.0);
    float perspective = 1.0 / (0.37 + waterDepth);

    float2 orbit = float2(cos(a + 0.45), sin(a + 0.45));

    float2 waterPoint = float2(
        p.x * 2.05,
        9.6 * log(1.0 + waterDepth * 3.4)
    );

    float swell = cloud(float3(
        waterPoint * float2(0.72, 1.32) +
        orbit * float2(0.19, 0.38),
        1.73
    ));

    float ripple = cloud(float3(
        waterPoint * float2(2.73, 4.13) +
        float2(0.27 * cos(a + 1.83), 0.49 * sin(a + 1.83)),
        5.29
    ));

    float rippleFine = cloud(float3(
        waterPoint * float2(5.4, 7.8) +
        float2(0.21 * sin(2.0 * a), 0.37 * cos(2.0 * a)),
        8.62
    ));

    float current = 0.55 * swell
                  + 0.32 * ripple
                  + 0.13 * rippleFine;

    float3 water = float3(0.0025, 0.0046, 0.0105);

    water += float3(0.014, 0.023, 0.045)
           * exp(-3.4 * waterDepth)
           * (0.56 + 0.72 * current);

    float mirroredY = 2.0 * horizon - lamp.y;

    float reflectionX = q.x
        + (swell - 0.5) * 0.041
        + (ripple - 0.5) * 0.024;

    float reflectionWidth = 0.009
                          + 0.046 * waterDepth;

    float reflectionColumn = exp(
        -reflectionX * reflectionX /
        (reflectionWidth * reflectionWidth)
    );

    float reflectionLength = exp(
        -13.0 * (p.y - mirroredY) * (p.y - mirroredY)
    );

    float brokenLight = smoothstep(
        0.41,
        0.69,
        0.46 * swell + 0.36 * ripple + 0.18 * rippleFine
    );

    water += amber
           * reflectionColumn
           * reflectionLength
           * (0.012 + 0.165 * brokenLight)
           * smoothstep(0.0, 0.075, waterDepth);

    float reflectedBeamY =
        2.0 * horizon - lamp.y - axis;

    float reflectedBeam = exp(
        -3.9 * (p.y - reflectedBeamY)
             * (p.y - reflectedBeamY)
    );

    water += float3(0.009, 0.014, 0.026)
           * reflectedBeam * attenuation * beamMask
           * current * min(perspective, 1.0);

    float sea = 1.0 - smoothstep(
        horizon - 0.004,
        horizon + 0.004,
        p.y
    );

    float3 col = lerp(atmosphere, water, sea);

    float left = smoothstep(-0.25, 0.62, uv.x);
    float top = 1.0 - smoothstep(0.745, 0.96, uv.y);

    float dock = exp(
        -2.7 * p.x * p.x
        -28.0 * (p.y + 0.98) * (p.y + 0.98)
    );

    col *= lerp(0.23, 1.0, left);
    col *= lerp(0.22, 1.0, top);
    col *= 1.0 - 0.62 * dock;

    return black + col;
}
