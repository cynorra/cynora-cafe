// Soft cartoon lighting: wrapped two-tone light with cool shadows.
// Lives under Resources so player builds always include it.
Shader "TarlaKafe/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Texture", 2D) = "white" {}
        _Glow ("Glow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Soft fullforwardshadows addshadow
        #pragma multi_compile_instancing

        sampler2D _MainTex;
        fixed4 _Color;
        half _Glow;

        struct Input { float2 uv_MainTex; };

        half4 LightingSoft(SurfaceOutput s, half3 lightDir, half atten)
        {
            half wrap = dot(s.Normal, lightDir) * 0.5 + 0.5;
            half lit = smoothstep(0.42, 0.82, wrap) * smoothstep(0.0, 0.9, atten);
            half3 tone = lerp(half3(0.05, 0.05, 0.13), half3(0.60, 0.57, 0.50), lit);
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * tone;
            c.a = s.Alpha;
            return c;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Emission = c.rgb * _Glow;
            o.Alpha = c.a;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
