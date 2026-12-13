"""Verify F source/native assets and unchanged Steam gameplay; not Unity QA."""
from pathlib import Path
from PIL import Image
import hashlib,json,struct,xml.etree.ElementTree as E
ROOT=Path(__file__).resolve().parents[1];SRC=ROOT/'art/source/baiye_culture_f';DEST=ROOT/'anim/assets/baiye_culture';checks=0
def check(value,message):
    global checks
    assert value,message
    checks+=1
class Reader:
    def __init__(self,path,magic):
        self.data=path.read_bytes();self.offset=4;check(self.data[:4]==magic,'native magic')
    def read(self,fmt):
        r=struct.unpack_from('<'+fmt,self.data,self.offset);self.offset+=struct.calcsize('<'+fmt);return r
    def string(self):
        n=self.read('I')[0];r=self.data[self.offset:self.offset+n].decode();self.offset+=n;return r
def native():
    r=Reader(DEST/'baiye_culture_build.bytes',b'BILD');version,ns,_=r.read('3I');check(version==10,'BILD version');r.string();build={};count=0
    for _ in range(ns):
        header=r.read('5I');frames=[]
        for _ in range(header[4]):
            b=r.read('3I8f');frames.append(b);count+=1;check(b[1]>0 and b[2]==0 and all(0<=v<=1 for v in b[-4:]),'UV/duration/atlas')
        build[header[0]]=frames
    for _ in range(r.read('I')[0]):r.read('I');r.string()
    check(r.offset==len(r.data),'BILD trailing data')
    r=Reader(DEST/'baiye_culture_anim.bytes',b'ANIM');version,_,_,nc=r.read('4I');check(version==5,'ANIM version');clips={}
    for _ in range(nc):
        name=r.string();_,rate,n=r.read('IfI');frames=[]
        for _ in range(n):r.read('4f');frames.append([(*r.read('4I'),r.read('11f')) for _ in range(r.read('I')[0])])
        clips[name]=(rate,frames)
    maximum=r.read('I')[0];hashes={}
    for _ in range(r.read('I')[0]):
        h=r.read('I')[0];hashes[h]=r.string()
    check(r.offset==len(r.data),'ANIM trailing data');check(maximum==max(len(f) for _,fs in clips.values() for f in fs),'native max parts')
    return build,clips,hashes,count
def geometry(element,build):
    symbol,frame,_,_,f=element;check(symbol in build,'native missing symbol')
    matches=[b for b in build[symbol] if b[0]<=frame<b[0]+b[1]];check(len(matches)==1,'native frame lookup')
    b=matches[0];cx,cy,w,h=b[3:7]
    p=[(.005*(f[4]*x+f[6]*y+f[8]),-.005*(f[5]*x+f[7]*y+f[9])) for x in (cx-w/2,cx+w/2) for y in (cy-h/2,cy+h/2)]
    return min(x for x,y in p),min(y for x,y in p),max(x for x,y in p),max(y for x,y in p)
def main():
    path=SRC/'baiye_culture.scml';check(path.exists(),'F layered source has not been built')
    root=E.parse(path).getroot();files={f.attrib['id']:f.attrib for f in root.findall('folder/file')};clips={a.attrib['name']:a for a in root.findall('entity/animation')}
    required={'off','on','idle','place','working_pre','working_loop','inoculating_loop','preserving_loop','harvesting','recovery_loop','cleaning_loop','working_pst','ui','meter_cells','meter_products','meter_water'}
    check(required<=clips.keys(),'original animation names');build,actual,hashes,count=native();check(clips.keys()==actual.keys(),'native/source clips');check(count==len(files),'native/source frames')
    atlas=Image.open(DEST/'baiye_culture.png');check(atlas.mode=='RGBA' and max(atlas.size)<=2048,'atlas budget')
    for f in files.values():
        im=Image.open(SRC/f['name']);check(im.mode=='RGBA' and im.size==(int(f['width']),int(f['height'])),'RGBA/size')
    check(Image.open(SRC/'ui_0.png').size==(128,128),'128px icon')
    layout=json.loads((SRC/'layout.json').read_text())
    check(layout.get('wheelMount')=='horizontal-tray-pump','pump housing must be remounted on the tray')
    front,rear=layout['wheelShaftEnds']
    check(front[1]==rear[1]==layout['trayMountHeight'] and front[0]<rear[0],'pump depth must follow the horizontal tray edge')
    x0,y0,x1,y1=layout['wheelApertureBounds'];projected=layout['wheelProjectedSize']
    check(projected[0]==projected[1] and x1-x0==y1-y0,'front flange and impeller must be in the same circular plane')
    motion_files=[f for f in files.values() if f['name'].startswith('motion_')]
    check(len(motion_files)==24 and all((int(f['width']),int(f['height']))==tuple(projected) for f in motion_files),'projected rotation must retain one fixed plane')
    check(layout.get('algaeMorphology')=='short-flat-forked','approved forked algae missing')
    body=Image.open(SRC/'body_0.png')
    box=layout['bodySourceBounds'];scale=396/(box[2]-box[0])
    for x,y in ((400,430),(550,610),(700,800)):
        check(body.getpixel((round((x-box[0])*scale),round((y-box[1])*scale)))[3]>=250,'terrain visible through empty culture interior')
    biomass=[Image.open(SRC/('meter_cells_'+str(n)+'.png')).getchannel('A') for n in (1,2,15,30,50)]
    coverage=[sum(p>64 for p in a.getdata()) for a in biomass]
    check(coverage==sorted(coverage) and len(set(coverage))==5,'biomass must visibly grow from empty to sparse to mature')
    for side in ('cells','products','water'):
        check(len(clips['meter_'+side].find('timeline').findall('key'))==51,'51-position '+side)
        check(Image.open(SRC/('meter_'+side+'_0.png')).getchannel('A').getextrema()[1]==0,'empty '+side+' visible')
        check(Image.open(SRC/('meter_'+side+'_1.png')).getchannel('A').getextrema()[1]==0,'near-zero inventory frame must stay empty: '+side)
    for name,(_,frames) in actual.items():
        wheel_bounds=[]
        for frame in frames:
            for part in frame:
                b=geometry(part,build)
                if name not in ('ui','meter_cells','meter_products','meter_water'):check(-2.001<=b[0]<=b[2]<=2.001 and -.001<=b[1]<=b[3]<=4.001,'outside 4x4 '+name+' '+hashes.get(part[0],'?')+' '+str(b))
                symbol=hashes.get(part[0],'')
                if symbol=='motion':wheel_bounds.append(b)
                if name in ('off','on','idle','place') and symbol.startswith(('flow','bubble','wash_wave')):
                    frame=next(q for q in build[part[0]] if q[0]<=part[1]<q[0]+q[1])
                    uv=frame[-4:];patch=atlas.crop(tuple(round(v*n) for v,n in zip(uv,(atlas.width,atlas.height,atlas.width,atlas.height))))
                    check(patch.getchannel('A').getextrema()[1]==0,'native stopped state still visibly renders '+symbol)
        if name in required-{'ui','meter_cells','meter_products','meter_water'}:
            check(len(wheel_bounds)==len(frames),'native wheel missing from some frames')
            check(all(all(abs(a-b)<.00001 for a,b in zip(bounds,wheel_bounds[0])) for bounds in wheel_bounds),'native wheel plane wobbles or orbits its axis')
    for name in required-{'meter_cells','meter_products','meter_water','ui'}:
        tls={t.attrib['name']:t for t in clips[name].findall('timeline')}
        main=clips[name].find('mainline').findall('key')
        for key in main:
            refs={next(t.attrib['name'] for t in tls.values() if t.attrib['id']==ref.attrib['timeline']):int(ref.attrib['z_index']) for ref in key.findall('object_ref')}
            check(refs['motion_0']<refs['body_0'],'housing/support must occlude the recessed impeller')
        check(len({tuple(sorted(k.find('object').attrib.items())) for k in tls['body_0'].findall('key')})==1,'body moves '+name)
        for target in ('meter_cells_target_0','meter_products_target_0','meter_water_target_0'):check(target in tls,'inventory anchor absent')
        if name in ('off','on','idle','place'):
            check(all(float(k.find('object').get('a','1'))==0 for t in ('flow0_0','flow1_0','bubble0_0','bubble1_0','bubble2_0','bubble3_0') for k in tls[t].findall('key')),'stopped state flows')
        else:check(len({(k.find('object').get('file'),k.find('object').get('angle','0')) for k in tls['motion_0'].findall('key')})>3,'rotor stopped '+name)
        if name=='cleaning_loop':check(any(float(k.find('object').get('a','0'))>0 for k in tls['wash_wave_0'].findall('key')),'wash absent')
    manifest=json.loads((ROOT/'baseline/steam-0.1.7/manifest.json').read_text(encoding='utf-8'))
    check(hashlib.sha256((ROOT/'baseline/steam-0.1.7/BaiyeEcologyCulture.dll').read_bytes()).hexdigest()==manifest['dllSha256'],'Steam gameplay changed')
    for rel,digest in manifest['itemAssets'].items():check(hashlib.sha256((ROOT/rel).read_bytes()).hexdigest()==digest,'item changed '+rel)
    print('PASS',checks,'native/source/4x4/phase/inventory/baseline checks; atlas',atlas.size)
if __name__=='__main__':main()
