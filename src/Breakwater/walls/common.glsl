// What every moving wallpaper can use. R: size in pixels. T: seconds. C: the part of a 16:9 picture that this screen shows.
out vec4 o; uniform vec2 R, C; uniform float T;
const float TAU = 6.28318530718;
float hash(vec2 p){ vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float h3(vec3 p){ p = fract(p * .1031); p += dot(p, p.zyx + 31.32); return fract((p.x + p.y) * p.z); }
float noise(vec3 x){ vec3 i = floor(x), f = fract(x); f = f*f*f*(f*(f*6.-15.)+10.);
  return mix(mix(mix(h3(i),h3(i+vec3(1,0,0)),f.x),mix(h3(i+vec3(0,1,0)),h3(i+vec3(1,1,0)),f.x),f.y),
             mix(mix(h3(i+vec3(0,0,1)),h3(i+vec3(1,0,1)),f.x),mix(h3(i+vec3(0,1,1)),h3(i+vec3(1,1,1)),f.x),f.y),f.z); }
mat2 rot(float a){ float c = cos(a), s = sin(a); return mat2(c,-s,s,c); }
float fbm(vec3 p, int n){ float a = .5, s = 0., w = 0.; for (int i = 0; i < 8; i++) { if (i >= n) break; s += a*noise(p); w += a; a *= .5; p = p*2.03 + 17.1; } return s/max(w,1e-4); }
