from PIL import Image
import sys,os
D=sys.argv[1]; T=64
P=lambda n: Image.open(f't64/{n}.png')
h=P('wall_h'); e=P('wall_end_W'); c=P('wall_corner_ES'); t=P('wall_T_EWS'); x=P('wall_cross'); fl=P('wall_fill')
FH,FV,TR=Image.FLIP_LEFT_RIGHT,Image.FLIP_TOP_BOTTOM,Image.TRANSPOSE
single=Image.new('RGBA',(T,T)); single.paste(e.transpose(FH).crop((0,0,T//2,T)),(0,0)); single.paste(e.crop((T//2,0,T,T)),(T//2,0))
V=[('wall_h_EW',h),('wall_v_NS',h.transpose(TR)),
 ('wall_end_W',e),('wall_end_E',e.transpose(FH)),('wall_end_N',e.transpose(TR)),('wall_end_S',e.transpose(TR).transpose(FV)),
 ('wall_corner_ES',c),('wall_corner_WS',c.transpose(FH)),('wall_corner_EN',c.transpose(FV)),('wall_corner_WN',c.transpose(FH).transpose(FV)),
 ('wall_T_EWS',t),('wall_T_EWN',t.transpose(FV)),('wall_T_NSE',t.transpose(TR)),('wall_T_NSW',t.transpose(TR).transpose(FH)),
 ('wall_cross',x),('wall_single',single),('wall_fill',fl)]
doors=[('door_closed_192x64',P('door_closed_3x1')),('door_open_192x128',P('door_open_3x2'))]
for sz in (64,32):
    k=sz/T; od=f'{D}/{sz}'
    for n,im in V+doors:
        im.resize((round(im.width*k),round(im.height*k)),Image.LANCZOS).save(f'{od}/{n}.png'.replace('192x64',f'{3*sz}x{sz}').replace('192x128',f'{3*sz}x{2*sz}'))
    sheet=Image.new('RGBA',(6*sz,3*sz))
    for i,(n,im) in enumerate(V):
        sheet.paste(im.resize((sz,sz),Image.LANCZOS),((i%6)*sz,(i//6)*sz))
    sheet.save(f'{od}/wall_sheet_{sz}_6x3.png')
