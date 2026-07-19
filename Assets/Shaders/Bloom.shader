Shader "Hidden/YJBloom"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        sampler2D _BloomTex;
        float _Threshold;
        float _Intensity;
        float _BlurSize;
        float4 _Dir;

        struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
        v2f vert (appdata_img v)
        {
            v2f o;
            o.pos = UnityObjectToClipPos(v.vertex);
            o.uv = v.texcoord;
            return o;
        }
        ENDCG

        // Pass 0: prefilter (밝은 부분만 추출)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float b = max(c.r, max(c.g, c.b));
                float f = saturate((b - _Threshold) / max(0.0001, 1.0 - _Threshold));
                return c * f;
            }
            ENDCG
        }

        // Pass 1: 방향성 블러 (9-tap)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                float2 d = _Dir.xy * _MainTex_TexelSize.xy * _BlurSize;
                fixed4 sum = tex2D(_MainTex, i.uv) * 0.227;
                sum += tex2D(_MainTex, i.uv + d * 1.0) * 0.194;
                sum += tex2D(_MainTex, i.uv - d * 1.0) * 0.194;
                sum += tex2D(_MainTex, i.uv + d * 2.0) * 0.121;
                sum += tex2D(_MainTex, i.uv - d * 2.0) * 0.121;
                sum += tex2D(_MainTex, i.uv + d * 3.0) * 0.054;
                sum += tex2D(_MainTex, i.uv - d * 3.0) * 0.054;
                return sum;
            }
            ENDCG
        }

        // Pass 2: 합성
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                fixed4 b = tex2D(_BloomTex, i.uv);
                return c + b * _Intensity;
            }
            ENDCG
        }
    }
    Fallback Off
}
