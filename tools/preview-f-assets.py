"""Render Kanimal's reimport of the exported native assets, not Unity scenes."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import argparse,math,re,subprocess,os,xml.etree.ElementTree as E
ROOT=Path(__file__).resolve().parents[1];NATIVE=ROOT/'anim/assets/baiye_culture';ROUNDTRIP=ROOT/'dist/native-roundtrip';OUT=ROOT/'art/preview'
FONT=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',16)
def main(kanimal):
    env=os.environ.copy();env['DOTNET_ROLL_FORWARD']='Major'
    subprocess.run([kanimal,'scml',str(NATIVE/'baiye_culture.png'),str(NATIVE/'baiye_culture_build.bytes'),str(NATIVE/'baiye_culture_anim.bytes'),'-o',str(ROUNDTRIP)],env=env,check=True)
    tree=E.parse(ROUNDTRIP/'baiye_culture.scml').getroot();files={f.attrib['id']:f.attrib for f in tree.findall('folder/file')};clips={a.attrib['name']:a for a in tree.findall('entity/animation')}
    images={k:Image.open(ROUNDTRIP/v['name']).convert('RGBA') for k,v in files.items()}
    def objects(name,frame):
        a=clips[name];keys=a.find('mainline').findall('key');key=keys[frame%len(keys)];tls={t.attrib['id']:t for t in a.findall('timeline')}
        for ref in sorted(key.findall('object_ref'),key=lambda r:int(r.attrib['z_index'])):
            tl=tls[ref.attrib['timeline']];k=next(k for k in tl.findall('key') if k.attrib['id']==ref.attrib['key']);yield tl.attrib['name'],k.find('object')
    def paint(canvas,ob,tint=None,extra=None):
        a=dict(ob.attrib);f=files[a['file']];im=images[a['file']].copy()
        if extra:
            for key in ('x','y'):a[key]=str(float(a.get(key,0))+float(extra.get(key,0)))
            for key in ('scale_x','scale_y'):a[key]=str(float(a.get(key,1))*float(extra.get(key,1)))
        if tint:
            r,g,b,alpha=im.split();im=Image.merge('RGBA',tuple(c.point(lambda v,t=t:round(v*t)) for c,t in zip((r,g,b),tint))+(alpha,))
        sx=float(a.get('scale_x',1))*1.25;sy=float(a.get('scale_y',1))*1.25
        im=im.resize((max(1,round(im.width*sx)),max(1,round(im.height*sy))),Image.Resampling.LANCZOS)
        px=float(f.get('pivot_x',.5))*im.width;py=(1-float(f.get('pivot_y',.5)))*im.height
        angle=float(a.get('angle',0))
        if angle:im=im.rotate(angle,Image.Resampling.BICUBIC,expand=True);px=im.width/2;py=im.height/2
        canvas.alpha_composite(im,(round(310+float(a.get('x',0))*1.25-px),round(480-float(a.get('y',0))*1.25-py)))
    def render(stage='working_loop',frame=0,ratios=(1,.4,.8),tint=(1,1,1),title=''):
        canvas=Image.new('RGBA',(620,520),(45,42,51,255));d=ImageDraw.Draw(canvas)
        d.line((0,480,620,480),fill=(160,151,147),width=2);d.text((14,9),title,fill=(237,234,224),font=FONT)
        targets={}
        for symbol,ob in objects(stage,frame):
            if '_target' in symbol:targets[symbol.replace('_target_0','')]=ob.attrib;continue
            color=(.64,.86,.44) if symbol.startswith('warning') else None
            paint(canvas,ob,color)
        # Native MeterController is Infront and follows anchor transform including scale.
        for side,ratio in zip(('cells','products','water'),ratios):
            ratio=max(0,min(1,ratio))
            # Match CultureVisuals / presentation and the actual paused native
            # controller: elapsed=p*51/10; frame=floor(elapsed*10+.001).
            percent=(max(2.01,1+49*ratio)/51 if ratio>0 else 0) if side=='cells' else ratio
            selected=min(50,int(percent*51+.001))
            for _,ob in objects('meter_'+side,selected):paint(canvas,ob,tint if side=='cells' else None,targets['meter_'+side])
        return canvas
    OUT.mkdir(parents=True,exist_ok=True)
    states=[('off',(0,0,0),(1,1,1),'空仓 / 停机'),('working_loop',(1,.4,.8),(1,1,1),'基础绿藻 / 成熟'),('working_loop',(1,.4,.8),(.68,1,1),'螺旋藻 / 成熟'),('preserving_loop',(1,.7,.8),(1,.92,.65),'盐生藻 / 保种')]
    sheet=Image.new('RGBA',(1240,1040))
    for i,(stage,ratios,tint,label) in enumerate(states):sheet.alpha_composite(render(stage,7,ratios,tint,label),(i%2*620,i//2*520))
    sheet.save(OUT/'culture-f-states.png')
    sheet=Image.new('RGBA',(1860,1040))
    growth=[(.025,'接种 · 稀疏母藻'),(.25,'生长 · 短带伸展'),(.6,'增殖 · 分叉加密'),(1,'成熟 · 覆盖培养床'),(8/12,'采收 · 保留母藻'),(1,'再生 · 重回成熟')]
    for i,(ratio,label) in enumerate(growth):sheet.alpha_composite(render('harvesting' if i==4 else 'working_loop',7,(ratio,.4,.8),title=label+' · 原生导出离线预览'),(i%3*620,i//3*520))
    sheet.save(OUT/'culture-f-growth.png')
    stages=[('inoculating_loop','接种'),('working_loop','培养'),('preserving_loop','保种'),('harvesting','采收'),('recovery_loop','回收'),('cleaning_loop','清洗')]
    sheet=Image.new('RGBA',(1860,1040))
    for i,(stage,label) in enumerate(stages):sheet.alpha_composite(render(stage,7,(0,.2,.6) if stage=='cleaning_loop' else (.65,.4,.8),title=label+' · 原生资源离线预览（非实机）'),(i%3*620,i//3*520))
    sheet.save(OUT/'culture-f-stages.png')
    for stage,label in stages+[('off','停机')]:
        count=len(clips[stage].find('mainline').findall('key'));frames=[render(stage,i,(0,.2,.6) if stage=='cleaning_loop' else (.65,.4,.8),title=label+' · 原生资源离线预览（非实机）').convert('RGB') for i in range(count)]
        frames[0].save(OUT/('culture-f-'+stage+'.gif'),save_all=True,append_images=frames[1:],duration=100,loop=0)
    render(title='原生资源离线组合 · 非 Unity 实机').save(OUT/'culture-f-main.png')
    print('Native roundtrip preview:',OUT/'culture-f-main.png')
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--kanimal',required=True);main(p.parse_args().kanimal)
