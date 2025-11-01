Shader "Unlit/FlowerThreadEffect"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Amplitude ("Wave Amplitude", Float) = 0.05
        _Frequency ("Wave Frequency", Float) = 10.0
        _Speed ("Wave Speed", Float) = 2.0
        _MaskHeight ("Mask Height", Float) = 1.0   // how much of the top stays fixed
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;

            float _Amplitude;
            float _Frequency;
            float _Speed;
            float _MaskHeight;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            v2f vert (appdata v)
            {
                v2f o;

                // Base wave
                float wave = sin(v.vertex.y * _Frequency + _Time.y * _Speed) * _Amplitude;

                // Compute mask factor based on Y position
                // Higher Y → closer to 1 (fixed), lower Y → 0 (fully affected)
                float mask = saturate((_MaskHeight - v.vertex.y) / _MaskHeight);

                // Apply masked wave (only affects lower parts)
                v.vertex.x += wave * mask;

                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return tex2D(_MainTex, i.uv);
            }
            ENDHLSL
        }
    }
}
