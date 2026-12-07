Shader "MyGame/OilyConcretePillarURP"
{
 Properties
 {
  _TopMap ("Oily top", 2D) = "white" {}
  _SideMap ("Dry concrete", 2D) = "white" {}
  _TopSmoothness ("Top smoothness", Range(0,1)) = 0.82
  _SideSmoothness ("Side smoothness", Range(0,1)) = 0.18
  _Tint ("Tint", Color) = (1,1,1,1)
  [HideInInspector] _Cull ("Cull", Float) = 2
 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass
  {
   Name "ForwardLit"
   Tags { "LightMode"="UniversalForwardOnly" }
   Cull Back
   ZWrite On
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile _ _ADDITIONAL_LIGHTS
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_TopMap); SAMPLER(sampler_TopMap);
   TEXTURE2D(_SideMap); SAMPLER(sampler_SideMap);
   CBUFFER_START(UnityPerMaterial)
    float4 _TopMap_ST;
    float4 _SideMap_ST;
    half4 _Tint;
    half _TopSmoothness;
    half _SideSmoothness;
   CBUFFER_END
   struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
   struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; half top : TEXCOORD3; float4 shadowCoord : TEXCOORD4; half fog : TEXCOORD5; };
   Varyings vert(Attributes v)
   {
    Varyings o = (Varyings)0;
    VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
    o.positionCS = p.positionCS;
    o.positionWS = p.positionWS;
    o.normalWS = TransformObjectToWorldNormal(v.normalOS);
    o.uv = v.uv;
    o.top = step(0.7, normalize(v.normalOS).y);
    o.shadowCoord = GetShadowCoord(p);
    o.fog = ComputeFogFactor(p.positionCS.z);
    return o;
   }
   half4 frag(Varyings i) : SV_Target
   {
    half top = step(0.5, i.top);
    half3 dry = SAMPLE_TEXTURE2D(_SideMap, sampler_SideMap, TRANSFORM_TEX(i.uv, _SideMap)).rgb;
    half3 oil = SAMPLE_TEXTURE2D(_TopMap, sampler_TopMap, TRANSFORM_TEX(i.uv, _TopMap)).rgb;
    SurfaceData s = (SurfaceData)0;
    s.albedo = lerp(dry, oil, top) * _Tint.rgb;
    s.alpha = 1;
    s.metallic = 0;
    s.smoothness = lerp(_SideSmoothness, _TopSmoothness, top);
    s.normalTS = half3(0,0,1);
    s.occlusion = 1;
    InputData d = (InputData)0;
    d.positionWS = i.positionWS;
    d.normalWS = normalize(i.normalWS);
    d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
    d.shadowCoord = i.shadowCoord;
    d.bakedGI = SampleSH(d.normalWS);
    d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
    d.shadowMask = half4(1,1,1,1);
    d.fogCoord = i.fog;
    half4 c = UniversalFragmentPBR(d, s);
    c.rgb = MixFog(c.rgb, i.fog);
    return c;
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
 Fallback "Universal Render Pipeline/Lit"
}
