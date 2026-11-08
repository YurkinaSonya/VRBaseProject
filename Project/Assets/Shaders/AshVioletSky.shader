Shader "VRTextInput/Ash Violet Sky"
{
    Properties
    {
        _TopColor ("Top", Color) = (0.055, 0.044, 0.075, 1)
        _BottomColor ("Bottom", Color) = (0.14, 0.12, 0.17, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Attributes
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            half4 _TopColor, _BottomColor;
            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.position = UnityObjectToClipPos(input.vertex);
                output.direction = input.vertex.xyz;
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float height = smoothstep(0.0, 1.0, normalize(input.direction).y * 0.5 + 0.5);
                return half4(lerp(_BottomColor.rgb, _TopColor.rgb, height), 1);
            }
            ENDCG
        }
    }
}
