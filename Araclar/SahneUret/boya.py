"""Resmi boya gibi yumuşatan (Kuwahara) ve renkleri canlandıran deneme."""
import sys, numpy as np, cv2
def boya(a, r=4, sektor=8, guc=6):
    a=a.astype(np.float32)/255
    al=a[...,3:]; p=np.dstack([a[...,:3]*al,al])
    gri=p[...,:3].mean(2)
    k=2*r+1; yy,xx=np.mgrid[-r:r+1,-r:r+1]; aci=np.arctan2(yy,xx); mes=np.hypot(xx,yy)
    top=np.zeros_like(p); agr=np.zeros(p.shape[:2],np.float32)
    for i in range(sektor):
        m=i*2*np.pi/sektor; f=np.cos(aci-m); w=np.clip(f-np.cos(np.pi/sektor*1.6),0,None)*(mes<=r)*np.exp(-(mes/r)**2*1.2); w[r,r]=w.max()*.5; w=(w/w.sum()).astype(np.float32)
        ort=cv2.filter2D(p,-1,w); v=cv2.filter2D(gri*gri,-1,w)-cv2.filter2D(gri,-1,w)**2
        g=1/(1+(np.sqrt(np.clip(v,0,None))*255*.35)**guc); top+=ort*g[...,None]; agr+=g
    q=top/np.maximum(agr,1e-9)[...,None]
    c=q[...,:3]/np.maximum(q[...,3:],1e-4)
    return np.dstack([np.clip(c,0,1),q[...,3]])
def canli(c,doy=1.18,kon=1.10):
    g=c[...,:3].mean(2,keepdims=True); x=g+(c[...,:3]-g)*doy; x=(x-.45)*kon+.45
    return np.dstack([np.clip(x,0,1),c[...,3]])
if __name__=='__main__':
    im=cv2.imread(sys.argv[1],cv2.IMREAD_UNCHANGED); 
    if im.shape[2]==3: im=np.dstack([im,np.full(im.shape[:2],255,np.uint8)])
    o=canli(boya(im,int(sys.argv[3]))); cv2.imwrite(sys.argv[2],(o*255+.5).astype(np.uint8))
