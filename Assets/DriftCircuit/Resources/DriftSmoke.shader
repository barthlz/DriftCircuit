Shader "DriftCircuit/TireSmoke" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Input {float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0;};
   struct Output {float4 vertex:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0;};
   Output vert(Input v) { Output o; o.vertex=TransformObjectToHClip(v.vertex.xyz); o.color=v.color; o.uv=v.uv; return o; }
   half4 frag(Output i):SV_Target { i.color.a *= pow(saturate(1-length(i.uv*2-1)),1.4); return i.color; }
   ENDHLSL
  }
 }
}
