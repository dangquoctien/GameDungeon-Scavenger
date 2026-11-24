from pathlib import Path
from PIL import Image
import json, runpy, traceback
root=Path(r"C:\My project")
base=root/"ArtSource"/"SpriteBuild_20261014"
report={}
def render(folder):
    meta=json.loads((folder/"pipeline-meta.json").read_text())
    source=Image.open(folder/"raw-sheet-clean.png").convert("RGBA")
    cells=[]
    for i,info in enumerate(meta["frames"]):
        crop=source.crop(tuple(info["source_box"])).crop(tuple(info["crop_bbox"]))
        crop=crop.resize(tuple(info["output_size"]),Image.Resampling.NEAREST)
        crop.putalpha(crop.getchannel("A").point(lambda a:255 if a>=128 else 0))
        cell=Image.new("RGBA",(64,64),(0,0,0,0))
        cell.alpha_composite(crop,tuple(info["paste_position"]))
        bbox=cell.getbbox()
        if not bbox or bbox[0]<=0 or bbox[1]<=0 or bbox[2]>=64 or bbox[3]>=64:
            raise ValueError("Nearest output touched cell edge: "+str(folder)+" "+str(i))
        cell.save(folder/(meta["frame_labels"][i]+".png"))
        cells.append(cell)
    sheet=Image.new("RGBA",(meta["cols"]*64,meta["rows"]*64),(0,0,0,0))
    for i,cell in enumerate(cells):sheet.alpha_composite(cell,((i%meta["cols"])*64,(i//meta["cols"])*64))
    sheet.save(folder/"sheet-transparent.png")
    cells[0].save(folder/"animation.gif",save_all=True,append_images=cells[1:],duration=100,loop=0,disposal=2)
    qc={"frames":len(cells),"empty":0,"edgeTouch":0,"resampling":"nearest","alpha":"binary","geometry":"same shared scale and positions from processor"}
    (folder/"nearest-qc.json").write_text(json.dumps(qc,indent=2))
    return sheet,qc
try:
    for name in ["Knight","Rogue","Witch","Assassin"]:
        w,wqc=render(base/name/"walk");d,dqc=render(base/name/"death")
        final=root/"Assets"/"Art"/"Characters"/"Playable"/name
        w.save(final/(name+"_Walk.png"));d.save(final/(name+"_Death.png"))
        atlas=Image.new("RGBA",(256,320),(0,0,0,0));atlas.alpha_composite(w,(0,0))
        for i in range(4):atlas.alpha_composite(d.crop(((i%2)*64,(i//2)*64,(i%2+1)*64,(i//2+1)*64)),(i*64,256))
        atlas.save(final/(name+"_Atlas.png"));report[name]={"walk":wqc,"death":dqc}
    w,qc=render(base/"Weapons"/"processed")
    w.save(root/"Assets"/"Art"/"Weapons"/"Generated"/"Weapons_Atlas.png");report["Weapons"]=qc
    runpy.run_path(str(root/"AgentScripts"/"BuildSpritePreview.py"),run_name="__main__")
    (base/"Final-pixel-QC.json").write_text(json.dumps({"success":True,"assets":report},indent=2))
except Exception:
    (base/"Final-pixel-QC.json").write_text(json.dumps({"success":False,"error":traceback.format_exc()},indent=2))
