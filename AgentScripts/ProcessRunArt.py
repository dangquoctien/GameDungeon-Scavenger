from pathlib import Path
from PIL import Image
import json,shutil,subprocess,sys,traceback
root=Path(r"C:\My project")
out=root/"ArtSource/LobbyRun_20261014"
out.mkdir(parents=True,exist_ok=True)
config=json.loads((root/"AgentScripts/run-art.json").read_text(encoding="utf-8"))
processor=Path(r"C:\Users\Admin\.codex\skills\generate2dsprite\scripts\generate2dsprite.py")
report={}
def render(folder,size):
 meta=json.loads((folder/"pipeline-meta.json").read_text())
 source=Image.open(folder/"raw-sheet-clean.png").convert("RGBA")
 cells=[]
 for i,info in enumerate(meta["frames"]):
  crop=source.crop(tuple(info["source_box"])).crop(tuple(info["crop_bbox"]))
  crop=crop.resize(tuple(info["output_size"]),Image.Resampling.NEAREST)
  crop.putalpha(crop.getchannel("A").point(lambda a:255 if a>=128 else 0))
  cell=Image.new("RGBA",(size,size));cell.alpha_composite(crop,tuple(info["paste_position"]))
  box=cell.getbbox()
  if not box or box[0]<=0 or box[1]<=0 or box[2]>=size or box[3]>=size:raise ValueError("Edge or empty "+str(folder)+str(i))
  cell.save(folder/("frame_"+str(i)+".png"));cells.append(cell)
 sheet=Image.new("RGBA",(meta["cols"]*size,meta["rows"]*size))
 for i,cell in enumerate(cells):sheet.alpha_composite(cell,((i%meta["cols"])*size,(i//meta["cols"])*size))
 sheet.save(folder/"nearest.png")
 report[folder.parent.name]={"frames":len(cells),"empty":0,"edge":0,"alpha":"binary","resample":"nearest"}
 return cells,sheet
try:
 for key,src in config.items():shutil.copy2(src,out/(key+"-raw.png"))
 dest=root/"Assets/Art/Environments/Lobby";dest.mkdir(parents=True,exist_ok=True)
 Image.open(config["floor"]).resize((832,448),Image.Resampling.NEAREST).save(dest/"Floor.png")
 shutil.copy2(config["dressed"],out/"DressedReference.png")
 for key,rows,cols,size in [("portal",1,1,256),("frame",1,1,512),("icons",3,3,128),("props",2,2,128),("idle",2,2,128),("attack",2,2,128),("death",2,2,128)]:
  folder=out/key;folder.mkdir(exist_ok=True)
  raw=Image.open(config[key]).convert("RGBA")
  # Canonical square cells preserve the raw aspect ratio, never stretch the boss.
  canonical=Image.new("RGBA",(256*cols,256*rows),(255,0,255,255))
  for i in range(rows*cols):
   x=i%cols;y=i//cols
   cell=raw.crop((round(x*raw.width/cols),round(y*raw.height/rows),round((x+1)*raw.width/cols),round((y+1)*raw.height/rows)))
   cell.thumbnail((256,256),Image.Resampling.NEAREST)
   canonical.alpha_composite(cell,(x*256+(256-cell.width)//2,y*256+(256-cell.height)//2))
  canonical.save(folder/"canonical.png")
  processed=folder/"processed"
  args=[sys.executable,str(processor),"process","--input",str(folder/"canonical.png"),"--target","asset","--mode",key,"--rows",str(rows),"--cols",str(cols),"--output-dir",str(processed),"--cell-size",str(size),"--fit-scale","0.80","--trim-border","0","--align","center","--scale-strategy","preserve","--component-mode","all","--shared-scale","--strict-qc"]
  if key=="idle":args+=["--write-scale-profile",str(out/"boss-scale.json")]
  if key in ("attack","death"):args+=["--scale-profile",str(out/"boss-scale.json"),"--max-profile-scale-drift","1.0"]
  p=subprocess.run(args,capture_output=True,text=True,encoding="utf-8")
  (folder/"process.log").write_text(p.stdout+"\n"+p.stderr,encoding="utf-8")
  if p.returncode:raise RuntimeError(key+" "+p.stdout[-1300:]+p.stderr[-1000:])
  cells,sheet=render(processed,size)
  if key in ("portal","frame"):sheet.save(dest/(key.title()+".png"))
  elif key=="props":sheet.save(dest/"Props.png")
  elif key=="icons":
   d=root/"Assets/Art/UI/Upgrades";d.mkdir(exist_ok=True);sheet.save(d/"Icons.png")
  else:
   d=root/"Assets/Art/Enemies/Bosses/CMSCore";d.mkdir(parents=True,exist_ok=True)
   strip=Image.new("RGBA",(512,128))
   for i,c in enumerate(cells):strip.alpha_composite(c,(i*128,0))
   strip.save(d/(key.title()+".png"))
   if key=="idle":atlas=Image.new("RGBA",(512,384))
   atlas.alpha_composite(strip,(0,{"idle":0,"attack":128,"death":256}[key]))
   if key=="death":atlas.save(d/"CMSCore_Atlas.png")
   frames=[c.resize((512,512),Image.Resampling.NEAREST) for c in cells]
   frames[0].save(d/(key.title()+".gif"),save_all=True,append_images=frames[1:],duration=180,loop=0,disposal=2)
 (out/"status.json").write_text(json.dumps({"success":True,"qc":report},indent=2))
except Exception:
 (out/"status.json").write_text(json.dumps({"success":False,"error":traceback.format_exc()},indent=2))
