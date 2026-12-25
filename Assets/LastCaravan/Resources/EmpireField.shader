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
  _Geography("Land and passages",2D)="white"{}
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
 sampler2D _Attack,_Walk,_Buildings,_Animals,_Regalia,_Geography;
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
      // Cool ash separates warm armor from the terrain.
      half ember=smoothstep(.78,.96,noise.z)*smoothstep(.6,.8,noise.y);
      c=lerp(half3(.48,.56,.64),half3(.79,.84,.86),n)+ember*half3(.12,.07,.02);
    }else if(region>2.5){
      c=lerp(half3(.43,.60,.73),half3(.99,1,.99),n)+.08*(scatter-.5);
    }else if(region>1.5){
      c=lerp(half3(.36,.64,.57),half3(.79,.87,.50),n)+.035*(scatter-.5);
    }else if(region>.5){
      half ripple=sin(p.y*.044+noise.x*6+p.x*.012);
      c=lerp(half3(.72,.42,.19),half3(1,.88,.52),n)+.035*ripple;
    }
    half trail=abs(p.y-(7900-5800*saturate((p.x-2800)/10100)+sin(p.x*.0013)*178));
    float2 q=_Crossings.x>.5?p.yx:p;
    float nearest=50000, b=0, gap=0, halfWidth=0;
    bool shaped=_Crossings.z>.5;
    float4 terrain=tex2D(_Geography,p/float2(16000,10000));
    bool lake=shaped&&region>2.5&&region<3.5&&terrain.b>.75;
    bool ford=shaped&&region>1.5&&region<2.5&&terrain.b>.25;
    if(shaped){
      // Signed distances come from the navigation grid, including in the atlas.
      nearest=(terrain.r*255-128)*4;
      b=(128-terrain.g*255)*4;
      q=terrain.a>.5?p.yx:p;
      halfWidth=300;
      // Fade approach paths into the ground at each landing.
      trail=max(0,b+130)+noise.y*35;
    }else{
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
    }
    bool classic=_Crossings.y>.5;
    bool ridge=!lake&&!classic&&((region>.5&&region<1.5)||(region>2.5&&region<3.5));
    half3 path=region>3.5?half3(.55,.62,.68):region>2.5?half3(.67,.71,.73):
               region>1.5?half3(.70,.60,.40):region>.5?half3(.76,.46,.21):half3(.79,.6,.34);
    if(!shaped)trail=min(trail,max(b,nearest-850));
    half track=1-smoothstep(39,76,trail+23*noise.x);
    if(shaped)track*=1-smoothstep(0,395,nearest+noise.z*90);
    c=lerp(c,path+.26*(n-.35),track);
    if(shaped&&region>3.5){
      float rim=length(p-float2(8100,5000))+65*(noise.x-.5);
      half rock=smoothstep(1140,1270,rim)*(1-smoothstep(1280,1630,rim));
      c=lerp(c,half3(.34,.39,.49)+.27*n,rock);
    }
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
        if(lake){
          float2 seam=abs(frac((p.xy+noise.xy*70)/float2(238,379))-.5);
          half crack=smoothstep(.472,.497,max(seam.x,seam.y));
          water=lerp(half3(.19,.49,.68),half3(.65,.92,.99),n)+.14*crack;
        }else if(region>3.5&&!classic){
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
        if(ford&&b<gap&&nearest<24){
          half stones=smoothstep(.65,.76,scatter);
          c=lerp(half3(.34,.77,.68),half3(.93,.84,.58),.32+stones*.66);
          if(b>gap-23)c=half3(.91,.98,.83);
        }else if(b<gap&&nearest<24){
          bool basalt=region>3.5&&!classic;
          c=(basalt?half3(.48,.55,.64):half3(.64,.37,.17))+.35*(n-.34)+.08*frac(q.x/37);
          if(basalt&&shaped){
            half2 tile=frac((q+float2(55*fmod(floor(q.y/85),2),0))/float2(115,85));
            c=half3(.41,.49,.58)+n*.29;
            if(min(tile.x,tile.y)<.055)c*=.58;
          }else if(frac(q.x/37)<.072)c*=.52;
          if(b>gap-15)c=basalt?half3(.89,.55,.12):half3(.32,.20,.105);
        }
      }
    }
    if(_Squall.z>0){
      float dist=length(p-_Squall.xy);
      half wind=tex2D(_Grass,p/float2(480,155)-_Squall.w*float2(.34,.09)).y;
      half3 dust=region>3.5?half3(1,.51,.16):region>2.5?half3(.95,.98,1):
                 region>1.5?half3(.54,.91,.81):region>.5?half3(1,.79,.38):half3(.86,.98,.56);
      half haze=region>3.5?0.55:1;
      c=lerp(c,dust,haze*(1-smoothstep(_Squall.z-90,_Squall.z,dist))*(.08+.35*wind));
      c=lerp(c,dust,.82*(1-smoothstep(4,10,abs(dist-_Squall.z))));
    }
    return c;
 }
 // Shared by regalia and clothing. Retain the painted shading and bright trim.
 half3 royalBlue(half value)
 {
    return half3(.045,.30,1)*saturate(value*1.55)+half3(.08,.22,.10)*smoothstep(.68,1,value);
 }
 // Workers share the motion sheet with wildlife. Only layer 22 dyes their red cloth.
 fixed4 rivalUniform(fixed4 sprite,bool worker)
 {
    bool fen=_Crossings.w==2;
    if(!fen&&_Crossings.w!=4)return sprite;
    half3 c=sprite.rgb;
    half value=max(c.r,c.b);
    half violet=smoothstep(.012,.115,min(c.r,c.b)-c.g);
    half red=smoothstep(.045,.24,c.r-max(c.g,c.b))*(1-smoothstep(.085,.28,c.g-c.b));
    half mask=fen&&!worker?violet:red;
    // Retain ink outlines, painted folds and highlights across all poses.
    half light=smoothstep(.14,.76,value);
    half3 cloth=fen?lerp(half3(.45,.012,.045),half3(1,.105,.12),light)
                   :lerp(half3(.49,.31,.015),half3(1,.96,.055),light);
    cloth=lerp(cloth,half3(1,.98,.80),.48*smoothstep(.78,1,value));
    sprite.rgb=lerp(c,cloth,mask*smoothstep(.07,.21,value));
    return sprite;
 }
 fixed4 frag(Vary v):SV_Target {
    float2 uv=v.uv.xy;
    float layer=v.uv.z;
    if(layer<.5)return fixed4(ground(uv),1);
    if(layer<1.5)return tex2D(_Town,uv)*v.color;
    if(layer<2.5)return tex2D(_Motion,uv)*v.color;
    if(layer>21.5)return rivalUniform(tex2D(_Motion,uv),true)*v.color;
    if(layer>20.5)return rivalUniform(tex2D(_Attack,uv),false)*v.color;
    if(layer>19.5)return rivalUniform(tex2D(_Walk,uv),false)*v.color;
    if(layer>18.5){
      fixed4 hat=tex2D(_Regalia,uv);
      if(_Crossings.w==2||_Crossings.w==4){
        half3 c=hat.rgb;
        // Recolor the helmet shell and hat fabric. Keep warm metal and gems.
        half value=max(c.r,max(c.g,c.b));
        half trim=smoothstep(.06,.24,c.g-c.b)*smoothstep(.40,.74,c.r);
        half mask=smoothstep(.06,.24,value)*(1-trim)*(1-smoothstep(.66,.95,min(c.r,min(c.g,c.b))));
        hat.rgb=lerp(c,royalBlue(value),mask);
      }
      return hat*v.color;
    }
    if(layer>17.5){
      // Dye blue cloth and green hoods while retaining ink, skin and gold trim.
      fixed4 body=tex2D(_Motion,uv);
      half blue=saturate((body.b-max(body.r,body.g))*5);
      half green=saturate((body.g-body.b)*5)*saturate((body.g-body.r+.025)*10);
      float region=_Crossings.w;
      if(region==2||region==4){
        half cloth=max(blue,green);
        body.rgb=lerp(body.rgb,royalBlue(max(body.g,body.b)),saturate(cloth*1.45));
      }else{
        half3 dye=region>2.5?half3(.46,.81,1):region>.5?half3(.08,.95,.91):half3(.26,.87,.36);
        body.rgb=lerp(body.rgb,dye*max(body.g,body.b),max(.72*blue,green));
      }
      return body*v.color;
    }
    if(layer>16.5)return tex2D(_Animals,uv)*v.color;
    if(layer>15.5)return tex2D(_Buildings,uv)*v.color;
    if(layer>14.5){
      fixed4 plant=tex2D(_Flora,uv);
      if(_Crossings.w==2){
        // Soften only violet foliage and mushroom caps, leaving teal leaves intact.
        half violet=smoothstep(.035,.22,min(plant.r,plant.b)-plant.g);
        half value=dot(plant.rgb,half3(.30,.59,.11));
        plant.rgb=lerp(plant.rgb,lerp(plant.rgb,value.xxx,.48)*.78,violet);
      }
      return plant*v.color;
    }
    if(layer>13.5)return tex2D(_Fortresses,uv)*v.color;
    if(layer>12.5){
      fixed4 boss=tex2D(_Bosses,uv);
      // The painted atlas has a translucent paper matte below the ink.
      boss.a=smoothstep(.82,.935,boss.a);
      return rivalUniform(boss,false)*v.color;
    }
    if(layer>11.5)return rivalUniform(tex2D(_Raiders,uv),false)*v.color;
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
