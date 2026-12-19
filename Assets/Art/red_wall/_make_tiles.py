from PIL import Image
import numpy as np, os
U='/mnt/user-data/uploads/'
T=64
def L(f): return Image.open(U+f).convert('RGBA')
def rs(im,w,h): return im.resize((max(1,round(w)),max(1,round(h))),Image.LANCZOS)
out={}
# straight: band 0..258
im=L('9b1dcb09-___.png'); s=T/258
st=rs(im,im.width*s,T)
# seamless: take 64+16 crop, crossfade overlap
ov=16; x0=20
a=np.array(st,dtype=float)[:, x0:x0+T+ov]
res=a[:, :T].copy()
for i in range(ov):
    w=(i+0.5)/ov  # at left edge blend in tail
    res[:,i]=a[:,T+i]*(1-w)+a[:,i]*w
out['wall_h']=Image.fromarray(res.clip(0,255).astype(np.uint8))
# end cap: band rows 12..318 (307)
im=L('21c8abff-____.png'); im=im.crop((0,12,im.width,319)); s=T/im.height
e=rs(im,im.width*s,T); out['wall_end_W']=e.crop((e.width-T,0,e.width,T))
# corner: 0..338 both
im=L('0a4c7d27-__.png'); out['wall_corner_ES']=rs(im.crop((0,0,338,338)),T,T)
# T: horiz band 0..313, stem 188..505
im=L('6c61602c-_T.png'); out['wall_T_EWS']=rs(im.crop((188,0,505,313)),T,T)
# cross = T bottom half mirrored
t=out['wall_T_EWS']; bot=t.crop((0,T//2,T,T))
c=Image.new('RGBA',(T,T)); c.paste(bot.transpose(Image.FLIP_TOP_BOTTOM),(0,0)); c.paste(bot,(0,T//2))
# cross: take vertical stem from the T bottom and horizontal from transposed
cv=np.array(c,dtype=float); ch=np.array(c.transpose(Image.TRANSPOSE),dtype=float)
out['wall_cross']=Image.fromarray(np.minimum(cv,ch).astype(np.uint8)) if False else c
# fill: velvet center of straight
im=L('9b1dcb09-___.png'); out['wall_fill']=rs(im.crop((200,55,200+150,55+150)),T,T)
# doors: vertical scale band->64, horizontal pillar span->160, crop 192 centered
def door(f,band0,band1,p0,p1,top_extra):
    im=L(f); sy=T/(band1-band0); sx=160/(p1-p0)
    big=rs(im,im.width*sx,im.height*sy)
    cx=(p0+p1)/2*sx; by0=band0*sy
    top=by0-top_extra
    return big.crop((round(cx-96),round(top),round(cx+96),round(top)+T+top_extra))
out['door_closed_3x1']=door('a9fd5fa5-___.png',7,200,107,570,0)
out['door_open_3x2']=door('b6938d57-___.png',174,353,108,566,T)
os.makedirs('t64',exist_ok=True)
for k,v in out.items(): v.save(f't64/{k}.png')
print({k:v.size for k,v in out.items()})
# replace door side walls with straight-wall pieces so trims line up
for k in ['door_closed_3x1','door_open_3x2']:
    d=out[k]; ex=d.height-T
    n=Image.new('RGBA',d.size)
    n.paste(out['wall_h'].crop((0,0,16,T)),(0,ex)); n.paste(out['wall_h'].crop((T-16,0,T,T)),(176,ex))
    mid=d.crop((16,0,176,d.height)); n.alpha_composite(mid,(16,0))
    out[k]=n; n.save(f't64/{k}.png')
