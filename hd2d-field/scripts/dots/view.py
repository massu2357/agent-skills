# Draws a place as the camera of the game sees it, with the shading of the game itself (DotCore.hlsl).
import moderngl,sys,pickle
from rule import *
import tiles
from PIL import Image
CORE=open(HERE+'/DotCore.hlsl').read()
HEAD='''#version 410
#define float2 vec2
#define float3 vec3
#define float4 vec4
#define int2 ivec2
#define int3 ivec3
#define int4 ivec4
#define frac fract
#define lerp mix
uniform sampler2D _Pal;uniform usampler2D _Pic,_G0,_G1;uniform sampler2D _Surf;uniform float AT;uniform vec4 _Drift,_Moon,_DotSun,_Lamp[16];uniform ivec4 _Water,_Deep;uniform int LAMPS;uniform vec3 _Eye,_Fwd;uniform vec4 _Man[4];
bool Sunny(vec3 p){for(int i=0;i<4;i++){vec3 s=_DotSun.xyz;vec3 b=_Man[i].xyz;float t=clamp(dot(b-p,s),0.,99.);vec3 d=p+s*t-b;if(length(d*vec3(1,.55,1))<_Man[i].w)return false;}return true;}
ivec4 GroundAt(ivec2 c,bool h){return h?ivec4(texelFetch(_G1,c/2,0)):ivec4(texelFetch(_G0,c,0));}
int SurfaceAt(ivec2 c){return int(texelFetch(_Surf,c,0).r*255.+.5)-8;}
vec4 LampAt(int k){return _Lamp[k];}
'''+CORE+'''
vec4 Ink(ivec2 a){return vec4(texelFetch(_Pal,ivec2(clamp(a.y,0,7),a.x),0).rgb,1);}
'''
VS='''#version 410
in vec3 v;in vec3 n;in vec4 c;uniform mat4 VP;out vec3 w;out vec3 nn;flat out ivec4 k;void main(){w=v;nn=n;k=ivec4(c+.5);gl_Position=VP*vec4(v,1);}'''
FG=HEAD+'''in vec3 w;in vec3 nn;flat in ivec4 k;out vec4 o;void main(){o=Ink(AGround(w,dot(w-_Eye,_Fwd)));}'''
FS=HEAD+'''in vec3 w;in vec3 nn;flat in ivec4 k;out vec4 o;void main(){vec3 g=normalize(cross(dFdx(w),dFdy(w)));if(dot(g,vec3(0,.375,-.927))<0)g=-g;o=Ink(ASolid(w,g,length(nn)>.1?normalize(nn):g,k,dot(w-_Eye,_Fwd)));}'''
VC='''#version 410
in vec3 v;in vec2 uv;in vec4 t;in vec4 c;uniform mat4 VP;uniform float AT;out vec3 w;out vec2 q;out vec4 tt;flat out ivec4 k;void main(){w=v;k=ivec4(c+.5);q=uv;tt=t;
 if(k.w==5)q.x+=t.z*float(int(floor(AT*11.+t.w))%k.z);
 if(k.w==1||k.w==2)w.x+=round(c.y/255.*.10*sin(floor(AT*8.)/8.*1.7+v.x*.4+v.z*.3)*(k.w==1?1.:t.y)*36.)/36.;
 gl_Position=VP*vec4(w,1);}'''
FC=HEAD+'''in vec3 w;in vec2 q;in vec4 tt;flat in ivec4 k;out vec4 o;void main(){vec2 s=q;if(k.w==6)s.y=tt.w+mod(floor(s.y)-tt.w+floor(AT*24.),128.)+.5;
 if(k.w==7){float up=floor(tt.y*tt.x*18.)/18.;s.x+=round(1.3*tt.y*sin(floor(AT*8.)/8.*1.9-up*1.3+tt.w));}
 uvec2 a=texelFetch(_Pic,ivec2(floor(s)),0).rg;if(a.r>200u)discard;o=Ink(ACard(w,ivec2(a),k.x-8,k.w));}'''
def persp(fov,a,n,f):t=1/np.tan(np.radians(fov)/2);return np.array([[t/a,0,0,0],[0,t,0,0],[0,0,(f+n)/(f-n),-2*f*n/(f-n)],[0,0,1,0]])
class View:
    def __init__(s,D,W=1920,H=1080):
        s.W,s.H=W,H;s.g=g=moderngl.create_context(standalone=True,**({'backend':'egl'} if sys.platform=='linux' else {}));s.D=D;g.enable(moderngl.DEPTH_TEST);s.fbo=g.framebuffer([g.texture((W,H),4)],g.depth_renderbuffer((W,H)))
        def tex(a,k,t='f1'):x=g.texture((a.shape[1],a.shape[0]),k,np.ascontiguousarray(a).tobytes(),dtype=t,alignment=1);x.filter=(moderngl.NEAREST,)*2;return x
        G=D['ground'];s.t=dict(_Pal=tex(PAL,3),_Pic=tex(D['atlas'],2,'u1'),_G0=tex(np.stack(G+(G[0],),-1),4,'u1'),_G1=tex(np.stack((lambda q:q+(q[0],))(majority(*G)),-1),4,'u1'),_Surf=tex(tiles.build(),3))
        s.pg,s.ps,s.pc=(g.program(vertex_shader=a,fragment_shader=b) for a,b in((VS,FG),(VS,FS),(VC,FC)))
        q=np.array([[-420,0,-70],[420,0,-70],[420,0,D.get('horizon',130)],[-420,0,-70],[420,0,D.get('horizon',130)],[-420,0,D.get('horizon',130)]],'f4')
        s.floor=g.vertex_array(s.pg,[(g.buffer(q.tobytes()),'3f','v')])
        S=D['solid'];s.solid=g.vertex_array(s.ps,[(g.buffer(S['v'].astype('f4').tobytes()),'3f','v'),(g.buffer(S['n'].astype('f4').tobytes()),'3f','n'),(g.buffer(S['c'].astype('f4').tobytes()),'4f','c')])
        s.cards=[]
        for k in('card','far'):
            C=D[k];n=len(C['v']);i=(np.arange(0,n,4)[:,None]+np.array([0,1,2,0,2,3])).astype('i4');s.cards.append(g.vertex_array(s.pc,[(g.buffer(C[a].astype('f4').tobytes()),f'{m}f',b) for a,b,m in(('v','v',3),('uv','uv',2),('t','t',4),('c','c',4))],g.buffer(i.tobytes())))
    def shot(s,hx,hz,T=3.,pitch=19.5,fov=46.,dist=None,men=(),aim=1.1):
        dist=dist or 30*np.tan(np.radians(14))/np.tan(np.radians(fov/2));p=np.radians(pitch);f=np.array([0,-np.sin(p),np.cos(p)]);eye=np.array([hx,aim,hz])-f*dist;u=np.array([0,np.cos(p),np.sin(p)]);r=np.array([1,0,0]);M=np.eye(4);M[0,:3]=r;M[1,:3]=u;M[2,:3]=f;M[:3,3]=-M[:3,:3]@eye;VP=persp(fov,s.W/s.H,.3,900)@M
        s.fbo.use();s.g.clear(1,0,1);P=s.D['place']
        for i,(k,t) in enumerate(s.t.items()):t.use(i)
        L=np.zeros((16,4),'f4');La=P['lamps'][:16]
        for i,q in enumerate(La):L[i]=q
        Mn=np.zeros((4,4),'f4');Mn[:,1]=-999
        for i,q in enumerate(men):Mn[i]=q
        for pr in(s.pg,s.ps,s.pc):
            def st(n,v):
                if n in pr:pr[n].value=v
            for i,k in enumerate(s.t):st(k,i)
            st('AT',T);st('_Drift',tuple(P['drift'])+(0,));st('_Moon',tuple(P['moon'][:3])+(float(NAME[P['moon'][3]]),));st('_DotSun',tuple(s.D['sun'])+(0,));st('_Water',(NAME[P['water'][0]],P['water'][1],0,0));st('_Deep',(NAME[P['deep'][0]],P['deep'][1],0,0));st('LAMPS',len(La));st('_Eye',tuple(eye));st('_Fwd',tuple(f))
            if '_Lamp' in pr:pr['_Lamp'].write(L.tobytes())
            if '_Man' in pr:pr['_Man'].write(Mn.tobytes())
            if 'VP' in pr:pr['VP'].write(VP.T.astype('f4').tobytes())
        s.floor.render();s.solid.render();[c.render() for c in s.cards]
        return Image.frombytes('RGBA',(s.W,s.H),s.fbo.read(components=4)).transpose(1).convert('RGB')
