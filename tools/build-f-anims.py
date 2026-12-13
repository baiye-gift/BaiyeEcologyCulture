"""Import original F art and compile separate native inventory/mechanical layers.

The AI source PNGs remain unchanged. This is the editable game-asset pipeline.
Only baiye_culture is rebuilt; nine item animation sets remain byte-identical.
"""
from pathlib import Path
from PIL import Image,ImageDraw,ImageChops,ImageFilter
import argparse,importlib.util,json,math,random
ROOT=Path(__file__).resolve().parents[1];SOURCE=ROOT/'art/source'
spec=importlib.util.spec_from_file_location('legacy_export',ROOT/'tools/build-anims.py')
legacy=importlib.util.module_from_spec(spec);spec.loader.exec_module(legacy)

def mount_horizontal_pump(housing, original):
    """Build the pump along the bottom tray edge, retaining the original bracket."""
    # Isolate the old upright cover. The right/lower boundary follows the
    # foreground mounting bracket so it can still cover the new pump.
    old_cover=Image.new('L',housing.size)
    ImageDraw.Draw(old_cover).polygon(
        [(1017,700),(1025,674),(1044,651),(1064,645),(1144,645),
         (1181,680),(1181,741),(1168,750),(1126,755),(1113,767),
         (1106,789),(1017,789)],fill=255)
    restored=Image.new('RGBA',housing.size)
    post=original.crop((1020,611,1061,644)).resize((41,58),Image.Resampling.BICUBIC)
    restored.alpha_composite(post,(1020,644))
    restored.alpha_composite(housing.crop((906,695,992,790)),(1017,695))
    housing.paste(restored,(0,0),old_cover)

    # Both flange centers lie on the same tray-height datum. The barrel's
    # horizontal shoulder and contrasting end face provide the depth cues.
    front=(1061,750)
    rear=(1124,750)
    radius=37
    left,top=front[0]-radius,front[1]-radius
    right,bottom=rear[0]+radius,front[1]+radius
    pump=Image.new('RGBA',(right-left+1,bottom-top+1))
    d=ImageDraw.Draw(pump)
    width,height=pump.size
    ink=(36,26,33,255)
    d.rounded_rectangle((0,0,width-1,height-1),radius,fill=(116,83,86,255),outline=ink,width=5)
    d.rounded_rectangle((7,5,width-7,height-12),radius-6,fill=(192,152,132,255))
    d.rounded_rectangle((13,11,width-12,height-23),radius-12,fill=(216,179,151,255))
    d.line((radius,8,width-radius,8),fill=(245,211,182,255),width=3)
    d.line((radius,60,width-radius+10,60),fill=(81,58,68,255),width=5)
    for x in (84,99,114):
        d.rounded_rectangle((x,22,x+5,51),2,fill=(89,64,72,255))
        d.line((x+6,24,x+6,48),fill=(238,195,165,255),width=2)
    d.ellipse((0,0,2*radius,2*radius),fill=(227,187,158,255),outline=ink,width=5)
    d.ellipse((8,8,2*radius-8,2*radius-8),fill=(134,100,118,255),outline=(99,68,79,255),width=3)
    d.arc((5,5,2*radius-5,2*radius-5),200,315,fill=(255,225,200,255),width=3)
    d.ellipse((13,13,2*radius-13,2*radius-13),fill=(44,34,43,255),outline=ink,width=3)
    # The old tray bracket stays in front on the right. Its black outline is
    # part of the original sprite, so there is no second edge over the flange.
    bracket=Image.new('L',pump.size)
    ImageDraw.Draw(bracket).polygon(
        [(x-left,y-top) for x,y in [(1106,789),(1113,767),(1126,755),
         (1168,750),(1181,741),(1181,810),(1106,810)]],fill=255)
    pump.putalpha(ImageChops.subtract(pump.getchannel('A'),bracket))
    housing.alpha_composite(pump,(left,top))
    aperture=(front[0]-21,front[1]-21,front[0]+21,front[1]+21)
    aperture_mask=Image.new('L',housing.size)
    ImageDraw.Draw(aperture_mask).ellipse(aperture,fill=255)
    housing.putalpha(ImageChops.subtract(housing.getchannel('A'),aperture_mask))
    return front,rear,aperture

def build(kanimal):
    original=Image.open(SOURCE/'culture-housing-f.png').convert('RGBA')
    alpha=original.getchannel('A');box=alpha.point(lambda p:255 if p>64 else 0).getbbox()
    scale=396/(box[2]-box[0]);height=round((box[3]-box[1])*scale)
    body=original.crop(box).resize((396,height),Image.Resampling.LANCZOS)
    def pos(x,y):return ((x-(box[0]+box[2])/2)*scale,(box[3]-y)*scale)
    def raw_size(w,h):return (max(1,round(w*scale)),max(1,round(h*scale)))
    holes=alpha.point(lambda p:255 if p<16 else 0);regions=[]
    for seed in ((400,430),(550,610),(700,800)):
        flood=holes.copy();ImageDraw.floodfill(flood,seed,128)
        region=flood.point(lambda p:255 if p==128 else 0);b=region.getbbox()
        assert b and b[2]-b[0]<900 and b[3]-b[1]<160,('leaking culture window',seed,b)
        regions.append(region)
    union=regions[0]
    for region in regions[1:]:union=ImageChops.lighter(union,region)
    culture_box=union.getbbox();culture_pos=pos((culture_box[0]+culture_box[2])/2,(culture_box[1]+culture_box[3])/2)
    # Full-resolution layer keeps fine algae/glass edges at native building size.
    culture_size=tuple(max(1,round(v*scale)) for v in (culture_box[2]-culture_box[0],culture_box[3]-culture_box[1]))
    culture_mask=union.crop(culture_box).resize(culture_size,Image.Resampling.LANCZOS)
    # An opaque inner wall and mesh carrier prevent the cave background from
    # reading as dirty tank contents. These remain visible with zero water/algae.
    interior=Image.new('RGBA',original.size);d=ImageDraw.Draw(interior)
    for region in regions:
        x0,y0,x1,y1=region.getbbox();h=y1-y0
        for y in range(y0,y1):
            t=(y-y0)/h;d.line((x0,y,x1,y),fill=(round(34+21*t),round(65+29*t),round(74+26*t),255))
        floor=round(y0+h*.52)
        for x in range(x0-150,x1+150,29):
            d.line((x,floor,x+90,y1),fill=(100,132,134,255),width=2)
            d.line((x,floor,x-90,y1),fill=(100,132,134,255),width=2)
        d.line((x0,y0+5,x1,y0+5),fill=(21,43,53,255),width=7)
    interior.putalpha(union)
    housing=Image.alpha_composite(interior,original)
    wheel_center,wheel_rear,aperture_box=mount_horizontal_pump(housing,original)
    body=housing.crop(box).resize((396,height),Image.Resampling.LANCZOS)
    sprites=[('body_0',body,(.5,0))]
    target=Image.new('RGBA',(2,2));target.putpixel((0,0),(255,255,255,1))
    rng=random.Random(20261107)
    sheet=Image.open(SOURCE/'culture-algae-forked-v1.png').convert('RGBA');clumps=[]
    for row in range(2):
        for col in range(3):
            tile=sheet.crop((col*512,row*512,(col+1)*512,(row+1)*512))
            # Crop the imported sprite, retaining the original generated alpha.
            crop=tile.getchannel('A').point(lambda p:255 if p>64 else 0).getbbox()
            assert crop,'missing forked algae sprite'
            clumps.append(tile.crop(crop))
    plants=[]
    for tray,region in enumerate(regions):
        x0,y0,x1,y1=region.getbbox();w=(x1-x0)*scale;h=(y1-y0)*scale
        cols=math.ceil(w/29)
        for row in range(2):
            for col in range(cols):
                x=(x0-culture_box[0])*scale+8+(col+.2+.25*(row%2))*(w-18)/cols
                y=(y1-culture_box[1])*scale-(h*.29 if row==0 else 2)
                mature_h=h*(.66 if row==0 else .63)*rng.uniform(.92,1.09)
                plants.append((x,y,mature_h,(col+row*3+tray)%6,rng.uniform(-5,6),rng.random()*.45))
    for side in ('cells','water','products'):
        sprites.append(('meter_'+side+'_target_0',target,(.5,.5)))
        for n in range(51):
            if side=='water' and n not in (0,1) and (n-2)%4:continue
            ratio=max(0,(n-1)/49) # 0/1 empty; presentation maps true inoculum to 2.
            if side=='cells':
                image=Image.new('RGBA',culture_size)
                if ratio:
                    for x,y,mature_h,variant,angle,start in plants:
                        # A few basal clumps establish first; successive attached
                        # branches and size grow continuously with actual LiveKg.
                        growth=max(0,min(1,(ratio-start)/max(.01,1-start)))
                        if growth<=0:continue
                        source=clumps[variant];h=max(3,round(mature_h*(.22+.78*growth)))
                        w=max(3,round(h*source.width/source.height))
                        plant=source.resize((w,h),Image.Resampling.LANCZOS)
                        plant=plant.rotate(angle,Image.Resampling.BICUBIC,expand=True)
                        image.alpha_composite(plant,(round(x-plant.width*.13),round(y-plant.height)))
                    image.putalpha(ImageChops.multiply(image.getchannel('A'),culture_mask))
            elif side=='water':
                image=Image.new('RGBA',culture_size)
                if ratio:
                    d=ImageDraw.Draw(image)
                    for region in regions:
                        x0,y0,x1,y1=region.getbbox()
                        x0=(x0-culture_box[0])*scale;x1=(x1-culture_box[0])*scale
                        bottom=(y1-culture_box[1])*scale;h=(y1-y0)*scale
                        top=bottom-h*(.15+.7*ratio)
                        d.rectangle((x0,top,x1,bottom),fill=(60,171,191,48))
                        points=[(x,top+math.sin(x/14)*.7) for x in range(round(x0),round(x1))]
                        d.line(points,fill=(156,236,235,160),width=1)
                    image.putalpha(ImageChops.multiply(image.getchannel('A'),culture_mask))
                # Preserve detailed algae; half-resolution water has a native
                # 2x anchor and reuses textures across the 51-step animation.
                image=image.resize(tuple(max(1,round(v/2)) for v in culture_size),Image.Resampling.LANCZOS)
            else:
                size=(32,8) if side=='water' else (24,4);image=Image.new('RGBA',size)
                if ratio:
                    d=ImageDraw.Draw(image);w=max(1,round(size[0]*ratio));d.rounded_rectangle((0,0,w-1,size[1]-1),radius=min(2,w//2),fill=(106,198,217,235) if side=='water' else (234,194,101,240))
                    d.line((1,1,max(1,w-2),1),fill=(227,247,238,180),width=1)
            sprites.append(('meter_'+side+'_'+str(n),image,(.5,.5)))
    rotor=Image.open(SOURCE/'culture-paddle-f.png').convert('RGBA')
    rotor=rotor.crop(rotor.getchannel('A').point(lambda p:255 if p>64 else 0).getbbox())
    # A front-facing circular flange uses an unsqueezed impeller and a fixed
    # pivot. Keep the same animation cadence and render it behind the flange.
    rotor.thumbnail((112,112),Image.Resampling.LANCZOS)
    rotor_plane=Image.new('RGBA',(128,128));rotor_plane.alpha_composite(rotor,((128-rotor.width)//2,(128-rotor.height)//2))
    rotor_size=raw_size(53,53)
    for index in range(24):
        projected=rotor_plane.rotate(index*15,Image.Resampling.BICUBIC,expand=False).resize(rotor_size,Image.Resampling.LANCZOS)
        sprites.append(('motion_'+str(index),projected,(.5,.5)))
    wheel_back=Image.new('RGBA',rotor_size,(37,32,43,255));sprites.append(('wheel_back_0',wheel_back,(.5,.5)))
    bubble=Image.new('RGBA',(3,3));ImageDraw.Draw(bubble).ellipse((0,0,2,2),outline=(239,255,245,180),width=1)
    for j in range(4):
        for level in range(8):
            faded=bubble.copy();faded.putalpha(faded.getchannel('A').point(lambda v:round(v*level/7)))
            sprites.append(('bubble'+str(j)+'_'+str(level),faded,(.5,.5)))
    for j,(w,h) in enumerate(((14,50),(14,39))):
        for k in range(8):
            flow=Image.new('RGBA',(w,h));d=ImageDraw.Draw(flow)
            d.polygon([(0,0),(w-3,0),(w-1,7),(w-2,h-4),(w-1,h-1),(3,h-1),(4,9)],fill=(113,207,218,130))
            d.line([(1,0),(4,8),(3+k%2,h-1)],fill=(215,255,251,200),width=1)
            for y in range(-8,h+8,13):
                dy=y+k*13/8;d.line([(5,dy),(7,dy+2),(w-3,dy+1)],fill=(247,255,242,130),width=1)
            sprites.append(('flow'+str(j)+'_'+str(k),flow,(.5,1)))
        sprites.append(('flow'+str(j)+'_8',Image.new('RGBA',(w,h)),(.5,1)))
    wave_mask=culture_mask
    for k in range(12):
        wave=Image.new('RGBA',culture_size);d=ImageDraw.Draw(wave)
        for region in regions:
            b=region.getbbox();y=((b[1]+b[3])/2-culture_box[1])*scale+math.sin(k/12*math.tau)*6
            d.line([(x,y+math.sin(x/20+k/12*math.tau)*3) for x in range(culture_size[0])],fill=(207,245,255,155),width=2)
        wave.putalpha(ImageChops.multiply(wave.getchannel('A'),wave_mask));sprites.append(('wash_wave_'+str(k),wave,(.5,.5)))
    sprites.append(('wash_wave_12',Image.new('RGBA',culture_size),(.5,.5)))
    warning=Image.new('RGBA',raw_size(30,60));d=ImageDraw.Draw(warning)
    for y in (15,45):
        x0,y0,x1,y1=[v*scale for v in (5,y-10,25,y+10)];d.ellipse((x0,y0,x1,y1),fill=(255,255,255,240))
    sprites.append(('warning_0',warning,(.5,.5)))
    lamp=Image.new('RGBA',(48,30));d=ImageDraw.Draw(lamp)
    for radius in range(22,0,-1):
        a=round(3+(22-radius)*1.5);d.ellipse((24-radius,6-radius/4,24+radius,6+radius),fill=(255,224,149,a))
    lamp=lamp.filter(ImageFilter.GaussianBlur(1.2))
    ImageDraw.Draw(lamp).rounded_rectangle((13,0,35,4),radius=2,fill=(255,234,171,220))
    sprites.extend(('lamp'+str(j)+'_0',lamp,(.5,1)) for j in range(2))
    sprites.extend(('lamp'+str(j)+'_1',Image.new('RGBA',lamp.size),(.5,1)) for j in range(2))
    gauge_pos={'cells':culture_pos,'water':culture_pos,'products':pos(724,929)}
    wheel_pos=pos(*wheel_center);warning_pos=pos(133,323)
    flow_pos=[pos(683,426),pos(902,620)]
    lamp_pos=[pos(404,267),pos(805,349)]
    def frame(i,count,kind):
        phase=i/count;ramp=i/max(1,count-1);stopped=kind in ('off','on','idle','place')
        strength=0 if stopped else ramp if kind=='working_pre' else 1-ramp if kind=='working_pst' else 1
        clean=kind=='cleaning_loop';harvest=kind in ('harvesting','recovery_loop')
        theta=0 if stopped else phase*360
        if kind=='working_pre':theta=ramp*ramp*300
        elif kind=='working_pst':theta=ramp*(2-ramp)*300
        if harvest:theta*=1.5
        out=[('wheel_back_0','wheel_back_0',dict(x=wheel_pos[0],y=wheel_pos[1])),('motion_0','motion_'+str(round(theta/15)%24),dict(x=wheel_pos[0],y=wheel_pos[1])),('body_0','body_0',dict(x=0,y=0)),('warning_0','warning_0',dict(x=warning_pos[0],y=warning_pos[1]))]
        for j,p in enumerate(lamp_pos):out.append(('lamp'+str(j)+'_0','lamp'+str(j)+'_'+('1' if stopped else '0'),dict(x=p[0],y=p[1],a=0 if stopped else 1)))
        for side,p in gauge_pos.items():out.append(('meter_'+side+'_target_0','meter_'+side+'_target_0',dict(x=p[0],y=p[1],scale_x=2 if side=='water' else 1,scale_y=2 if side=='water' else 1)))
        for j,p in enumerate(flow_pos):
            out.append(('flow'+str(j)+'_0','flow'+str(j)+'_'+str(8 if strength<.15 else int(phase*8)%8),dict(x=p[0],y=p[1],a=0 if strength<.15 else 1)))
        for j in range(4):
            b=regions[j%3].getbbox();t=(phase+j/4)%1
            x=b[0]+(b[2]-b[0])*(.3+.12*j);y=b[3]-8-t*(b[3]-b[1]-15);p=pos(x,y)
            level=max(0,min(7,round(strength*.8*math.sin(math.pi*t)*7)))
            out.append(('bubble'+str(j)+'_0','bubble'+str(j)+'_'+str(level),dict(x=p[0],y=p[1],a=0 if stopped else 1)))
        out.append(('wash_wave_0','wash_wave_'+str(int(phase*12)%12 if clean else 12),dict(x=culture_pos[0],y=culture_pos[1],a=1 if clean else 0)))
        return out
    animations=[]
    for kind,count,loop in [('off',1,True),('on',1,True),('idle',1,True),('place',1,True),('working_pre',10,False),('working_loop',24,True),('inoculating_loop',32,True),('preserving_loop',48,True),('harvesting',12,False),('recovery_loop',24,True),('cleaning_loop',24,True),('working_pst',10,False)]:
        animations.append((kind,[frame(i,count,kind) for i in range(count)],loop))
    for side in ('cells','products','water'):
        animations.append(('meter_'+side,[[('meter_'+side+'_0','meter_'+side+'_'+str(2+4*((n-2)//4) if side=='water' and n>1 else n),dict(x=0,y=0))] for n in range(51)],False))
    # The build icon is an illustrative assembled view, not an inventory claim.
    icon_canvas=Image.new('RGBA',(430,400));origin=(215,370)
    def paste(image,x,y):icon_canvas.alpha_composite(image,(round(origin[0]+x-image.width/2),round(origin[1]-y-image.height/2)))
    paste(wheel_back,*wheel_pos);paste(next(img for n,img,_ in sprites if n=='motion_0'),*wheel_pos);paste(body,0,height/2)
    cells=next(img for n,img,_ in sprites if n=='meter_cells_45').copy()
    paste(cells,*culture_pos);water_icon=next(img for n,img,_ in sprites if n=='meter_water_42');paste(water_icon.resize(culture_size,Image.Resampling.LANCZOS),*culture_pos)
    ui=legacy.icon(icon_canvas);sprites.append(('ui_0',ui,(.5,.5)));animations.append(('ui',[[('ui_0','ui_0',dict(x=0,y=0))]],True))
    # Prune only obsolete generated water samples from this compiler's own
    # source folder, so Kanimal cannot accidentally import a stale sample.
    expected={name+'.png' for name,_,_ in sprites}
    for stale in (SOURCE/'baiye_culture_f').glob('meter_water_*.png'):
        if stale.name not in expected:stale.unlink()
    legacy.export('baiye_culture',sprites,animations,kanimal,source_name='baiye_culture_f')
    metadata={'bodySourceBounds':box,'bodySize':body.size,'worldSize':[3.96,height*.01],'cultureMaskBounds':culture_box,'cultureTargets':gauge_pos,'layerPositions':{'wheel':wheel_pos,'flows':flow_pos},'meterScales':{'cells':1,'products':1,'water':2},'algaeMorphology':'short-flat-forked','matureClumps':len(plants),'waterUsesRealInventory':True,'interiorOpaque':True,'wheelMount':'horizontal-tray-pump','wheelApertureBounds':aperture_box,'wheelSourceCenter':wheel_center,'wheelProjectedSize':rotor_size,'wheelShaftEnds':[wheel_center,wheel_rear],'trayMountHeight':750}
    (SOURCE/'baiye_culture_f/layout.json').write_text(json.dumps(metadata,indent=2),encoding='utf-8')
    print('F built:',body.size,'source pixels; culture mask',culture_size,'windows',[r.getbbox() for r in regions])
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--kanimal',required=True);build(p.parse_args().kanimal)
