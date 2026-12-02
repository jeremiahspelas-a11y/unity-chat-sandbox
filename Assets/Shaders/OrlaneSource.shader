Shader "Orlane/SourceSurface" {
 Properties { _ImportedPBR("Imported material enabled",Float)=0 _BaseMap("Imported color",2D)="white"{} _RoughnessMap("Imported roughness",2D)="white"{} _NormalMap("Imported normal",2D)="bump"{} _DetailTex("Shared material detail (RGB albedo, A roughness)",2D)="white"{} _Style("Surface style",Float)=1 _Glossiness("Smoothness",Range(0,1))=.12 }
 SubShader {
  Tags { "RenderType"="Opaque" } LOD 200 Cull Off
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows vertex:vert
  #pragma target 3.0
  struct Input { float3 worldPos; float3 worldNormal; float4 tint; float2 uv_BaseMap; INTERNAL_DATA };
  sampler2D _DetailTex,_BaseMap,_RoughnessMap,_NormalMap; float _ImportedPBR;
  float _Style,_Glossiness;
  void vert(inout appdata_full v,out Input o){UNITY_INITIALIZE_OUTPUT(Input,o);o.tint=v.color;}
  float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
  float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
  void surf(Input i,inout SurfaceOutputStandard o){
   float3 n=abs(WorldNormalVector(i,float3(0,0,1))),p=i.worldPos;
   float2 q=n.y>max(n.x,n.z)?p.xz:(n.x>n.z?p.zy:p.xy);
   float v=1;
   if(_Style<1.5){float board=floor(q.x*5.5);float seam=smoothstep(.012,.045,frac(q.x*5.5));float grain=noise(float2(q.x*83,q.y*4))+noise(float2(q.x*154,q.y*8));v=(.88+.14*hash(float2(board,0))+.09*(grain-1))*(.67+.33*seam);}
   else if(_Style<2.5){float row=floor(q.y*4.8);float2 s=float2(q.x*3.1+fmod(row,2)*.5,q.y*4.8);float e=min(frac(s.x),frac(s.y));v=(.76+.24*hash(floor(s)))*(.5+.5*smoothstep(.008,.07,e))*(.86+.20*noise(q*58));}
   else if(_Style<3.5){float row=floor(q.y*4);float2 s=float2(q.x*2.9+fmod(row,2)*.5,q.y*4);float2 f=frac(s);float e=min(min(f.x,1-f.x),min(f.y,1-f.y));v=lerp(.42,.78+.25*hash(floor(s)),smoothstep(.025,.085,e))*(.84+.25*noise(q*67));}
   else if(_Style<4.5){v=.86+.10*sin(q.x*180)*sin(q.y*180)+.10*noise(q*23);}
   else if(_Style<5.5){v=.75+.18*noise(q*80);o.Metallic=.55;}
   else if(_Style<6.5){v=.66+.18*noise(q*3);o.Emission=i.tint.rgb*.11;}
   else if(_Style<7.5){v=.64+.36*noise(float2(q.x*105,q.y*9));}
   else if(_Style<8.5){v=.93+.07*noise(q*8);}
   else if(_Style<9.5){v=.95+.05*noise(q*5);}
   else {v=.4+.10*noise(q*15);}
   float4 detail=tex2D(_DetailTex,q*.75);
   o.Albedo=max(.002,i.tint.rgb*v*detail.rgb);
   o.Occlusion=lerp(.45,1,saturate(i.tint.a));
   o.Smoothness=min(_Glossiness,1-detail.a);o.Alpha=1;
   if(_ImportedPBR>.5){float2 uv=i.uv_BaseMap; float3 albedo=tex2D(_BaseMap,uv).rgb; o.Albedo=albedo*lerp(1,i.tint.rgb,(_Style>7.5&&_Style<9.5)?.12:.72);o.Smoothness=1-tex2D(_RoughnessMap,uv).r;o.Normal=UnpackNormal(tex2D(_NormalMap,uv));
      if(_Style>1.5&&_Style<2.5){
       // Wooden shingles: use original roof-aligned UVs, staggered courses and real timber grain.
       float row=floor(uv.y*6.5);
       float2 sh=float2(uv.x*5.2+fmod(row,2)*.5,uv.y*6.5);
       float2 f=frac(sh);float seam=min(min(f.x,1-f.x),f.y);
       float variation=.82+.25*hash(floor(sh));
       float edge=lerp(.56,1,smoothstep(.008,.055,seam));
       float woodGrain=dot(albedo,float3(.2126,.7152,.0722));
       o.Albedo=lerp(float3(.19,.115,.075),float3(.43,.29,.17),woodGrain)*variation*edge;
       o.Normal=normalize(float3(o.Normal.xy*.35,o.Normal.z));
       o.Smoothness=min(.13,o.Smoothness);
      }
      if(_Style>10.5){
       float grain=dot(albedo,float3(.2126,.7152,.0722));
       o.Albedo=lerp(float3(.19,.115,.075),float3(.43,.29,.17),grain);
       o.Normal=normalize(float3(o.Normal.xy*.35,o.Normal.z));o.Smoothness=min(.13,o.Smoothness);
      }
      if(_Style>3.5&&_Style<4.5){o.Albedo=albedo*lerp(.45,i.tint.rgb*1.8,.85);o.Normal=normalize(float3(o.Normal.xy*.45,o.Normal.z));o.Smoothness=min(.08,o.Smoothness);}
      if(_Style>8.5&&_Style<9.5){
       float mineral=saturate(dot(albedo,float3(.2126,.7152,.0722)));
       o.Albedo=lerp(float3(.65,.61,.54),float3(.88,.85,.77),mineral);
       o.Normal=normalize(float3(o.Normal.xy*.28,o.Normal.z));
       o.Occlusion=lerp(.82,1,saturate(i.tint.a));o.Smoothness=min(.10,o.Smoothness);
      }}
  }
  ENDCG
 } FallBack "Diffuse"
}
