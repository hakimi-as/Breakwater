// A painted picture with something moving in it. u: 0..1 from the bottom left. n: rows of the pixel grid, 0 for a smooth picture.
float2 A(float n){ return float2(n*16./9., n); }
float2 grid(float2 u, float n){ return n > 0. ? (floor(u*A(n))+.5)/A(n) : u; }
float3 pic(float2 u){ return I.Sample(S, float2(u.x, 1.-u.y)).rgb; }
// Pixel art: whole blocks, never in between.
float3 pix(float2 u){ u = grid(u, 270.); return I.SampleLevel(S, float2(u.x, 1.-u.y), 0.).rgb; }
float lum(float3 c){ return dot(c, float3(.3,.59,.11)); }
// Water below `top`: rows slide to and fro, more so towards the viewer.
float2 water(float2 u, float top, float amt, float n){ float2 g = grid(u, n); float d = smoothstep(0., .04, top-g.y)*(.35+1.3*(top-g.y)/max(top,.01));
  float x = sin(g.y*130.+T*1.1)+.7*sin(g.y*71.-T*.8+g.x*9.)+.5*sin(g.y*260.+T*1.7); x *= amt*d; if (n > 0.) x = floor(x*A(n).x+.5)/A(n).x; return float2(u.x+x, u.y); }
// The same, but only between two sides.
float2 pool(float2 u, float l, float r, float top, float amt, float n){ float2 w = water(u, top, amt, n); float k = smoothstep(l, l+.03, u.x)*(1.-smoothstep(r-.03, r, u.x)); return n > 0. ? (k > .5 ? w : u) : lerp(u, w, k); }
// Clouds above `low` breathe sideways.
float2 drift(float2 u, float low, float amt){ float k = smoothstep(low, low+.18, u.y)*smoothstep(0.,.06,u.x)*smoothstep(0.,.06,1.-u.x)*smoothstep(0.,.05,1.-u.y); return u + k*amt*(float2(cloud(float3(u*float2(3.,5.), T*.035)), cloud(float3(u*float2(3.,5.)+9., T*.03)))-.5)*float2(2.,.7); }
// Leaves around a point sway.
float2 sway(float2 u, float2 at, float2 r, float amt){ float2 d = (u-at)/r; float k = exp(-dot(d,d)*1.6); return u + k*amt*float2(sin(T*.9+u.y*22.)+.6*sin(T*1.43+u.x*31.), .4*sin(T*1.1+u.x*27.)); }
// Warm windows and lamps are never quite still.
float3 lamps(float3 c, float2 u, float amt){ float k = smoothstep(.16,.5,c.r-c.b)*smoothstep(.45,.85,c.r); float2 q = u*float2(9.,5.); return c*(1.+k*amt*(cloud(float3(q*3.1, T*.9))+.6*cloud(float3(q*5.7, T*3.1))-.8)); }
// The same, only inside a box: left, bottom, right, top.
float in4(float2 u, float4 b){ return step(b.x,u.x)*step(u.x,b.z)*step(b.y,u.y)*step(u.y,b.w); }
float3 lampsIn(float3 c, float2 u, float amt, float4 b){ return lerp(c, lamps(c,u,amt), in4(u,b)); }
// Keeps something whole while it bobs on the water. Returns how much of it is here.
float float_(float2 u, float2 at, float2 r){ return exp(-pow(length((u-at)/r), 6.)); }
// Small bright points above `low` twinkle.
float3 stars(float3 c, float2 u, float low, float n){ float2 g = grid(u, n); float k = smoothstep(.06,.3, lum(c)-lum(I.SampleLevel(S, float2(g.x,1.-g.y), 5.).rgb))*step(low, u.y); return c*(1.-k*.75*smoothstep(.35,.95, cloud(float3(floor(u*float2(90.,50.))*2.3, T*.7)))); }
float3 glow(float2 u, float2 at, float r, float3 tint){ float2 d = (u-at)*float2(16./9.,1.)/r; return tint*exp(-dot(d,d)*2.)*(.75+.25*sin(T*.8)+.12*sin(T*2.3)); }
float snow(float2 u, float n){ float2 g = grid(u, n); float s = 0.; for (int i = 0; i < 4; i++){ float k = float(i), z = 9.+k*6.; float2 p = g*float2(16./9.,1.)*z + float2(T*(.12+.03*k)+.5*sin(T*.3+k*2.+g.y*3.), T*(.9-.08*k)); float2 c = floor(p), f = frac(p)-.5; float h = hash(c+k*37.); float2 a = float2(hash(c+3.1+k), hash(c+7.7+k))*.6-.3; float r = n > 0. ? z/n*(k < 2. ? 1. : .6) : .035+.05*h; s += step(.68,h)*(n > 0. ? step(max(abs(f-a).x,abs(f-a).y), r) : smoothstep(r,r*.3,length(f-a)))*(.85-.15*k); } return min(s,1.); }
float rain(float2 u, float n){ float2 g = grid(u, n); float s = 0.; for (int i = 0; i < 3; i++){ float k = float(i), z = 46.+k*26.; float2 p = float2((g.x*16./9.+g.y*.09)*z, g.y*(3.2+k)+T*(3.4-.5*k)); float cx = floor(p.x), h = hash(float2(cx,k*9.+1.)); p.y += h*17.; float h2 = hash(float2(cx, floor(p.y)+k)); float y = frac(p.y); s += step(.62,h2)*smoothstep(.0,.02,y)*step(y,.16+.1*h)*step(abs(frac(p.x)-.5), n > 0. ? .5*z/n : .09)*(.5-.11*k); } return min(s,1.); }
float3 flies(float2 u, float2 lo, float2 hi, float n){ float2 g = grid(u, n); float3 s = ((float3)(0.)); for (int i = 0; i < 16; i++){ float k = float(i), a = hash(float2(k,3.)), b = hash(float2(k,8.)); float2 p = lerp(lo, hi, float2(a,b)) + float2(sin(T*(.11+.1*a)+k)*.045+sin(T*.31+k*3.)*.012, sin(T*(.15+.1*b)+k*2.)*.05); p = grid(p, n); float2 d = (g-p)*float2(16./9.,1.); float on = smoothstep(.1,.8, sin(T*(.5+.5*b)+k*4.)); s += float3(1.,.82,.42)*on*(exp(-dot(d,d)*9000.)*.45 + (n > 0. ? step(max(abs(d.x),abs(d.y)), .6/n) : smoothstep(.0028,.0008,length(d)))); } return s; }
// Chimney smoke from a point, leaning with the wind.
float smoke(float2 u, float2 at, float tall, float n){ float2 g = grid(u, n); float s = 0.; for (int i = 0; i < 9; i++){ float a = frac(T*.045+float(i)/9.), k = float(i); float2 p = at + float2(a*a*tall*.35+sin(a*7.+k)*.006*a, a*tall); float2 d = (g-p)*float2(16./9.,1.); float r = .006+.03*a; float v = smoothstep(r, r*.35, length(d+ .006*(float2(cloud(float3(g*90.,T*.5)),cloud(float3(g*90.+5.,T*.5)))-.5))); s = max(s, v*smoothstep(0.,.12,a)*(1.-a)); } return n > 0. ? floor(s*4.+.5)/4. : s; }
// Thin mist that passes between two heights.
float mist(float2 u, float lo, float hi){ return smoothstep(lo, lerp(lo,hi,.35), u.y)*smoothstep(hi, lerp(lo,hi,.55), u.y)*smoothstep(.35,.85, fbm(float3(u.x*2.6-T*.012, u.y*7., T*.02), 4)); }
// Something that falls down a narrow strip: a waterfall.
float3 falls(float3 c, float2 u, float4 box, float n){ float2 g = grid(u, n); float k = step(box.x,g.x)*step(g.x,box.z)*step(box.y,g.y)*step(g.y,box.w)*smoothstep(.35,.7,lum(c)); return c*(1.+k*.5*(cloud(float3(g.x*260., g.y*40.+T*3.2, 1.))-.5)); }
// Green light in a night sky.
float3 aurora(float3 c, float2 u, float low){ float k = smoothstep(.02,.2,c.g-c.r)*smoothstep(low,low+.1,u.y); return c*(1.+k*.55*(cloud(float3(u.x*7.+T*.07, T*.16, 2.))-.45)); }

// Something that floats as a whole, over a plain ground.
float2 bob(float2 u, float2 at, float2 r, float amt){ float k = exp(-pow(length((u-at)/r), 6.)); return u + float2(.25*amt*sin(T*.31+1.), amt*sin(T*.62))*k; }
// A fire: it leans and licks, and sends up sparks.
float2 fire(float2 u, float2 at, float2 r){ float2 d = (u-at)/r; float k = exp(-dot(d,d)*1.5)*smoothstep(-1.,.6,d.y); return u + k*float2(.007*(cloud(float3(u.y*60.-T*3.5, 1., T*1.3))-.5), .012*(cloud(float3(u.x*50., T*2.6, 4.))-.5)); }
float3 sparks(float2 u, float2 at, float tall){ float3 s = ((float3)(0.)); for (int i = 0; i < 9; i++){ float k = float(i), a = frac(T*(.16+.05*hash(float2(k,1.)))+hash(float2(k,2.))); float2 p = at + float2((hash(float2(k,5.))-.5)*.03+.012*sin(a*9.+k)*a, a*tall); float2 d = (u-p)*float2(16./9.,1.); s += float3(1.,.55,.15)*(1.-a)*smoothstep(.0026,.0006,length(d)); } return s; }
// A shooting star now and then, above `low`.
float shoot(float2 u, float low){ float n = floor(T/11.), a = (T-n*11.)/.9; if (a > 1.) return 0.; float2 p = float2(.1+.5*hash(float2(n,3.)), lerp(low+.12,.97,hash(float2(n,6.)))), g = normalize(float2(1.,-.28)); float2 d = (u-p)*float2(16./9.,1.) - g*a*.5; float l = dot(d,-g), w = abs(dot(d, float2(g.y,-g.x))); return step(low,u.y)*step(0.,l)*smoothstep(.16,0.,l)*smoothstep(.0022,.0004,w)*sin(a*3.14159); }
// Distant stars that are not in the picture.
float specks(float2 u, float low){ float2 p = u*float2(16./9.,1.)*26.; float2 c = floor(p); float h = hash(c); float2 a = float2(hash(c+4.),hash(c+9.))*.7-.35; return step(.8,h)*smoothstep(low,low+.25,u.y)*smoothstep(.05,.015,length(frac(p)-.5-a))*(.35+.5*cloud(float3(c, T*.8))); }

float3 life(float2 u){ float3 c; LIFE return c; }
float4 main(float4 at : SV_Position) : SV_Target { float2 f = float2(at.x, R.y-at.y); float2 u = (f/R-.5)*C+.5; return float4(life(u) + (hash(f)-.5)/255., 1.); }
