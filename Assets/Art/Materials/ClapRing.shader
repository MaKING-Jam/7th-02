// 박수 파동의 원 선. 가운데에서 생긴 선이 바깥으로 계속 흘러가고, 끝에 가까워지면 흐려짐.
// 어두운 곳에서도 보이도록 조명 영향 없음. 값은 ClapWave가 매 프레임 넣어 줌.
Shader "Curtain Call/Clap Ring"
{
    Properties
    {
        [HideInInspector] _MainTex ("Sprite Texture", 2D) = "white" {}
        _FillAlpha ("바깥쪽 띠 진하기", Range(0, 1)) = 0.07
        [HideInInspector] _Travel ("맨 앞 선이 간 거리 (1 = 최대 반경)", Float) = 1
        [HideInInspector] _Spacing ("선 간격 (1 = 최대 반경)", Float) = 0.33
        [HideInInspector] _HalfWidth ("선 두께의 절반 (1 = 최대 반경)", Float) = 0.004
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    struct Attributes
    {
        float3 positionOS : POSITION;
        half4 color : COLOR;
        float2 uv : TEXCOORD0;
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        half4 color : COLOR;
        float2 fromCenter : TEXCOORD0;
    };

    float _FillAlpha;
    float _Travel;
    float _Spacing;
    float _HalfWidth;

    Varyings Vert(Attributes v)
    {
        Varyings o;
        o.positionCS = TransformObjectToHClip(v.positionOS);
        o.color = v.color;
        o.fromCenter = v.uv * 2.0 - 1.0;
        return o;
    }

    half4 Frag(Varyings i) : SV_Target
    {
        float d = length(i.fromCenter);
        float pixel = max(fwidth(d), 1e-5);

        // 맨 앞 선 뒤로 같은 간격을 두고 따라오는 선들 중 가장 가까운 선까지의 거리
        float index = max(0.0, round((_Travel - d) / _Spacing));
        float toLine = abs(_Travel - index * _Spacing - d);
        float ring = saturate((_HalfWidth - toLine) / pixel + 0.5);
        ring *= 1.0 - smoothstep(0.75, 1.0, d);

        // 퍼진 범위의 바깥쪽을 옅게 채우는 띠
        float front = min(_Travel, 1.0);
        float inside = saturate((front - d) / pixel + 0.5);
        float fill = _FillAlpha * inside * smoothstep(0.6, 1.0, d / max(front, 1e-4));

        return half4(i.color.rgb, i.color.a * max(ring, fill));
    }
    ENDHLSL

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
