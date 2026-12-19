from PIL import Image
T=64
P=lambda n: Image.open(f't64/{n}.png')
h=P('wall_h'); e=P('wall_end_W'); c=P('wall_corner_ES'); t=P('wall_T_EWS'); x=P('wall_cross'); fl=P('wall_fill')
FH,FV,TR=Image.FLIP_LEFT_RIGHT,Image.FLIP_TOP_BOTTOM,Image.TRANSPOSE
v=h.transpose(TR)
tiles={
 frozenset('EW'):h, frozenset('NS'):v,
 frozenset('W'):e, frozenset('E'):e.transpose(FH), frozenset('N'):e.transpose(TR), frozenset('S'):e.transpose(TR).transpose(FV),
 frozenset('ES'):c, frozenset('EN'):c.transpose(FV), frozenset('WS'):c.transpose(FH), frozenset('WN'):c.transpose(FH).transpose(FV),
 frozenset('EWS'):t, frozenset('EWN'):t.transpose(FV), frozenset('NSE'):t.transpose(TR), frozenset('NSW'):t.transpose(TR).transpose(FH),
 frozenset('NSEW'):x,
}
import sys
M=[l for l in open(sys.argv[1]).read().split('\n') if l]
H,W=len(M),len(M[0])
img=Image.new('RGBA',(W*T,H*T+T),(28,22,30,255))
isw=lambda r,q: 0<=r<H and 0<=q<W and M[r][q] in '#Dd'
doors=[]
for r in range(H):
  for q in range(W):
    ch=M[r][q]
    if ch=='#':
      n=''.join(d for d,(dr,dq) in zip('NSEW',[(-1,0),(1,0),(0,1),(0,-1)]) if isw(r+dr,q+dq))
      tl=tiles.get(frozenset(n), e if not n else fl)
      if not n:
        tl=Image.new('RGBA',(T,T)); tl.paste(e.transpose(FH).crop((0,0,T//2,T)),(0,0)); tl.paste(e.crop((T//2,0,T,T)),(T//2,0))
      img.alpha_composite(tl,(q*T,r*T+T))
    if ch in 'Dd' and (q==0 or M[r][q-1]!=ch): doors.append((ch,r,q))
for ch,r,q in doors:
  d=P('door_closed_3x1') if ch=='D' else P('door_open_3x2')
  img.alpha_composite(d,(q*T,(r+1)*T-(d.height-T)))
img.save(sys.argv[2])
