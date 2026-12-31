"""Original two-tone pressed algae loaf. Export object and inventory KAnim frames."""
from pathlib import Path
from PIL import Image, ImageDraw
from runpy import run_path
import sys

assets = run_path(str(Path(__file__).with_name("build-anims.py")))
im = Image.new("RGBA", (512, 512))
draw = ImageDraw.Draw(im)
ink = "#372435"

def slab(points, color, width=0, edge=ink):
    points = [(4*x, 4*y) for x,y in points]
    draw.polygon(points, fill=color)
    if width:
        draw.line(points+[points[0]], fill=edge, width=4*width, joint="curve")

slab([(6,55),(10,43),(64,19),(79,20),(117,39),(122,48),(119,78),(71,106),(56,109),(12,86),(6,79)],"#a03f57",5)
slab([(10,61),(54,83),(64,83),(64,105),(56,106),(12,84),(9,79)],"#db6764")
slab([(9,65),(56,88),(66,88),(119,60),(119,67),(67,96),(55,96),(10,73)],"#ffb393")
slab([(65,84),(70,81),(70,102),(65,105)],"#88364f")
slab([(6,54),(10,43),(64,19),(79,20),(117,39),(121,46),(118,55),(66,83),(54,82),(10,61)],"#ff9178",4)
slab([(12,47),(63,24),(78,24),(109,39),(70,30),(27,51),(14,55)],"#ffdaa2")
for x,y in [(27,55),(45,62),(61,70)]:
    slab([(x,y),(x+39,y-20),(x+46,y-19),(x+43,y-15),(x+6,y+3)],"#a94757")
    slab([(x+4,y+3),(x+42,y-15),(x+42,y-13),(x+9,y+5)],"#ffd3a1")
for x,y in [(22,78),(39,85),(84,84),(103,75),(94,52)]:
    draw.ellipse((4*x,4*y,4*x+15,4*y+10),fill="#713951")
slab([(87,30),(88,17),(96,9),(100,20),(97,29),(110,23),(116,24),(108,34),(93,38)],"#59ada1",3)
slab([(91,30),(92,18),(96,14),(95,24)],"#b1e59d")
im=im.resize((128,128),Image.Resampling.LANCZOS)
sprites=[("object_0",im,(.5,.5)),("ui_0",assets["icon"](im),(.5,.5))]
frames=[(key,[[(key+"_0",key+"_0",dict(x=0,y=0,scale_x=k,scale_y=k))]],True) for key,k in (("object",.5),("ui",1))]
assets["export"]("baiye_culture_meat",sprites,frames,sys.argv[1])
