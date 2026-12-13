Shader "Hidden/BeltainsTools/Outline"
{
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

    // Depth of just the outlined objects, everywhere else is at the far plane
    TEXTURE2D_X_FLOAT(_OutlineMask);
    float4 _OutlineMask_TexelSize;
    // Colours of the outlined objects that have their own, everywhere else has no alpha. NB: not linear, see GetObjectColour
    TEXTURE2D_X(_OutlineColours);

    float4 _Colour; // For objects without their own
    float _Intensity;
    float _Thickness; // Fraction of the viewport's height
    float _MinDepth;
    float _MaxDepth;

    // ---- Edges ----

    struct DepthRange
    {
        float nearest;
        float furthest;
        float2 nearestUV;
    };

    // NB: From height alone, so the outline is equally thick horizontally and vertically
    float GetThicknessInPixels()
    {
        return max(_Thickness * _OutlineMask_TexelSize.w, 1.0);
    }

    // 0 at the camera, 1 at the far plane
    float SampleMaskDepth01(float2 uv)
    {
        float rawDepth = SAMPLE_TEXTURE2D_X_LOD(_OutlineMask, sampler_PointClamp, uv, 0).r;
        if (unity_OrthoParams.w == 0.0)
            return Linear01Depth(rawDepth, _ZBufferParams);
        return LinearDepthToEyeDepth(rawDepth) / _ProjectionParams.z;
    }

    // Returns the depth, and widens the range to include it
    float SampleIntoRange(float2 uv, inout DepthRange range)
    {
        float depth = SampleMaskDepth01(uv);
        range.nearestUV = depth < range.nearest ? uv : range.nearestUV;
        range.nearest = min(range.nearest, depth);
        range.furthest = max(range.furthest, depth);
        return depth;
    }

    // Range of just the one sample
    DepthRange CreateRange(float2 uv)
    {
        DepthRange range;
        range.nearest = SampleMaskDepth01(uv);
        range.furthest = range.nearest;
        range.nearestUV = uv;
        return range;
    }

    // Widen the range with samples spaced evenly around a circle
    void SampleRing(float2 uv, float radiusInPixels, int sampleCount, inout DepthRange range)
    {
        [unroll]
        for (int i = 0; i < sampleCount; i++)
        {
            float2 direction;
            sincos(TWO_PI * i / sampleCount, direction.y, direction.x);
            SampleIntoRange(uv + direction * radiusInPixels * _OutlineMask_TexelSize.xy, range);
        }
    }

    // The colour of the object at the uv, or the default if it doesn't have its own
    float4 GetObjectColour(float2 uv)
    {
        float4 objectColour = SAMPLE_TEXTURE2D_X_LOD(_OutlineColours, sampler_PointClamp, uv, 0);
        if (objectColour.a <= 0.0)
            return _Colour;
    #ifndef UNITY_COLORSPACE_GAMMA
        objectColour.rgb = SRGBToLinear(objectColour.rgb);
    #endif
        return objectColour;
    }

    // NB: The nearest object is the one being outlined, the rest is either the background or an object behind it
    float4 GetOutlineColour(float depthDifference, DepthRange range)
    {
        // NB: Keep max above min, smoothstep is undefined when they're equal
        float edge = smoothstep(_MinDepth, max(_MaxDepth, _MinDepth + 0.0001), depthDifference);
        float4 colour = GetObjectColour(range.nearestUV);
        return float4(colour.rgb, colour.a * _Intensity * edge);
    }

    // 4 samples. Compares depth across both diagonals (Roberts cross)
    float4 FragCross(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

        // Rounded so that the offsets below always land on whole pixels
        float thickness = round(GetThicknessInPixels());
        float2 offsetMin = -floor(thickness * 0.5) * _OutlineMask_TexelSize.xy;
        float2 offsetMax = ceil(thickness * 0.5) * _OutlineMask_TexelSize.xy;

        DepthRange range = CreateRange(input.texcoord + offsetMin);
        float d0 = range.nearest;
        float d1 = SampleIntoRange(input.texcoord + offsetMax, range);
        float d2 = SampleIntoRange(input.texcoord + float2(offsetMax.x, offsetMin.y), range);
        float d3 = SampleIntoRange(input.texcoord + float2(offsetMin.x, offsetMax.y), range);

        return GetOutlineColour(length(float2(d1 - d0, d3 - d2)), range);
    }

    // 9 samples. Depth range of the centre and a ring around it
    float4 FragRing(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

        // NB: Less than a pixel out and the samples wouldn't reach the neighbouring pixels
        float radius = max(GetThicknessInPixels() * 0.5, 1.0);

        DepthRange range = CreateRange(input.texcoord);
        SampleRing(input.texcoord, radius, 8, range);

        return GetOutlineColour(range.furthest - range.nearest, range);
    }

    // 25 samples. As above, with a denser outer ring and another half way out to catch thin parts
    float4 FragDisc(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

        float radius = max(GetThicknessInPixels() * 0.5, 1.0);

        DepthRange range = CreateRange(input.texcoord);
        SampleRing(input.texcoord, radius * 0.5, 8, range);
        SampleRing(input.texcoord, radius, 16, range);

        return GetOutlineColour(range.furthest - range.nearest, range);
    }

    // ---- Object colours ----

    struct ObjectAttributes
    {
        float4 positionOS : POSITION;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct ObjectVaryings
    {
        float4 positionCS : SV_POSITION;
        nointerpolation float4 colour : TEXCOORD0;
        UNITY_VERTEX_OUTPUT_STEREO
    };

    // One byte per channel, red lowest. NB: Must match Outlineable.PackColour
    float4 UnpackColour(uint packedColour)
    {
        return float4(packedColour & 0xFF, (packedColour >> 8) & 0xFF, (packedColour >> 16) & 0xFF, packedColour >> 24) / 255.0;
    }

    float GetEyeDepth(float rawDepth)
    {
        return unity_OrthoParams.w == 0.0 ? LinearEyeDepth(rawDepth, _ZBufferParams) : LinearDepthToEyeDepth(rawDepth);
    }

    ObjectVaryings VertObject(ObjectAttributes input)
    {
        ObjectVaryings output = (ObjectVaryings)0;
        UNITY_SETUP_INSTANCE_ID(input);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

        output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
        output.colour = UnpackColour(unity_RendererUserValue);
        return output;
    }

    float4 FragObject(ObjectVaryings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

        // Keep only what's visible in the mask, as hidden and cut out parts would leave their colour on whatever is behind them
        float maskDepth = GetEyeDepth(LOAD_TEXTURE2D_X(_OutlineMask, uint2(input.positionCS.xy)).r);
        float depth = GetEyeDepth(input.positionCS.z);
        clip(maskDepth * 0.001 - abs(maskDepth - depth));

        return input.colour;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }

        Cull Off
        ZWrite Off
        ZTest Always

        // NB: The order of the composite passes must match PostProcessOutline.EdgeMethodTypes, and the colours pass PostProcessOutlineRendererFeature.k_ColoursPassIndex

        Pass
        {
            Name "Outline Composite (Cross)"

            // Blend over the camera colour, leaving its alpha untouched
            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragCross
            ENDHLSL
        }

        Pass
        {
            Name "Outline Composite (Ring)"

            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragRing
            ENDHLSL
        }

        Pass
        {
            Name "Outline Composite (Disc)"

            Blend SrcAlpha OneMinusSrcAlpha, Zero One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDisc
            ENDHLSL
        }

        Pass
        {
            Name "Outline Colours"

            Blend One Zero

            HLSLPROGRAM
            #pragma vertex VertObject
            #pragma fragment FragObject
            // For the GPU Resident Drawer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }
    }
}
