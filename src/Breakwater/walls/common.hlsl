// What every moving wallpaper can use. R: size in pixels. T: seconds. C: the part of a 16:9 picture that this screen shows.
cbuffer B { float2 R, C; float T; };
Texture2D I; SamplerState S;
static const float TAU = 6.28318530718;
float hash(float2 p){ float3 q = frac(((float3)(p.xyx)) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float h3(float3 p){ p = frac(p * .1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
float cloud(float3 x){ float3 i = floor(x), f = frac(x); f = f*f*f*(f*(f*6.-15.)+10.);
  return lerp(lerp(lerp(h3(i),h3(i+float3(1,0,0)),f.x),lerp(h3(i+float3(0,1,0)),h3(i+float3(1,1,0)),f.x),f.y),
             lerp(lerp(h3(i+float3(0,0,1)),h3(i+float3(1,0,1)),f.x),lerp(h3(i+float3(0,1,1)),h3(i+float3(1,1,1)),f.x),f.y),f.z); }
float wrap(float x, float y){ return x - y*floor(x/y); }
float fbm(float3 p, int n){ float a = .5, s = 0., w = 0.; for (int i = 0; i < 8; i++) { if (i >= n) break; s += a*cloud(p); w += a; a *= .5; p = p*2.03 + 17.1; } return s/max(w,1e-4); }
