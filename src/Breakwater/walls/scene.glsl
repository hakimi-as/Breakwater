// A picture that is drawn whole: scene() gives its light. It repeats every 24 seconds.
vec3 aces(vec3 x){ return clamp((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14),0.,1.); }
vec3 shot(vec2 f){ return pow(aces(max(scene(f/R,(2.*f-R)/R.y,mod(T,24.)),0.)), vec3(1./2.2)); }
void main(){ vec2 f = gl_FragCoord.xy; vec3 c = .5*(shot(f+vec2(.25,.25))+shot(f-vec2(.25,.25)));
  o = vec4(max(c, vec3(.0235,.0275,.0353)) + (hash(f)+hash(f+71.7)-1.)*1.6/255., 1.); }
