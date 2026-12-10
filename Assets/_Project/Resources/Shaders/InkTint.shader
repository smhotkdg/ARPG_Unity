// u0.18.0 잉크 물들이기: 흑백 잉크 그림(흰 바탕 + 검은 선)을 원소 색으로.
// 흰색 → _Tint(정점 색), 검은 선 → 그대로 검정, 회색 → 색의 어두운 톤. 알파는 그림 × 정점 알파.
// 같은 흑백 그림 하나로 원소별 회오리·구름·장판을 다 그린다 (색은 fx.json ink.elements).
Shader "Game/InkTint"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Dark ("Gray darkening", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float _Dark;
            struct a2v { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, i.uv);
                float l = dot(t.rgb, float3(0.299, 0.587, 0.114));
                // 0(검정) → 검정, 0.5(회색) → 어두운 색, 1(흰색) → 색
                float3 dark = i.color.rgb * (1 - _Dark);
                float3 c = l < 0.5 ? lerp(float3(0.06, 0.06, 0.06), dark, l * 2) : lerp(dark, i.color.rgb, (l - 0.5) * 2);
                return fixed4(c, t.a * i.color.a);
            }
            ENDCG
        }
    }
}
