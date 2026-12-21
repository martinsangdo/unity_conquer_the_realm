Shader "Kingdom/Field"
{
 Properties {
  _Town("Settlement",2D)="white"{}
  _Motion("Animated units",2D)="white"{}
  _Woodland("Woodland",2D)="white"{}
  _Stronghold("Stronghold",2D)="white"{}
  _Grass("Soil",2D)="white"{}
  _Fog("Exploration",2D)="white"{}
 }
 SubShader {
 Pass {
 Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _Town,_Motion,_Grass,_Fog,_Stronghold,_Woodland;
 struct Input {float4 vertex:POSITION;float3 uv:TEXCOORD0;fixed4 color:COLOR;};
 struct Vary {float4 vertex:SV_POSITION;float3 uv:TEXCOORD0;fixed4 color:COLOR;};
 Vary vert(Input v){ Vary o; o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;return o;}
 fixed3 ground(float2 p)
 {
    half3 noise = tex2D(_Grass,p/715).rgb;
    half n=noise.x*.52+noise.y*.32+noise.z*.16;
    half3 c=lerp(half3(.28,.50,.13),half3(.82,.86,.35),n);
    // Tufts, wildflowers and a fine grain stay fixed in world coordinates.
    half scatter=tex2D(_Grass,p/float2(288,187)).y;
    half grove=smoothstep(.51,.70,noise.x);
    c+=half3(.04,.06,-.01)*(scatter-.5)*2;
    c=lerp(c,c*half3(.67,.84,.73),smoothstep(.56,.72,noise.y)*.52);
    c=lerp(c,half3(.98,.92,.53),grove*smoothstep(.77,.87,scatter));
    half trail=abs(p.y-(7900-5800*saturate((p.x-2800)/10100)+sin(p.x*.0013)*178));
    float b=min(abs(p.y-2050),min(abs(p.y-5000),abs(p.y-7950)));
    trail=min(trail,max(b,abs(p.x-8000)-1050));
    c=lerp(c,half3(.79,.6,.34)+.26*(n-.35),1-smoothstep(39,76,trail+23*noise.x));
    float d=abs(p.x-8000);
    if(d<224){
      half3 water=lerp(half3(.055,.41,.59),half3(.22,.78,.82),n*.63+d*.002);
      water+=.18*smoothstep(.64,.85,tex2D(_Grass,p/float2(468,132)+float2(.0,_Time.y*.13)).y);
      float shore=d-200+18*(noise.y-.5);
      c=lerp(water,lerp(half3(.89,.79,.50),c,saturate(shore*.05)),smoothstep(-6,3,shore));
      c+=.27*saturate(1-abs(shore+5)*.18);
      if(b<124){
        c=half3(.64,.37,.17)+.35*(n-.34)+.08*frac(p.x/37);
        if(frac(p.x/37)<.072)c*=.52;
        if(b>109)c=half3(.32,.20,.105);
      }
    }
    return c;
 }
 fixed4 frag(Vary v):SV_Target {
    float2 uv=v.uv.xy;
    float layer=v.uv.z;
    if(layer<.5)return fixed4(ground(uv),1);
    if(layer<1.5)return tex2D(_Town,uv)*v.color;
    if(layer<2.5)return tex2D(_Motion,uv)*v.color;
    if(layer>10.5)return tex2D(_Woodland,uv)*v.color;
    if(layer>8.5)return tex2D(_Stronghold,uv)*v.color;
    float2 a=uv*2-1;
    float d=dot(a,a);
    if(layer<4.5)return fixed4(v.color.rgb,v.color.a*saturate(1-d));
    if(layer<5.5)return v.color;
    if(layer<6.5)return fixed4(v.color.rgb,v.color.a*(1-smoothstep(.72,.98,d))*(.14+.86*smoothstep(.55,.74,d)));
    return fixed4(.04,.095,.17,.9*(1-tex2D(_Fog,uv).r));
 }
 ENDCG
 }
 }
}
