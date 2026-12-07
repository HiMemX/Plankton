#version 400 core


in vec2 UV1;
in vec2 UV2;
in vec2 UV3;
in vec4 Color;
in vec3 Normal;
flat in int FlagsOut;

in vec2 lightkitUV;
flat in int lightkitidx;
in vec4 lightKitLighting;
in float viewDepth;
in vec2 environmentUV;

out vec4 FragColor;

uniform sampler2D diffuseMap;
uniform sampler2D lightMap;
uniform sampler2D environmentMap;
uniform sampler2D diffuseMap1;
uniform sampler2D blendMap;
uniform sampler2D lightkitLookups[12];
uniform int MaterialOpsFlags;

uniform vec4 ambientScale;
uniform float environmentScale;
// Wii_MaterialSettings has a separate alphaMul parameter. Set it when available.
uniform float alphaMultiplier = 1.0;
// Optional RenderState IDs 1/6/7. Leave disabled until the renderer supplies them.
uniform bool alphaTestEnabled = false;
uniform int alphaCompare = 7;
uniform float alphaReference = 0.0;

bool passesAlphaTest(float alpha)
{
    if (!alphaTestEnabled) return true;
    if (alphaCompare == 0) return false;
    if (alphaCompare == 1) return alpha < alphaReference;
    if (alphaCompare == 2) return alpha == alphaReference;
    if (alphaCompare == 3) return alpha <= alphaReference;
    if (alphaCompare == 4) return alpha > alphaReference;
    if (alphaCompare == 5) return alpha != alphaReference;
    if (alphaCompare == 6) return alpha >= alphaReference;
    return true;
}


uniform int ShaderOpsFlags;
// Wii_ShaderStateOp.uvMapping. -1 preserves the existing UV binding convention.
uniform int gxUvMapping = -1;

// Optional exact inputs for the traced two-stage LightKit + diffuse path.
// -1 leaves alpha in the compatibility path. The pair is raster alpha and K1.a.
uniform vec2 gxKitDiffuseAlpha = vec2(-1.0);
// Resolved GX K0.rgb, or use ambientScale.rgb as a preview approximation.
uniform vec3 gxKitK0 = vec3(-1.0);
uniform int gxDiffuseType = -1;
uniform vec3 gxCoverageRaster = vec3(1.0);
// Optional GX raster RGB for the traced lightmap path. A negative value uses
// the vertex ambient color if present and omits the dynamic light term.
uniform vec3 gxLightmapRaster = vec3(-1.0);

vec2 mappedUV(int shift, vec2 fallback)
{
    if (gxUvMapping < 0) return fallback;
    int index = (gxUvMapping >> shift) & 3;
    if (index == 0) return UV1;
    if (index == 1) return UV2;
    if (index == 2) return UV3;
    return fallback;
}

struct FogInfo{
    vec4 fogColor;
    float start;
    float end;
    int fogMode; // 0 == None, 1 == Linear, etc.
};
uniform FogInfo fog;
// Set from bit 0x08 of the material state op's trailing flags byte.
uniform bool gxMaterialFogEnabled = true;

const int FOG_NONE        = 0;
const int FOG_LINEAR      = 1;
const int FOG_EXPONENTIAL = 2;
const int FOG_EXPONENT2   = 3;
const int FOG_REVERSE_EXP = 4;
const int FOG_REVERSE_EXP2 = 5;

float calculateFogCoordinate(
    float viewDepth)
{
    float fogRange = fog.end - fog.start;

    if (abs(fogRange) < 1e-6)
        return viewDepth >= fog.end ? 1.0 : 0.0;

    return clamp(
        (viewDepth - fog.start) / fogRange,
        0.0,
        1.0
    );
}

float applyFogCurve(float x)
{
    x = clamp(x, 0.0, 1.0);

    switch (fog.fogMode)
    {
        case FOG_LINEAR:
            return x;

        // GX-style exponential curve.
        case FOG_EXPONENTIAL:
            return 1.0 - exp2(-8.0 * x);

        case FOG_EXPONENT2:
            return 1.0 - exp2(-8.0 * x * x);

        case FOG_REVERSE_EXP:
            return exp2(-8.0 * (1.0 - x));

        case FOG_REVERSE_EXP2:
        {
            float reverseX = 1.0 - x;
            return exp2(-8.0 * reverseX * reverseX);
        }

        default:
            return 0.0;
    }
}

float calculateFogFactor(float viewDepth)
{
    if (!gxMaterialFogEnabled || fog.fogMode == FOG_NONE)
        return 0.0;

    float coordinate = calculateFogCoordinate(
        viewDepth
    );

    float factor = applyFogCurve(coordinate);

    return clamp(factor, 0.0, 1.0);
}

bool GetBit(int num, int bit){
    return 1 == ((num >> bit) & 1);
}

void main()
{
    bool useLightMap = (ShaderOpsFlags & 0x02) != 0;
    bool useDiffuseMap = (ShaderOpsFlags & 0x01) != 0;
    //bool useUV3 = GetBit(FlagsOut, 2);
    //bool useUV2 = GetBit(FlagsOut, 3);
    //bool useUV1 = GetBit(FlagsOut, 4);
    bool useVertexColor = (ShaderOpsFlags & 0x40) != 0;
    bool useLightKits = (ShaderOpsFlags & 0x100) != 0;
    bool useEnvironmentMap = (ShaderOpsFlags & 0x04) != 0;
    bool useBlendMap = (ShaderOpsFlags & 0x100000) != 0; // Might be the other way around
    bool useDiffuseMap1 = (ShaderOpsFlags & 0x080000) != 0; // These two

    vec4 diffuseColor = vec4(1,1,1,1);
    vec4 lightMapColor = vec4(1,1,1,1);
    vec4 environmentMapColor = vec4(0,0,0,0);
    vec4 vertexColor = vec4(0,0,0,0);
    vec4 diffuse1Color = vec4(1,1,1,1);
    float blendValue = 0;
    //vec4 normalColor = vec4(1,1,1,1);

    FragColor = vec4(0);
    
    if(useLightMap){
        lightMapColor = texture(lightMap, mappedUV(4, UV2));
    }
    if(useDiffuseMap){
        diffuseColor = texture(diffuseMap, mappedUV(2, UV1));
    }
    if(useDiffuseMap1){
        diffuse1Color = texture(diffuseMap1, mappedUV(2, UV1));
    }
    if (useBlendMap) {
        vec2 fallback = useLightMap ? UV3 : UV2;
        vec2 uv = (ShaderOpsFlags & 0x8000) != 0 ? UV3 : mappedUV(6, fallback);
        blendValue = texture(blendMap, uv).r;
    }

    if(useEnvironmentMap){
        environmentMapColor = texture(environmentMap, environmentUV);
    }


    if (useBlendMap && useDiffuseMap1)
        diffuseColor = mix(diffuseColor, diffuse1Color, blendValue);

    // Ambient and lightmap color affect RGB. Wii alpha uses its own TEV path.
    FragColor.rgb = ambientScale.rgb * diffuseColor.rgb * lightMapColor.rgb;
    FragColor.a = diffuseColor.a * alphaMultiplier;
    if (useVertexColor)
        FragColor.a *= Color.a;

    // A missing LightKit does not turn the GX raster/material color black.
    vec3 lightingFactor = vec3(1.0);
    // Type 0 uses stages 22/39. Type 1 uses 22/37/40 with the same RGB
    // combination and the split diffuse opacity supplied in diffuseColor.a.
    const int kitDiffuseMask = 0x400000 | 0x300000 | 0x8000 | 0x107;
    bool kitDiffuse = (ShaderOpsFlags & kitDiffuseMask) == 0x101
                   && (gxDiffuseType == 0 || gxDiffuseType == 1);
    if (lightkitidx >= 0 && useLightKits) {
        // Static sampler indexing works around driver issues with sampler arrays.
        if(lightkitidx == 0) vertexColor = texture(lightkitLookups[0], lightkitUV);
        else if(lightkitidx == 1) vertexColor = texture(lightkitLookups[1], lightkitUV);
        else if(lightkitidx == 2) vertexColor = texture(lightkitLookups[2], lightkitUV);
        else if(lightkitidx == 3) vertexColor = texture(lightkitLookups[3], lightkitUV);
        else if(lightkitidx == 4) vertexColor = texture(lightkitLookups[4], lightkitUV);
        else if(lightkitidx == 5) vertexColor = texture(lightkitLookups[5], lightkitUV);
        else if(lightkitidx == 6) vertexColor = texture(lightkitLookups[6], lightkitUV);
        else if(lightkitidx == 7) vertexColor = texture(lightkitLookups[7], lightkitUV);
        else if(lightkitidx == 8) vertexColor = texture(lightkitLookups[8], lightkitUV);
        else if(lightkitidx == 9) vertexColor = texture(lightkitLookups[9], lightkitUV);
        else if(lightkitidx == 10) vertexColor = texture(lightkitLookups[10], lightkitUV);
        else if(lightkitidx == 11) vertexColor = texture(lightkitLookups[11], lightkitUV);
        lightingFactor = 2.0 * clamp(lightKitLighting.rgb + vertexColor.rgb, 0.0, 1.0);
    } else if (useVertexColor) {
        lightingFactor = 2.0 * clamp(Color.rgb, 0.0, 1.0);
    }
    bool gxLightmapPath = (uint(ShaderOpsFlags) & ~0x40u) == 0x8006028bu
                       && (gxDiffuseType == -1 || gxDiffuseType == 0 || gxDiffuseType == 1);
    if (gxLightmapPath) {
        // Stage 25 stores RASC + lightmap * K0 in C1. Stage 39 (or
        // stage 37 for split-alpha diffuse) modulates C1 by diffuse at x2.
        vec3 raster = (useVertexColor ? Color.rgb : vec3(0.0));
        if (all(greaterThanEqual(gxLightmapRaster, vec3(0.0))))
            raster = gxLightmapRaster;
        vec3 c1 = clamp(raster + lightMapColor.rgb * (0.5 * ambientScale.rgb), 0.0, 1.0);
        FragColor.rgb = clamp(2.0 * diffuseColor.rgb * c1, 0.0, 1.0);
    } else {
        FragColor.rgb *= lightingFactor;
    }
    if (kitDiffuse && lightkitidx >= 0) {
        // Stage 22 writes C1 = clamp(RASC + TEXC * K0.rgb).
        // Stage 39 writes CPREV = clamp(diffuse.rgb * C1 * 2).
        vec3 k0 = all(greaterThanEqual(gxKitK0, vec3(0.0))) ? gxKitK0 : ambientScale.rgb;
        vec3 c1 = clamp(lightKitLighting.rgb + vertexColor.rgb * k0, 0.0, 1.0);
        FragColor.rgb = clamp(2.0 * diffuseColor.rgb * c1, 0.0, 1.0);
        if (all(greaterThanEqual(gxKitDiffuseAlpha, vec2(0.0)))) {
            float aPrev = clamp(vertexColor.a * gxKitDiffuseAlpha.y, 0.0, 1.0);
            FragColor.a = clamp(aPrev + diffuseColor.a * gxKitDiffuseAlpha.x, 0.0, 1.0);
        }
    }

    // Stages 77/78 use diffuse TEXA for coverage, including on RGB-masked
    // draws. For split textures, diffuseColor.a holds the second image.
    if ((ShaderOpsFlags & 0x400001) == 0x400001) {
        FragColor = vec4(diffuseColor.a * gxCoverageRaster,
                         diffuseColor.a * alphaMultiplier);
    }
    FragColor.rgb = clamp(FragColor.rgb + environmentScale * environmentMapColor.rgb, 0.0, 1.0);

    FragColor.a = clamp(FragColor.a, 0.0, 1.0);
    if (!passesAlphaTest(FragColor.a))
        discard;


    if ((MaterialOpsFlags & 0x08) == 0) return; // Skip fog if the material state op disables it.
    
    float fogFactor = calculateFogFactor(viewDepth);

    vec3 foggedRgb = mix(
        FragColor.rgb,
        fog.fogColor.rgb,
        fogFactor
    );

    FragColor.rgb = foggedRgb;
    

}