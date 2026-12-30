from PIL import Image, ImageDraw, ImageFilter
import os
N=1024; H=os.path.dirname(os.path.abspath(__file__))+'/'
bg=Image.new('RGB',(N,N))
px=bg.load()
top,mid,bot=(38,48,86),(196,96,62),(255,190,92)
for y in range(N):
    t=y/N; c=tuple(int(a+(b-a)*min(1,t/.62)) for a,b in zip(top,mid)) if t<.62 else tuple(int(a+(b-a)*(t-.62)/.38) for a,b in zip(mid,bot))
    for x in range(N): px[x,y]=c
d=ImageDraw.Draw(bg)
# skyline silhouette
import random; random.seed(4); x=0
while x<N:
    w=random.randint(70,150); h=random.randint(120,300); d.rectangle([x,N-h,x+w,N],fill=(14,20,32)); x+=w
b=[(600,90),(300,560),(480,560),(400,930),(740,430),(550,430),(690,90)]
glow=Image.new('RGBA',(N,N),(0,0,0,0)); ImageDraw.Draw(glow).polygon(b,fill=(96,214,255,255)); A=glow.getchannel('A')
def gl(r,k):
    q=Image.new('RGBA',(N,N),(110,220,255,255)); q.putalpha(A.filter(ImageFilter.GaussianBlur(r)).point(lambda v:min(255,int(v*k)))); return q
g=gl(70,.9); g2=gl(24,1)
im=bg.convert('RGBA'); im.alpha_composite(g); im.alpha_composite(g2)
d=ImageDraw.Draw(im); d.polygon(b,fill=(240,252,255,255)); d.line(b+[b[0],b[1]],fill=(120,222,255,255),width=16,joint='curve')
m=Image.new('L',(N,N),0); ImageDraw.Draw(m).rounded_rectangle([20,20,N-20,N-20],190,fill=255); im.putalpha(m)
im.resize((256,256),Image.LANCZOS).save(H+'ikon.ico',sizes=[(s,s) for s in (16,20,24,32,40,48,64,128,256)])
i=im.resize((64,64),Image.LANCZOS); open(H+'ek/ikon.rgba','wb').write(i.tobytes())
