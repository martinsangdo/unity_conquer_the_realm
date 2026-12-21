Shader "Kingdom/Field"
{
 Properties {
  _Crossings("Bridge positions and terrain",Vector)=(2050,5000,7950,0)
  _Fortresses("Rival capitals",2D)="white"{}
  _Bosses("Final bosses",2D)="white"{}
  _Attack("Regional attacks",2D)="white"{}
  _Walk("Regional walk cycles",2D)="white"{}
  _Raiders("Regional enemies",2D)="white"{}
  _Buildings("Player buildings",2D)="white"{}
  _Regalia("Player headgear",2D)="white"{}
  _Animals("Regional wildlife",2D)="white"{}
  _Town("Settlement",2D)="white"{}
  _Motion("Animated units",2D)="white"{}
  _Scenery("Regional terrain props",2D)="white"{}
  _Flora("Regional plants",2D)="white"{}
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
 float4 _Crossings, _Bands[3], _Lanes[3], _Squall;
 sampler2D _Attack,_Walk,_Buildings,_Animals,_Regalia;
 sampler2D _Fortresses,_Bosses,_Raiders,_Town,_Motion,_Grass,_Fog,_Stronghold,_Scenery,_Flora;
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
    float region=_Crossings.w;
    if(region>3.5){
      half ember=smoothstep(.78,.96,noise.z)*smoothstep(.6,.8,noise.y);
      c=lerp(half3(.18,.14,.2),half3(.65,.42,.33),n)+ember*half3(.65,.19,.02);
    }else if(region>2.5){
      c=lerp(half3(.43,.60,.73),half3(.99,1,.99),n)+.08*(scatter-.5);
    }else if(region>1.5){
      c=lerp(half3(.10,.33,.34),half3(.54,.73,.32),smoothstep(.28,.7,n))+.08*(scatter-.5);
    }else if(region>.5){
      half ripple=sin(p.y*.044+noise.x*6+p.x*.012);
      c=lerp(half3(.72,.42,.19),half3(1,.88,.52),n)+.035*ripple;
    }
    half trail=abs(p.y-(7900-5800*saturate((p.x-2800)/10100)+sin(p.x*.0013)*178));
    float2 q=_Crossings.x>.5?p.yx:p;
    float nearest=50000, b=0, gap=0, halfWidth=0;
    [unroll] for(int i=0;i<3;i++){
      float4 band=_Bands[i];
      float distanceToBank=abs(q.x-band.x)-band.y;
      if(band.w>.5&&distanceToBank<nearest){
        nearest=distanceToBank;
        float3 offsets=abs(q.y-_Lanes[i].xyz);
        b=min(offsets.x,min(offsets.y,offsets.z));
        gap=band.z;
        halfWidth=band.y;
      }
    }
    bool classic=_Crossings.y>.5;
    bool ridge=!classic&&((region>.5&&region<1.5)||(region>2.5&&region<3.5));
    half3 path=region>3.5?half3(.43,.28,.22):region>2.5?half3(.67,.71,.73):
               region>1.5?half3(.53,.45,.30):region>.5?half3(.76,.46,.21):half3(.79,.6,.34);
    trail=min(trail,max(b,nearest-850));
    c=lerp(c,path+.26*(n-.35),1-smoothstep(39,76,trail+23*noise.x));
    if(nearest<55){
      float coast=nearest+18*(noise.y-.5);
      if(ridge){
        // Ridgelines recede at the passes, leaving clear walkable ground.
        float edge=max(nearest,gap-b)+44*(noise.y-.5);
        half strata=frac((-edge+noise.z*111)*.012);
        half rock=.44+.4*n+.20*strata+.28*smoothstep(.83,.97,strata);
        half3 cliff=region>2.5?half3(.43,.55,.70):half3(.72,.34,.18);
        half3 crest=region>2.5?half3(.97,.99,1):half3(1,.73,.37);
        half3 face=lerp(cliff*rock,crest,smoothstep(.55,.9,n)*.94);
        c=lerp(c,face*(.55+.45*smoothstep(0,48,-edge)),1-smoothstep(-7,8,edge));
      }else{
        half3 water=lerp(half3(.055,.41,.59),half3(.22,.78,.82),n*.63+(nearest+halfWidth)*.002);
        if(region>3.5&&!classic){
          half heat=smoothstep(.28,.82,n+.08*sin(_Time.y*1.8+scatter*9));
          water=lerp(half3(.37,.065,.026),half3(1,.47,.016),heat);
          water+=half3(.40,.36,.06)*smoothstep(.7,.87,noise.z);
        }else{
          if(region>3.5)water*=half3(.78,.59,.69);
          else if(region>2.5)water=lerp(water,half3(.66,.9,1),.48);
          else if(region>1.5)water*=half3(.82,.91,.69);
          water+=.18*smoothstep(.64,.85,tex2D(_Grass,p/float2(468,132)+float2(.0,_Time.y*.13)).y);
        }
        c=lerp(water,lerp(path+.10,c,saturate(coast*.05)),smoothstep(-6,3,coast));
        c+=.27*saturate(1-abs(coast+5)*.18);
        if(b<gap&&nearest<24){
          bool basalt=region>3.5&&!classic;
          c=(basalt?half3(.32,.29,.34):half3(.64,.37,.17))+.35*(n-.34)+.08*frac(q.x/37);
          if(frac(q.x/37)<.072)c*=.52;
          if(b>gap-15)c=basalt?half3(.89,.55,.12):half3(.32,.20,.105);
        }
      }
    }
    if(_Squall.z>0){
      float dist=length(p-_Squall.xy);
      half wind=tex2D(_Grass,p/float2(480,155)-_Squall.w*float2(.34,.09)).y;
      half3 dust=region>3.5?half3(1,.51,.16):region>2.5?half3(.95,.98,1):
                 region>1.5?half3(.54,.91,.81):region>.5?half3(1,.79,.38):half3(.86,.98,.56);
      c=lerp(c,dust,(1-smoothstep(_Squall.z-90,_Squall.z,dist))*(.08+.35*wind));
      c=lerp(c,dust,.82*(1-smoothstep(4,10,abs(dist-_Squall.z))));
    }
    return c;
 }
 fixed4 frag(Vary v):SV_Target {
    float2 uv=v.uv.xy;
    float layer=v.uv.z;
    if(layer<.5)return fixed4(ground(uv),1);
    if(layer<1.5)return tex2D(_Town,uv)*v.color;
    if(layer<2.5)return tex2D(_Motion,uv)*v.color;
    if(layer>20.5)return tex2D(_Attack,uv)*v.color;
    if(layer>19.5)return tex2D(_Walk,uv)*v.color;
    if(layer>18.5)return tex2D(_Regalia,uv)*v.color;
    if(layer>17.5){
      // Dye blue cloth and green hoods while retaining ink, skin and gold trim.
      fixed4 body=tex2D(_Motion,uv);
      half blue=saturate((body.b-max(body.r,body.g))*5);
      half green=saturate((body.g-body.b)*5)*saturate((body.g-body.r+.025)*10);
      float region=_Crossings.w;
      half3 dye=region>3.5?half3(.65,.25,.19):
                region>2.5?half3(.46,.81,1):
                region>1.5?half3(.73,.34,1):
                region>.5?half3(.08,.95,.91):half3(.26,.87,.36);
      body.rgb=lerp(body.rgb,dye*max(body.g,body.b),max(.72*blue,green));
      return body*v.color;
    }
    if(layer>16.5)return tex2D(_Animals,uv)*v.color;
    if(layer>15.5)return tex2D(_Buildings,uv)*v.color;
    if(layer>14.5)return tex2D(_Flora,uv)*v.color;
    if(layer>13.5)return tex2D(_Fortresses,uv)*v.color;
    if(layer>12.5){
      fixed4 boss=tex2D(_Bosses,uv);
      // The painted atlas has a translucent paper matte below the ink.
      boss.a=smoothstep(.82,.935,boss.a);
      return boss*v.color;
    }
    if(layer>11.5)return tex2D(_Raiders,uv)*v.color;
    if(layer>10.5)return tex2D(_Scenery,uv)*v.color;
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
