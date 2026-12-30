#!/usr/bin/env python3
# packs the game's Resources into one file for the stand-alone runtime: textures become block-compressed with ready mip levels, everything is Brotli-packed
import os,sys,struct,hashlib,pickle,numpy as np,brotli,quicktex,etcpak
from quicktex import RawTexture
from quicktex.s3tc import bc1,bc3,bc4,bc5
from PIL import Image
from concurrent.futures import ProcessPoolExecutor
H=os.path.dirname(os.path.abspath(__file__)); R=os.path.join(os.path.dirname(H),'Assets','Overcharge','Resources'); C=H+'/obj_pak'; os.makedirs(C,exist_ok=True)
RAW,BC1,BC1S,BC3S,BC4,BC5,BC7S,BC7,BYTES=0,1,2,3,4,5,6,7,9
def kind(d,n,im):
    if d=='CharTex': return BC5 if n.endswith('_N') else BC4 if n.endswith('_S') or im.mode=='L' else BC1 if n.endswith('_E') else BC3S if im.mode=='RGBA' else BC1S
    if d=='Tex': return BC5 if n.endswith('_N') else BC1 if n.endswith('_M') else BC7 if n=='noise' else BC1S
    if d=='Sprites' and n in('signs','graffiti'): return BC7S
    if n=='foliage': return BC3S
    return RAW
def lin(a): return np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4)
def srgb(a): return np.where(a<=.0031308,a*12.92,1.055*np.maximum(a,1e-9)**(1/2.4)-.055)
def small(x): return x[1]=='CharTex' and x[2].endswith('_N') and x[2].lower().startswith(SMALL)
def half(a): h,w=a.shape[:2]; return a.reshape(h//2,2,w//2,2,-1).mean((1,3)) if h>1 and w>1 else a
def enc(k,a):
    h,w=a.shape[:2]; p=np.zeros((max(4,h),max(4,w),4),np.uint8); p[:]=a[-1:,-1:]; p[:h,:w]=a; h,w=p.shape[:2]; b=p.tobytes()
    if k in(BC7,BC7S): return etcpak.compress_bc7(b,w,h,None)
    t=RawTexture.frombytes(b,w,h); e={BC1:lambda:bc1.BC1Encoder(12),BC1S:lambda:bc1.BC1Encoder(12),BC3S:lambda:bc3.BC3Encoder(12),BC4:lambda:bc4.BC4Encoder(0),BC5:lambda:bc5.BC5Encoder(0,1)}[k](); return e.encode(t).tobytes()
SMALL=('cit_','thug','rifle','welder','elite')
def one(x):
    path,d,n=x; raw=open(path,'rb').read(); h=hashlib.md5(raw+d.encode()+b'v4'+(b's' if small(x) else b'')).hexdigest(); cf=f'{C}/{h}'
    if os.path.exists(cf): return pickle.load(open(cf,'rb'))
    nm=d+'/'+n
    if path.endswith(('.png','.jpg')):
        im=Image.open(path); k=kind(d,n,im); a=np.asarray(im.convert('RGBA'))[::-1]; H_,W_=a.shape[:2]
        if k==RAW: r=(nm,k,W_,H_,1,a.tobytes())
        else:
            f=a.astype(np.float32)/255; s=k in(BC1S,BC3S,BC7S); cur=f.copy(); out=[]; m=0
            if s: cur[...,:3]=lin(cur[...,:3])
            if a[...,3].min()<255: cur[...,:3]*=np.maximum(cur[...,3:],1e-3)
            if small(x): cur=half(cur); W_//=2; H_//=2
            cov=(f[...,3]>.43).mean()
            while True:
                q=cur.copy()
                if a[...,3].min()<255: q[...,:3]/=np.maximum(q[...,3:],1e-3)
                if s: q[...,:3]=srgb(np.clip(q[...,:3],0,1))
                if k==BC5: v=q[...,:3]*2-1; v/=np.maximum(np.linalg.norm(v,axis=2,keepdims=True),1e-4); q[...,:3]=v*.5+.5
                if m and k==BC3S and .001<cov<.999: # keep the leaf coverage of cut-outs in small mips
                    lo,hi=.2,6.
                    for _ in range(14):
                        mid=(lo+hi)/2
                        if (q[...,3]*mid>.43).mean()<cov: lo=mid
                        else: hi=mid
                    q[...,3]=np.clip(q[...,3]*hi,0,1)
                out.append(enc(k,(np.clip(q,0,1)*255+.5).astype(np.uint8))); m+=1; h2,w2=cur.shape[:2]
                if h2<=4 or w2<=4: break
                cur=half(cur)
            r=(nm,k,W_,H_,m,b''.join(out))
    else: r=(nm,BYTES,0,0,0,raw)
    z=r[5] if path.endswith('.ogg') else brotli.compress(r[5],quality=9,lgwin=22)
    if len(z)>=len(r[5]): z=r[5]
    r=(*r[:5],len(r[5]),z); pickle.dump(r,open(cf,'wb')); return r
if __name__=='__main__':
    L=[]
    for d in sorted(os.listdir(R)):
        if d=='Shaders' or not os.path.isdir(R+'/'+d): continue
        L+=[(f'{R}/{d}/{f}',d,os.path.splitext(f)[0]) for f in sorted(os.listdir(R+'/'+d)) if not f.endswith('.meta')]
    with ProcessPoolExecutor(4) as ex: E=list(ex.map(one,L,chunksize=4))
    for f in sorted(os.listdir(H+'/gl')): b=open(H+'/gl/'+f,'rb').read(); E.append(('gl/'+f,BYTES,0,0,0,len(b),brotli.compress(b,quality=9)))
    for f in sorted(os.listdir(H+'/ek')) if os.path.isdir(H+'/ek') else []: b=open(H+'/ek/'+f,'rb').read(); E.append(('ek/'+f,BYTES,0,0,0,len(b),brotli.compress(b,quality=9)))
    hd=struct.pack('<4sI',b'OCPK',len(E)); off=0
    for n,k,w,h,m,rl,z in E: u=n.encode(); hd+=struct.pack('<H',len(u))+u+struct.pack('<BHHBQII',k,w,h,m,off,len(z),rl); off+=len(z)
    with open(H+'/oyun.pak','wb') as o: o.write(struct.pack('<I',len(hd))+hd); [o.write(e[6]) for e in E]
    import collections; s=collections.Counter(); g=collections.Counter()
    for e in E: s[e[0].split('/')[0]]+=len(e[6]); g[e[1]]+=e[5]
    print(len(E),'files',os.path.getsize(H+'/oyun.pak')/1e6,'MB',{k:round(v/1e6,1) for k,v in s.items()},'gpu',{k:round(v/1e6,1) for k,v in g.items()})
