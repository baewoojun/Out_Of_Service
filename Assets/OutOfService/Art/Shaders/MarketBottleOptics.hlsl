// Clear PET and water share one camera opaque copy; bottle curvature determines the
// displacement, including narrower airspace and the meniscus under the shoulder.
half4 BottleTransmission(InputData input, float height, half3 tint)
{
    half facing=saturate(dot(input.normalWS,input.viewDirectionWS));
    half grazing=1-facing;
    half edge=grazing*grazing;
    half filled=1-smoothstep(.897,.906,height);
    half heel=1-smoothstep(.025,.115,height);
    half meniscus=1-smoothstep(.001,.010,abs(height-.902));
    SurfaceData surface=(SurfaceData)0;
    surface.albedo=half3(.022,.030,.032)*(filled*(.29+edge*.86+heel*.38)+meniscus*.48);
    surface.alpha=1;surface.smoothness=_Smoothness;surface.occlusion=1;
    half3 light=UniversalFragmentPBR(input,surface).rgb;
    float2 uv=input.normalizedScreenSpaceUV;
    float2 slope=TransformWorldToViewDir(input.normalWS).xy;
    float pixelHeight=min(1100.0,rcp(max(length(float2(ddx(height),ddy(height))),.0009)));
    float dist=(.015+filled*.075)*pixelHeight*(_RefractionPixels/8.0);
    float2 offset=float2(slope.x,slope.y*(.56+meniscus*.36))*dist/_ScaledScreenParams.xy;
    half3 behind=SampleSceneColor(saturate(uv-offset));
    half3 transmission=tint*lerp(half3(1,1,1),half3(.910,.968,.980),filled);
    half fresnel=.025+.58*pow(grazing,4);
    half3 through=behind*transmission*(1-fresnel)*(1-edge*_EdgeLoss*.6);
    half coverage=saturate(.68+edge*_EdgeOpacity);
    return half4((through+light)*coverage,coverage);
}

