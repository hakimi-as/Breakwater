// A picture that is drawn whole: scene() gives its light. It repeats every 24 seconds.
float3 aces(float3 x){ return clamp((x*(2.51*x+.03))/(x*(2.43*x+.59)+.14),0.,1.); }
float3 shot(float2 f){ return pow(aces(max(scene(f/R,(2.*f-R)/R.y,wrap(T,24.)),0.)), ((float3)(1./2.2))); }
float4 main(float4 at : SV_Position) : SV_Target { float2 f = float2(at.x, R.y-at.y); float3 c = .5*(shot(f+float2(.25,.25))+shot(f-float2(.25,.25)));
  return float4(max(c, float3(.0235,.0275,.0353)) + (hash(f)+hash(f+71.7)-1.)*1.6/255., 1.); }
