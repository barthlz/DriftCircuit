// Cada partícula chega como um quadrilátero. O shader deixa as bordas transparentes para que o pneu solte uma nuvem com contorno suave.
Shader "DriftCircuit/TireSmoke" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass {
   // O alpha controla quanto da fumaça se mistura à cor da pista que já foi desenhada.
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   struct Input {float4 vertex:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0;};
   struct Output {float4 vertex:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0;};
   // A etapa de vértices leva os cantos da partícula até a tela e repassa a cor e as coordenadas da textura.
   Output vert(Input v) { Output o; o.vertex=TransformObjectToHClip(v.vertex.xyz); o.color=v.color; o.uv=v.uv; return o; }
   // No centro, a distância calculada pelo UV é zero. À medida que ela cresce até a borda, o alpha diminui e o fundo volta a aparecer.
   half4 frag(Output i):SV_Target { i.color.a *= pow(saturate(1-length(i.uv*2-1)),1.4); return i.color; }
   ENDHLSL
  }
 }
}
