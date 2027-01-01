// A painted picture with something moving in it. u: 0..1 from the bottom left. n: rows of the pixel grid, 0 for a smooth picture.
uniform sampler2D I;
vec2 A(float n){ return vec2(n*16./9., n); }
vec2 grid(vec2 u, float n){ return n > 0. ? (floor(u*A(n))+.5)/A(n) : u; }
vec3 pic(vec2 u){ return texture(I, vec2(u.x, 1.-u.y)).rgb; }
// Pixel art: whole blocks, never in between.
vec3 pix(vec2 u){ u = grid(u, 270.); return textureLod(I, vec2(u.x, 1.-u.y), 0.).rgb; }
float lum(vec3 c){ return dot(c, vec3(.3,.59,.11)); }
// Water below `top`: rows slide to and fro, more so towards the viewer.
vec2 water(vec2 u, float top, float amt, float n){ vec2 g = grid(u, n); float d = smoothstep(0., .04, top-g.y)*(.35+1.3*(top-g.y)/max(top,.01));
  float x = sin(g.y*130.+T*1.1)+.7*sin(g.y*71.-T*.8+g.x*9.)+.5*sin(g.y*260.+T*1.7); x *= amt*d; if (n > 0.) x = floor(x*A(n).x+.5)/A(n).x; return vec2(u.x+x, u.y); }
// The same, but only between two sides.
vec2 pool(vec2 u, float l, float r, float top, float amt, float n){ vec2 w = water(u, top, amt, n); float k = smoothstep(l, l+.03, u.x)*(1.-smoothstep(r-.03, r, u.x)); return n > 0. ? (k > .5 ? w : u) : mix(u, w, k); }
// Clouds above `low` breathe sideways.
vec2 drift(vec2 u, float low, float amt){ float k = smoothstep(low, low+.18, u.y)*smoothstep(0.,.06,u.x)*smoothstep(0.,.06,1.-u.x)*smoothstep(0.,.05,1.-u.y); return u + k*amt*(vec2(noise(vec3(u*vec2(3.,5.), T*.035)), noise(vec3(u*vec2(3.,5.)+9., T*.03)))-.5)*vec2(2.,.7); }
// Leaves around a point sway.
vec2 sway(vec2 u, vec2 at, vec2 r, float amt){ vec2 d = (u-at)/r; float k = exp(-dot(d,d)*1.6); return u + k*amt*vec2(sin(T*.9+u.y*22.)+.6*sin(T*1.43+u.x*31.), .4*sin(T*1.1+u.x*27.)); }
// Warm windows and lamps are never quite still.
vec3 lamps(vec3 c, vec2 u, float amt){ float k = smoothstep(.16,.5,c.r-c.b)*smoothstep(.45,.85,c.r); vec2 q = u*vec2(9.,5.); return c*(1.+k*amt*(noise(vec3(q*3.1, T*.9))+.6*noise(vec3(q*5.7, T*3.1))-.8)); }
// The same, only inside a box: left, bottom, right, top.
float in4(vec2 u, vec4 b){ return step(b.x,u.x)*step(u.x,b.z)*step(b.y,u.y)*step(u.y,b.w); }
vec3 lampsIn(vec3 c, vec2 u, float amt, vec4 b){ return mix(c, lamps(c,u,amt), in4(u,b)); }
// Keeps something whole while it bobs on the water. Returns how much of it is here.
float float_(vec2 u, vec2 at, vec2 r){ return exp(-pow(length((u-at)/r), 6.)); }
// Small bright points above `low` twinkle.
vec3 stars(vec3 c, vec2 u, float low, float n){ vec2 g = grid(u, n); float k = smoothstep(.06,.3, lum(c)-lum(textureLod(I, vec2(g.x,1.-g.y), 5.).rgb))*step(low, u.y); return c*(1.-k*.75*smoothstep(.35,.95, noise(vec3(floor(u*vec2(90.,50.))*2.3, T*.7)))); }
vec3 glow(vec2 u, vec2 at, float r, vec3 tint){ vec2 d = (u-at)*vec2(16./9.,1.)/r; return tint*exp(-dot(d,d)*2.)*(.75+.25*sin(T*.8)+.12*sin(T*2.3)); }
float snow(vec2 u, float n){ vec2 g = grid(u, n); float s = 0.; for (int i = 0; i < 4; i++){ float k = float(i), z = 9.+k*6.; vec2 p = g*vec2(16./9.,1.)*z + vec2(T*(.12+.03*k)+.5*sin(T*.3+k*2.+g.y*3.), T*(.9-.08*k)); vec2 c = floor(p), f = fract(p)-.5; float h = hash(c+k*37.); vec2 a = vec2(hash(c+3.1+k), hash(c+7.7+k))*.6-.3; float r = n > 0. ? z/n*(k < 2. ? 1. : .6) : .035+.05*h; s += step(.68,h)*(n > 0. ? step(max(abs(f-a).x,abs(f-a).y), r) : smoothstep(r,r*.3,length(f-a)))*(.85-.15*k); } return min(s,1.); }
float rain(vec2 u, float n){ vec2 g = grid(u, n); float s = 0.; for (int i = 0; i < 3; i++){ float k = float(i), z = 46.+k*26.; vec2 p = vec2((g.x*16./9.+g.y*.09)*z, g.y*(3.2+k)+T*(3.4-.5*k)); float cx = floor(p.x), h = hash(vec2(cx,k*9.+1.)); p.y += h*17.; float h2 = hash(vec2(cx, floor(p.y)+k)); float y = fract(p.y); s += step(.62,h2)*smoothstep(.0,.02,y)*step(y,.16+.1*h)*step(abs(fract(p.x)-.5), n > 0. ? .5*z/n : .09)*(.5-.11*k); } return min(s,1.); }
vec3 flies(vec2 u, vec2 lo, vec2 hi, float n){ vec2 g = grid(u, n); vec3 s = vec3(0.); for (int i = 0; i < 16; i++){ float k = float(i), a = hash(vec2(k,3.)), b = hash(vec2(k,8.)); vec2 p = mix(lo, hi, vec2(a,b)) + vec2(sin(T*(.11+.1*a)+k)*.045+sin(T*.31+k*3.)*.012, sin(T*(.15+.1*b)+k*2.)*.05); p = grid(p, n); vec2 d = (g-p)*vec2(16./9.,1.); float on = smoothstep(.1,.8, sin(T*(.5+.5*b)+k*4.)); s += vec3(1.,.82,.42)*on*(exp(-dot(d,d)*9000.)*.45 + (n > 0. ? step(max(abs(d.x),abs(d.y)), .6/n) : smoothstep(.0028,.0008,length(d)))); } return s; }
// Chimney smoke from a point, leaning with the wind.
float smoke(vec2 u, vec2 at, float tall, float n){ vec2 g = grid(u, n); float s = 0.; for (int i = 0; i < 9; i++){ float a = fract(T*.045+float(i)/9.), k = float(i); vec2 p = at + vec2(a*a*tall*.35+sin(a*7.+k)*.006*a, a*tall); vec2 d = (g-p)*vec2(16./9.,1.); float r = .006+.03*a; float v = smoothstep(r, r*.35, length(d+ .006*(vec2(noise(vec3(g*90.,T*.5)),noise(vec3(g*90.+5.,T*.5)))-.5))); s = max(s, v*smoothstep(0.,.12,a)*(1.-a)); } return n > 0. ? floor(s*4.+.5)/4. : s; }
// Thin mist that passes between two heights.
float mist(vec2 u, float lo, float hi){ return smoothstep(lo, mix(lo,hi,.35), u.y)*smoothstep(hi, mix(lo,hi,.55), u.y)*smoothstep(.35,.85, fbm(vec3(u.x*2.6-T*.012, u.y*7., T*.02), 4)); }
// Something that falls down a narrow strip: a waterfall.
vec3 falls(vec3 c, vec2 u, vec4 box, float n){ vec2 g = grid(u, n); float k = step(box.x,g.x)*step(g.x,box.z)*step(box.y,g.y)*step(g.y,box.w)*smoothstep(.35,.7,lum(c)); return c*(1.+k*.5*(noise(vec3(g.x*260., g.y*40.+T*3.2, 1.))-.5)); }
// Green light in a night sky.
vec3 aurora(vec3 c, vec2 u, float low){ float k = smoothstep(.02,.2,c.g-c.r)*smoothstep(low,low+.1,u.y); return c*(1.+k*.55*(noise(vec3(u.x*7.+T*.07, T*.16, 2.))-.45)); }

// Something that floats as a whole, over a plain ground.
vec2 bob(vec2 u, vec2 at, vec2 r, float amt){ float k = exp(-pow(length((u-at)/r), 6.)); return u + vec2(.25*amt*sin(T*.31+1.), amt*sin(T*.62))*k; }
// A fire: it leans and licks, and sends up sparks.
vec2 fire(vec2 u, vec2 at, vec2 r){ vec2 d = (u-at)/r; float k = exp(-dot(d,d)*1.5)*smoothstep(-1.,.6,d.y); return u + k*vec2(.007*(noise(vec3(u.y*60.-T*3.5, 1., T*1.3))-.5), .012*(noise(vec3(u.x*50., T*2.6, 4.))-.5)); }
vec3 sparks(vec2 u, vec2 at, float tall){ vec3 s = vec3(0.); for (int i = 0; i < 9; i++){ float k = float(i), a = fract(T*(.16+.05*hash(vec2(k,1.)))+hash(vec2(k,2.))); vec2 p = at + vec2((hash(vec2(k,5.))-.5)*.03+.012*sin(a*9.+k)*a, a*tall); vec2 d = (u-p)*vec2(16./9.,1.); s += vec3(1.,.55,.15)*(1.-a)*smoothstep(.0026,.0006,length(d)); } return s; }
// A shooting star now and then, above `low`.
float shoot(vec2 u, float low){ float n = floor(T/11.), a = (T-n*11.)/.9; if (a > 1.) return 0.; vec2 p = vec2(.1+.5*hash(vec2(n,3.)), mix(low+.12,.97,hash(vec2(n,6.)))), g = normalize(vec2(1.,-.28)); vec2 d = (u-p)*vec2(16./9.,1.) - g*a*.5; float l = dot(d,-g), w = abs(dot(d, vec2(g.y,-g.x))); return step(low,u.y)*step(0.,l)*smoothstep(.16,0.,l)*smoothstep(.0022,.0004,w)*sin(a*3.14159); }
// Distant stars that are not in the picture.
float specks(vec2 u, float low){ vec2 p = u*vec2(16./9.,1.)*26.; vec2 c = floor(p); float h = hash(c); vec2 a = vec2(hash(c+4.),hash(c+9.))*.7-.35; return step(.8,h)*smoothstep(low,low+.25,u.y)*smoothstep(.05,.015,length(fract(p)-.5-a))*(.35+.5*noise(vec3(c, T*.8))); }

vec3 life(vec2 u){ vec3 c; LIFE return c; }
void main(){ vec2 u = (gl_FragCoord.xy/R-.5)*C+.5; o = vec4(life(u) + (hash(gl_FragCoord.xy)-.5)/255., 1.); }
