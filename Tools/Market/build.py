"""Build the four original Civic Park stalls. Run from repo root with Python and Pillow."""
from math import sin,cos,pi
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from io import BytesIO
import os,struct,gzip,random
rng=random.Random(11)
W=2048
atlas=Image.new('RGB',(W,W),'#f9edd4')
draw=ImageDraw.Draw(atlas)
font=os.getenv('MARKET_FONT','/usr/share/fonts/truetype/artifacts/montserrat/Montserrat_700Bold.ttf')
cream='fff1cf'; dark='213638'; wood='9b5632'; honey='da9650'; oak='bd743d'; gold='ffce61'; mint='c2de90'
inks=['124936','812e26','1b4667','483568']
colors=['358656','cb563d','317dae','8a5ea7']
colorslots={}
models=[]
def solid(c):
 if c not in colorslots:
  i=len(colorslots);assert i<128
  x,y=(i%32)*64,1792+(i//32)*64
  draw.rectangle((x,y,x+63,y+63),fill='#'+c)
  colorslots[c]=((x+32)/W,1-(y+32)/W)
 return colorslots[c]
def face(p,c):
 uv=[solid(c)]*len(p) if isinstance(c,str) else c
 faces.append(list(zip(p,uv)))
def box(x,y,z,w,h,d,c,angle=0):
 pts=[]
 for a,b,e in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]:
  pts.append((x+a*w/2,y+(b*h*cos(angle)-e*d*sin(angle))/2,z+(b*h*sin(angle)+e*d*cos(angle))/2))
 for ids in ((4,5,6,7),(3,2,1,0),(0,4,7,3),(5,1,2,6),(7,6,2,3),(0,1,5,4)):face([pts[i] for i in ids],c)
def lathe(x,y,z,profile,c,n=9,stretch=1):
 rings=[]
 for h,r in profile:
  rings.append([(x+r*stretch*cos(i*2*pi/n),y+h,z+r*sin(i*2*pi/n)) for i in range(n)])
 for a,b in zip(rings,rings[1:]):
  for i in range(n):face([a[i-1],b[i-1],b[i],a[i]],c)
 face(rings[0],c);face(rings[-1][::-1],c)
def cylinder(x,y,z,r,h,c,n=10):lathe(x,y,z,[(0,r),(h,r)],c,n)
def letter(x,y,w,h,txt,col,limit=110):
 size=limit
 while True:
  f=ImageFont.truetype(font,size);l,t,r,b=f.getbbox(txt)
  if r-l<w and b-t<h:break
  size-=1
 draw.text((x-(r+l)/2,y-(b+t)/2),txt,font=f,fill='#'+col)
def panel(x,y,z,w,h,rect):
 u,v,a,b=rect
 face([(x-w/2,y-h/2,z),(x+w/2,y-h/2,z),(x+w/2,y+h/2,z),(x-w/2,y+h/2,z)],
 [((u+i*a)/W,1-(v+j*b)/W) for i,j in [(0,1),(1,1),(1,0),(0,0)]])
def plaque(x,y,z,w,h,txt,slot,bg=dark,fg=cream):
 u=(slot%4)*512;v=800+(slot//4)*136
 draw.rectangle((u,v,u+511,v+135),fill='#'+bg)
 # Set type in physical sign proportions, then map to the shared atlas tile.
 width=round(126*w/h)
 tile=Image.new('RGB',(width,126),'#'+bg)
 td=ImageDraw.Draw(tile)
 for size in range(93,7,-1):
  f=ImageFont.truetype(font,size);l,t,r,b=f.getbbox(txt)
  if r-l<=width*.93 and b-t<=94:break
 td.text(((width-l-r)/2,(126-t-b)/2),txt,font=f,fill='#'+fg)
 atlas.paste(tile.resize((502,126),Image.Resampling.LANCZOS),(u+5,v+5))
 box(x,y,z,w+.016,h+.016,.038,honey)
 panel(x,y,z+.021,w,h,(u+5,v+5,502,126))
def sign(k,title):
 v=k*200
 draw.rectangle((0,v,2047,v+199),fill='#'+inks[k])
 draw.rounded_rectangle((28,v+15,2020,v+185),radius=20,outline='#'+gold,width=4)
 draw.ellipse((66,v+30,206,v+170),fill='#'+gold)
 letter(136,v+100,110,90,'ABCD'[k],inks[k])
 letter(1030,v+100,1470,117,title,cream,146)
 for a in [290,1770]:
  draw.polygon([(a-13,v+100),(a,v+87),(a+13,v+100),(a,v+113)],fill='#'+gold)
 # Four pictograms in the sign's right margin
 x=1900;y=v+100
 if k==0:
  for dx in [-21,21]:draw.ellipse((x+dx-38,y-27,x+dx+38,y+52),fill='#'+cream)
  draw.ellipse((x,y-58,x+42,y-32),fill='#'+mint)
  draw.line((x,y-43,x,y),fill='#'+cream,width=7)
 elif k==1:
  draw.rounded_rectangle((x-78,y-40,x+78,y+40),radius=39,fill='#'+cream)
  for dx in [-37,0,37]:draw.line((x+dx-8,y-35,x+dx+6,y-6),fill='#'+inks[k],width=9)
 elif k==2:
  draw.polygon([(x-70,y-10),(x-48,y+42),(x+48,y+42),(x+70,y-10)],fill='#'+cream)
  for i in [-1,1]:draw.line((x+i*45,y-8,x+i*16,y-48),fill='#'+cream,width=9)
 else:
  draw.ellipse((x-57,y-57,x+57,y+57),fill='#'+cream);letter(x,y,68,80,'i',inks[k])
 box(0,2.86,.92,4.16,.46,.13,wood)
 panel(0,2.86,.99,4.10,.41,(10,v+5,2028,190))
def apple(x,y,z,pear=False):
 c=rng.choice(['aed14c','8db84c']) if pear else rng.choice(['c62e25','ee4428','db2525'])
 prof=[(0,.023),(.025,.048),(.061,.046),(.104,.024),(.129,.017)] if pear else [(0,.024),(.025,.045),(.066,.053),(.092,.037),(.097,.014)]
 lathe(x,y,z,prof,c)
 t=y+prof[-1][0]
 cylinder(x,t,z,.004,.026,wood,5)
 lathe(x+.014,t+.012,z,[(0,.005),(.006,.009),(.009,.004)],'4a772c',5,2)
def loaf(x,y,z):
 lathe(x,y,z,[(0,.05),(.027,.071),(.064,.063),(.088,.035)],'ce7930',10,1.45)
 for u in [-.04,0,.04]:box(x+u,y+.085,z,.012,.006,.054,'ffe198')
def juice(x,y,z):
 lathe(x,y,z,[(0,.048),(.018,.054),(.19,.054),(.227,.027),(.25,.027)],'f49018',10)
 cylinder(x,y+.062,z,.055,.082,cream)
 cylinder(x,y+.24,z,.033,.034,'357445')
 box(x,y+.105,z+.054,.045,.038,.007,'ef751c')
def bag(x,y,z):
 box(x,y+.104,z,.135,.208,.067,'c68c48')
 for dx in [-.038,.038]:box(x+dx,y+.225,z,.009,.05,.012,wood)
 box(x,y+.25,z,.085,.009,.012,wood)
def crate(x,w):
 box(x,.943,.66,w,.055,.51,wood)
 for j in range(2):
  for zz in [.42,.90]:box(x,.98+.045*j,zz,w,.037,.027,honey if j else oak)
 for a in [-1,1]:box(x+a*(w/2-.02),1,.66,.04,.14,.51,oak)
for k,title in enumerate(['PRODUCE','BAKERY','GROCERIES','INFORMATION']):
 faces=[]; models.append(faces)
 ink=inks[k];accent=colors[k]
 # Lapped timber, uprights, brass ferrules, raised bar and slatted back.
 for i in range(19):
  box((i-9)*.2,1.16,-.77,.195,2.26,.075,[oak,wood,'ad6237'][i%3])
  box((i-9)*.2,.46,.85,.195,.84,.09,accent if i%2 else ink)
 for x in [-1.89,1.89]:
  for z in [-.8,.8]:
   box(x,1.31,z,.13,2.62,.13,wood)
   for y in [.15,.85,2.19]:box(x,y,z,.152,.061,.152,honey)
  box(x,1.65,0,.083,.09,1.59,oak)
 for y in [.12,.79]:box(0,y,.91,3.91,.079,.056,wood)
 box(0,.88,.55,4,.087,.86,honey)
 box(0,.822,.968,4,.038,.036,wood)
 for y in [1.1,1.58,2.03]:box(0,y,-.55,3.72,.055,.41,honey)
 for i in range(15):
  x=(i-7)*.29;c=accent if i%2==0 else cream
  for d in [-1,1]:box(x,2.565,.04+d*.56,.291,.07,1.17,c,d*.295)
  box(x,2.342,1.145,.291,.155,.041,c)
  for j in range(7):
   a=pi*j/7;b=pi*(j+1)/7
   face([(x,2.27,1.167),(x+.145*cos(b),2.27-.093*sin(b),1.167),(x+.145*cos(a),2.27-.093*sin(a),1.167)],c)
 for x in [-1.32,1.32]:box(x,2.63,.89,.077,.56,.067,wood)
 sign(k,title)
 # Repeated stock on back shelves. Keep notices separate from decorative goods.
 for j in range(3):
  for i in range(12):
   x=(i-5.5)*.283;y=1.13+j*.465
   if abs(x)<1.10:continue
   if k==0:
    for u in [-.058,.058]:apple(x+u,y,-.47,j%2==0)
   if k==1:
    lathe(x,y,-.5,[(0,.075),(.18,.072),(.26,.042),(.287,.012)],'e9a54e',8)
    for h in [.077,.126,.175]:box(x,y+h,-.426,.078,.017,.008,cream)
   if k==2:
    cylinder(x,y,-.5,.072,.23,[accent,'b74b33','699942'][j],8)
    cylinder(x,y+.081,-.5,.074,.078,cream,8)
    cylinder(x,y+.227,-.5,.074,.018,dark,8)
   if k==3:
    for u in [-1,0,1]:
     box(x+u*.08,y+.143,-.49,.073,.285,.22,[ink,cream,accent][u+1])
     box(x+u*.08,y+.118,-.374,.042,.086,.012,honey)
 box(0,1.68,-.27,2.17,.93,.09,wood)
 box(0,1.68,-.21,2.11,.87,.05,ink)
 notice=[('FARM STAND','Friday closes at 17:00'),('BAKED TODAY','Saturday opens at 08:00'),('PANTRY','Chocolate bar  $1.75'),('Monday    09:00 - 16:00','Park opens new walking trail')][k]
 for j,t in enumerate(notice):plaque(0,1.88-j*.39,-.153,1.98,.355,t,2*k+j,ink,gold if not j else cream)
 # Change each shop's display silhouette.
 if k==1:
  for i in range(5):
   xx=.42+(i%2)*.15
   lathe(xx,.934,.49+.106*(i//2),[(0,.049),(.34,.054),(.45+.028*i,.027),(.47+.028*i,.012)],'dc8936',8)
   for h in [.23,.302,.374]:box(xx,.93+h,.54+.106*(i//2),.055,.012,.008,cream)
  cylinder(.49,.93,.59,.195,.19,oak)
  cylinder(.49,1.098,.59,.205,.031,honey)
 if k==3:
  for j in range(3):
   box(.46, .956+j*.065,.55,.395,.062,.25,[accent,honey,ink][j])
   box(.46, .956+j*.065,.68,.363,.041,.022,cream)
 # Counter goods and labels
 goods=[['Apple  $2.00','Pear  $2.50','Free bag'],['Roll  $3.00'],['Juice  $4.00','Bar  $1.75'],['Request packet']][k]
 xs=[[-1.4,-.55,.30],[-.66],[-1.12,0],[-.65]][k]
 for j,(x,t) in enumerate(zip(xs,goods)):
  w=[.78,1.93,1.015,1.52][k]
  crate(x,w)
  plaque(x,.74,.996,min(w-.05,1.08),.19,t,8+k*3+j,cream,dark)
  if k==0:
   if j==2:
    for i in range(4):bag(x+(i-1.5)*.155,.968,.705)
   else:
    for l in range(3):
     for i in range(5):apple(x+(i-2)*.134,.972+.046*(2-l),.519+l*.14,j==1)
    for i in range(4):apple(x+(i-1.5)*.134,1.071,.686,j==1)
  if k==1:
   for l in range(3):
    for i in range(8):loaf(x+(i-3.5)*.222,.972+(2-l)*.042,.501+l*.155)
  if k==2:
   for l in range(2):
    for i in range(6):
     xx=x+(i-2.5)*.15
     if j==0:juice(xx,.972,.554+l*.196)
     else:
      box(xx,1.078,.55+l*.17,.119,.21,.041,'653427')
      box(xx,1.067,.55+l*.17,.121,.094,.044,ink)
      box(xx,1.067,.575+l*.17,.053,.033,.006,gold)
  if k==3:
   for i in range(4):
    xx=x+(i-1.5)*.286
    box(xx,1.091,.661,.252,.218,.046,cream)
    box(xx,1.159,.691,.254,.018,.014,honey)
    box(xx,1.13,.699,.035,.041,.012,accent)
 if k<3:
  box(1.02,1.03,.698,.34,.21,.32,dark)
  box(1.02,1.15,.708,.30,.06,.25,'415152')
  plaque(1.02,1.029,.872,.311,.146,'PAY',20,dark,'a0ffd3')
  box(1.536,1.007,.682,.36,.17,.31,dark)
  box(1.536,1.095,.68,.25,.012,.034,'141d22')
  plaque(1.536,.739,.998,.62,.167,'Receipt',21,cream,dark)
 else:
  plaque(.981,.737,.998,.51,.159,'Accept',22,cream,dark)
  plaque(1.59,.737,.998,.51,.159,'Decline',23,cream,dark)
  for x,c in [(.981,'348365'),(1.59,'ba613b')]:
   cylinder(x,.926,.69,.133,.065,dark)
   cylinder(x,.991,.69,.105,.041,c)
 # Basket under the counter, decorative planter and warm pendant fixtures
 for x in [-1.52,1.52]:
  cylinder(x,2.02,.19,.01,.48,dark,6)
  lathe(x,1.971,.19,[(0,.116),(.08,.052),(.106,.04)],dark)
  lathe(x,1.915,.19,[(0,.026),(.04,.055),(.061,.052)],'ffdc89')
 for x in [-1.74,1.74]:
  lathe(x,.023,1.15,[(0,.108),(.24,.171),(.27,.174)],'bd603f')
  for i in range(7):
   a=i*pi*2/7
   lathe(x+cos(a)*.099,.271,1.15+sin(a)*.099,[(0,.026),(.104,.075),(.19+.088*(i%2),.008)],['527534','89a73c'][i%2],5)
 # Front basket, recessed slats and handles
 box(-.63,.305,1.03,.58,.31,.275,'905230')
 for i in range(5):box(-.63,.18+i*.066,1.177,.603,.047,.033,honey)
 for x in [-.86,-.4]:box(x,.324,1.2,.044,.355,.024,wood)
 plaque(-.63,.33,1.231,.375,.114,'Basket',24,ink,cream)
# Separate hand props in Goods enum order, plus a printed receipt.
for index in range(8):
 faces=[]; models.append(faces)
 if index<2:apple(0,-.05,0,index==1)
 elif index==2:loaf(0,-.04,0)
 elif index==3:juice(0,-.125,0)
 elif index==4:
  box(0,0,0,.119,.21,.041,'653427')
  box(0,0,0,.121,.094,.044,inks[2])
  box(0,0,.026,.053,.033,.006,gold)
 elif index==5:bag(0,-.10,0)
 elif index==6:
  box(0,0,0,.252,.218,.046,cream)
  box(0,.068,.03,.254,.018,.014,honey)
  box(0,.039,.038,.035,.041,.012,colors[3])
 else:
  box(0,0,0,.118,.178,.003,cream)
  for i in range(6):box(0,.066-i*.021,.002,.074 if i%2 else .09,.004,.002,dark)
# Freestanding wayfinding. Arrows use geometry so glyph coverage is irrelevant.
def board(rows):
 global faces
 faces=[];models.append(faces)
 top=1.27+len(rows)*.39
 for x in [-.81,.81]:
  box(x,top/2,0,.085,top,.105,wood)
  box(x,.13,0,.137,.26,.15,dark)
  box(x,top,0,.135,.07,.14,honey)
 for i,(label,slot,direction) in enumerate(rows):
  y=top-.23-i*.39
  box(0,y,.09,1.94,.379,.078,honey)
  box(0,y,.14,1.89,.35,.026,inks[0])
  plaque(.166,y,.168,1.422,.294,label,slot,inks[0],cream)
  # Draw a white shaft with a gold arrowhead on the left.
  x=-.746
  def turn(a,b):return (x+a*cos(direction)-b*sin(direction),y+b*cos(direction)+a*sin(direction),.187)
  face([turn(a,b) for a,b in [(-.118,-.023),(.018,-.023),(.018,.023),(-.118,.023)]],gold)
  face([turn(a,b) for a,b in [(0,-.101),(.123,0),(0,.101)]],gold)
board([('Market',12,pi),('Gazebo',13,pi/2),('Pond',16,0)])
board([('Market',12,pi),('Gazebo',13,pi/2)])
board([('Market',12,0)])
board([('Bus stop',18,pi/2)])
board([('Market',12,pi/2),('Gazebo',13,pi/2),('Pond',16,0)])
faces=[];models.append(faces)
orange='f2651b'
for x in [-.87,.87]:
 box(x,.06,0,.26,.12,.73,dark)
 box(x,.59,0,.115,1.15,.11,orange)
 cylinder(x,1.17,0,.074,.073,dark)
 cylinder(x,1.243,0,.064,.112,gold)
for y in [.32,.64]:
 box(0,y,0,2.32,.202,.126,cream)
 for i in range(8):
  x=-1.15+i*.29
  face([(x,y-.1,.065),(x+.135,y-.1,.065),(x+.27,y+.1,.065),(x+.135,y+.1,.065)],orange)
plaque(0,1.11,.093,1.52,.355,'PATH CLOSED',19,'803218',cream)
plaque(0,.819,.102,1.46,.203,'Use gazebo route',25,dark,cream)
for x in [-1.26,1.26]:
 box(x,.03,.29,.34,.06,.34,dark)
 lathe(x,.058,.29,[(0,.15),(.51,.036)],orange,10)
 lathe(x,.058,.29,[(.21,.107),(.31,.085)],cream,10)

# Quantized face stream with bottom-left UVs. Unity maps authored +Z to -Z.
out=BytesIO()
def pack(fmt,*values):out.write(struct.pack('<'+fmt,*values))
image=BytesIO();atlas.save(image,'PNG')
pack('i',image.tell());out.write(image.getvalue())
for faces in models:
 pack('i',len(faces))
 for f in faces:
  pack('B',len(f))
  for p,uv in f:pack('hhhHH',*[round(v*10000) for v in p],*[round(v*65535) for v in uv])
target=Path('Files/Assets/Scripts/Market/Resources/CivicStalls.bytes')
target.write_bytes(gzip.compress(out.getvalue(),mtime=0))
print(target.stat().st_size, [sum(len(f)-2 for f in m) for m in models])
