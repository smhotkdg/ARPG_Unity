// u0.15.0 임팩트 프레임: 화면(월드)을 1~2프레임 흑백 반전. 흰색으로 그리면 결과 = 1 − 바탕색. 정점 알파로 섞는 정도를 정한다.
Shader "Game/InkInvert"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Lighting Off
        Blend OneMinusDstColor OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct a2v { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(a2v v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
            // 결과 = (1−dst)·a + dst·(1−a) → a=1이면 완전 반전
            fixed4 frag(v2f i) : SV_Target { fixed a = tex2D(_MainTex, i.uv).a * i.color.a; return fixed4(a, a, a, a); }
            ENDCG
        }
    }
}
