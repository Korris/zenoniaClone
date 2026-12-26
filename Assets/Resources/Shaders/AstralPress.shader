Shader "ZenoniaProto/AstralPress"
{
 Properties { [PerRendererData] _MainTex("Art",2D)="white" {} _Press("Layer time opacity phase",Vector)=(0,0,0,0) }
 SubShader {
 Tags {"Queue"="Transparent" "RenderType"="Transparent"}
 Cull Off ZWrite Off Lighting Off
 Blend One OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _Press;
 struct v2f {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
 v2f vert(float4 v:POSITION,float2 uv:TEXCOORD0)
 {
    v2f o;
    if(_Press.x==7) { v.y+=uv.y*36; uv.y*=1+36.0/110; }
    o.pos=UnityObjectToClipPos(v);
    o.uv=uv;
    return o;
 }
 float lineAt(float d,float w) { return 1-smoothstep(w*.25,w,abs(d)); }
 float star(float2 p) {return saturate(1-length(p)-9*min(abs(p.x),abs(p.y)));}
 half4 frag(v2f i):SV_Target
 {
    float mode=_Press.x,t=_Press.y,k=_Press.w;
    float2 p=i.uv*2-1;
    float r=length(p),a=atan2(p.y,p.x+.00001);
    float3 amber=float3(1,.47,.036),gold=float3(1,.84,.36),ice=float3(.02,.76,1);
    float3 c=0;
    if(mode==7)
    {
        // The upper housing slides down onto the cog. Leave the cog's pivot fixed.
        float2 uv=i.uv;
        float seam=.414;
        float shift=k*.31;
        if(uv.y>seam) { uv.y-=shift; if(uv.y<=seam) discard; }
        if(uv.y>1) discard;
        half4 art=tex2D(_MainTex,uv);
        float d=length((uv-float2(.502,.57))*float2(.716,1));
        art.rgb+=ice*exp(-17*d)*(.79+.45*sin(t*21))+gold*lineAt(uv.y-seam,.028)*k;
        return half4(art.rgb*art.a,art.a)*_Press.z;
    }
    if(mode==0)
    {
        float q=cos(12*(a+.42*min(t,1.2)));
        float teeth=step(.22,q);
        float edge=abs(r-.704-.13*teeth);
        float cog=lineAt(edge,.021)+lineAt(q-.22,.24)*lineAt(r-.769,.095);
        float band=smoothstep(.465,.49,r)*step(r,.704+.13*teeth);
        float metal=cog+lineAt(r-.49,.014)+lineAt(r-.85,.006);
        float glow=exp(-edge*37)+exp(-abs(r-.49)*30);
        c=amber*(metal+glow*.52+band*.31)+gold*metal*.65;
        c+=ice*(lineAt(r-.242,.019)+lineAt(r-.19,.014)*step(0,cos(a*8-t*4))+exp(-r*9));
        c+=star(p*3)*2;
        c+=gold*lineAt(r-.58,.04)*pow(saturate(cos(a*12+t*6)),16);
        c*=1-.53*saturate(k*2);
    }
    else if(mode==1)
    {
        float y=p.y+.22*p.x;
        float phi=atan2(y,p.x+.0001);
        float d=abs(length(float2(p.x,y))-.78);
        float tail=pow(.5+.5*cos(phi*2-t*9),2);
        c=(amber*exp(-d*27)*2+lineAt(d,.026))*tail;
        c+=gold*lineAt(d-.17,.009)*(.5+.5*sin(phi*4+t*7));
        if(k>0) c+=ice*exp(-r*5)*1.6;
    }
    else if(mode==2)
    {
        float tooth=step(.23,cos(a*10+t*12+k));
        float edge=.68+tooth*.18;
        float mask=step(.31,r)*step(r,edge);
        c=lerp(float3(.28,.08,.015),gold,.41+.4*cos(3*a+t))*mask;
        c+=amber*(lineAt(r-edge,.052)+lineAt(r-.31,.06))+lineAt(r-.55,.036)*.6;
        if(mask>.5) return half4(c,1)*_Press.z;
        c+=gold*star((p-float2(.42,.43))*3);
    }
    else if(mode==3)
    {
        float h=saturate((p.y+.71)*.62);
        float x=p.x/(.65+.6*h);
        float energy=saturate((k+.21)*6);
        float s=pow(saturate(cos(x*30+sin(13*x))),16);
        float bars=s+pow(saturate(cos(x*43)),30)*.36;
        float beam=bars*(.69+.27*cos(h*7-t*20+x*67))+energy*.4;
        c=lerp(gold,ice*2,energy)*beam*(1-h)*smoothstep(-.75,-.69,p.y)*saturate(5-5*abs(x));
    }
    else if(mode==4)
    {
        float d=max(abs(p.x+.27*p.y),abs(p.y-.22*p.x)*.9)+.23*abs(p.x-p.y)+.11*sin(a*3+k)*r;
        if(d>.74) discard;
        c=lerp(float3(.17,.115,.14),float3(.48,.39,.33),step(.13,p.y+.5*p.x));
        c+=gold*lineAt(d-.66,.115)*saturate(-p.y+.38)+ice*lineAt(d-.62,.09)*saturate(p.y)*.6;
        return half4(c,1)*_Press.z;
    }
    else if(mode==5)
    {
        p.y=(p.y+.453)*.66;
        r=length(p);
        a=atan2(p.y,p.x+.00001);
        float fan=pow(saturate(cos(29*a+2*sin(a*7))),9);
        float ray=pow(saturate(cos(19*a+sin(a*11))),18);
        float burst=exp(-r*11)*(1.85+.4*sin(30*k));
        float fade=saturate(1-r*1.13)*smoothstep(-.31,-.08,p.y);
        c=(ice*(fan*2+burst)+gold*(ray*2.3+burst*.68)+burst*.32)*fade;
        c+=ice*lineAt(r-.39,.024)*saturate(1-k*7);
    }
    else
    {
        [unroll] for(int j=0;j<16;j++)
        {
            float u=frac(t*.94+j*.381);
            float2 pos=float2(.83*sin(j*5.1+t),u*1.75-.91);
            float2 q=p-pos;
            c+=(j%2==0?gold:ice)*(star(q*7)*2+exp(-length(q)*22))*sin(u*3.14);
        }
    }
    float peak=max(c.r,max(c.g,c.b));
    return half4(min(c,1.1),saturate(peak*.8))*_Press.z;
 }
 ENDCG
 }
 }
}
