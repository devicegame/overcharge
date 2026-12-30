#!/usr/bin/env python3
# the game's .shader files + our own lighting library -> GLSL 450 (DXC, spirv-cross); writes gl/*.glsl and gl/shaders.txt (states, defaults)
import re,os,subprocess,glob,hashlib
from concurrent.futures import ThreadPoolExecutor
H=os.path.dirname(os.path.abspath(__file__)); D=os.path.join(os.path.dirname(H),'Assets','Overcharge','Resources','Shaders'); DXC=os.environ.get('DXC','dxc'); CROSS=os.environ.get('SPIRV_CROSS','spirv-cross'); OUT=H+'/gl'; LIB=H+'/shaderlib'
KW=['_MAIN_LIGHT_SHADOWS_CASCADE','_SHADOWS_SOFT','_SCREEN_SPACE_OCCLUSION','_ADDITIONAL_LIGHTS']
bad=0
def run(sh,nm,code,st,entry):
    global bad
    f=f'{OUT}/{sh}_{nm}_{st}'; src=('#define SHADER_STAGE_VERTEX 1\n' if st=='vs' else '#define SHADER_STAGE_FRAGMENT 1\n')+'#define UNITY_REVERSED_Z 1\n'+''.join(f'#define {k} 1\n' for k in KW if k in code)+code
    incs=''.join(open(x).read() for x in sorted(glob.glob(D+'/*.hlsl')+glob.glob(LIB+'/**/*.hlsl',recursive=True))); h=hashlib.md5((src+incs+'b').encode()).hexdigest(); os.makedirs(H+'/obj_sh',exist_ok=True); t=f'{H}/obj_sh/{sh}_{nm}_{st}'
    if os.path.exists(t+'.md5') and open(t+'.md5').read()==h and os.path.exists(f+'.glsl'): return
    open(t+'.hlsl','w').write(src); r=subprocess.run([DXC,'-nologo','-spirv','-fspv-target-env=vulkan1.1','-O3','-T',st+'_6_0','-E',entry,'-HV','2018','-I',LIB,'-I',D,'-Wno-conversion','-Fo',t+'.spv',t+'.hlsl'],capture_output=True,text=True)
    if r.returncode: print('DXC',f,r.stderr[:1500]); bad+=1; return
    r=subprocess.run([CROSS,t+'.spv','--version','450','--no-es','--no-420pack-extension','--output',f+'.glsl'],capture_output=True,text=True)
    if r.returncode: print('CROSS',f,r.stderr[:800]); bad+=1; return
    g=open(f+'.glsl').read(); g=re.sub(r'\bout_var_(?!SV_)(\w+)',r'vary_\1',g) if st=='vs' else re.sub(r'\bin_var_(?!SV_)(\w+)',r'vary_\1',g); g=re.sub(r'layout\(binding = \d+, std140\)','layout(std140)',g); g=re.sub(r'layout\(binding = \d+\) uniform','uniform',g); g=re.sub(r'layout\(location = \d+\) in (\w+) in_var_(\w+);',lambda m: f"layout(location = {dict(POSITION=0,NORMAL=1,TANGENT=2,TEXCOORD0=3,TEXCOORD1=4,COLOR=5,TEXCOORD4=6,TEXCOORD5=7,TEXCOORD6=8)[m.group(2)]}) in {m.group(1)} in_var_{m.group(2)};",g); open(f+'.glsl','w').write(g); open(t+'.md5','w').write(h)
def main():
    jobs=[]; meta=[]
    for sh in sorted(glob.glob(D+'/*.shader')):
        n=os.path.basename(sh)[:-7]
        if n=='GodRays': continue
        t=open(sh).read(); q=(re.findall(r'"Queue" = "([\w+-]+)"',t) or ['Geometry'])[0]; m=re.match(r'(\w+?)([+-]\d+)?$',q); qn={'Background':1000,'Geometry':2000,'AlphaTest':2450,'Transparent':3000}[m.group(1)]+int(m.group(2) or 0); meta.append(f'S {n} {qn}')
        for m in re.finditer(r'(_\w+)\s*\(\s*"[^"]*"\s*,\s*([^)]*(?:\([^)]*\))?[^)]*)\)\s*=\s*(\([^)]*\)|[-\d.]+)',t): meta.append('D '+m.group(1)+' '+('C ' if m.group(2).strip()=='Color' else 'V ')+' '.join(x.strip() for x in m.group(3).strip('()').split(',')))
        for m in re.finditer(r'(_\w+)\s*\(\s*"[^"]*"\s*,\s*2D\s*\)\s*=\s*"(\w*)"',t): meta.append(f'T {m.group(1)} {m.group(2)}')
        for m in re.finditer(r'HLSLPROGRAM(.*?)ENDHLSL',t,re.S):
            c=m.group(1); head=t[:m.start()]; head=head[head.rfind('Pass'):]; nm=(re.findall(r'Name "(\w+)"',head) or ['Main'])[-1]
            if nm=='DepthOnly': continue
            pv=re.search(r'#pragma vertex (\w+)',c).group(1); pf=re.search(r'#pragma fragment (\w+)',c).group(1); g=lambda k,d: (re.findall(k+r' (\[?\w+\]?)',head) or [d])[-1]
            meta.append(f"P {nm} cull={g('Cull','Back')} zwrite={g('ZWrite','On')} ztest={g('ZTest','LEqual')} blend={(re.findall(r'Blend (.?_?\w+.?) ',head) or ['None'])[-1]}")
            kws=c; c=re.sub(r'#pragma (vertex|fragment|target|multi_compile\w*).*','',c); c='//'+' '.join(k for k in KW if k in kws)+'\n'+c; jobs+=[(n,nm,c,'vs',pv),(n,nm,c,'ps',pf)]
    with ThreadPoolExecutor(4) as ex: list(ex.map(lambda j: run(*j),jobs))
    open(OUT+'/shaders.txt','w').write('\n'.join(meta)+'\n'); print(len(jobs),'stages',bad,'failed')
main()
