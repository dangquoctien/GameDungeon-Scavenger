from pathlib import Path
import json, sys, subprocess, shutil, traceback
from PIL import Image
ROOT=Path(r"C:\My project")
OUT=ROOT/"ArtSource"/"SpriteBuild_20261014"
STATUS=OUT/"status.json"
PROCESSOR=Path(r"C:\Users\Admin\.codex\skills\generate2dsprite\scripts\generate2dsprite.py")
def status(data):
    STATUS.write_text(json.dumps(data,indent=2),encoding="utf-8")
def process(source,target,mode,rows,cols,dest,extra):
    args=[sys.executable,str(PROCESSOR),"process","--input",str(source),"--target",target,"--mode",mode,"--rows",str(rows),"--cols",str(cols),"--output-dir",str(dest),"--cell-size","64","--fit-scale","0.80","--trim-border","0","--align","bottom","--scale-strategy","preserve","--component-mode","largest","--shared-scale","--strict-qc"]+extra
    run=subprocess.run(args,capture_output=True,text=True,encoding="utf-8")
    (dest.parent/(dest.name+"-process.log")).write_text(run.stdout+"\n"+run.stderr,encoding="utf-8")
    if run.returncode:
        raise RuntimeError("Processor failed for "+str(dest)+": "+run.stderr[-1500:]+" "+run.stdout[-1500:])
    return json.loads((dest/"pipeline-meta.json").read_text(encoding="utf-8"))
try:
    OUT.mkdir(parents=True,exist_ok=True)
    config=json.loads((ROOT/"AgentScripts"/"sprite-config.json").read_text(encoding="utf-8"))
    summaries={}
    for c in ([] if "--weapons-only" in sys.argv else config["characters"]):
        name=c["name"];folder=OUT/name;folder.mkdir(parents=True,exist_ok=True)
        for action in ["walk","death"]:
            shutil.copy2(c[action],folder/(action+"-raw.png"))
            (folder/(action+"-prompt.txt")).write_text(c[action+"Prompt"],encoding="utf-8")
            grid=4 if action=="walk" else 2
            Image.open(c[action]).convert("RGBA").resize((256*grid,256*grid),Image.Resampling.NEAREST).save(folder/(action+"-canonical.png"))
        profile=folder/"character-scale-profile.json"
        walk=process(folder/"walk-canonical.png","player","player_sheet",4,4,folder/"walk",
            ["--write-scale-profile",str(profile),"--profile-name",name,"--max-body-scale-cv","0.08","--max-anchor-y-std","0.05"])
        # Falling has intentionally compressed body silhouettes; keep the same magnification and inspect it visually.
        death=process(folder/"death-canonical.png","player","death",2,2,folder/"death",
            ["--scale-profile",str(profile),"--max-profile-scale-drift","1.0"])
        final=ROOT/"Assets"/"Art"/"Characters"/"Playable"/name
        final.mkdir(parents=True,exist_ok=True)
        w=Image.open(folder/"walk"/"sheet-transparent.png").convert("RGBA")
        d=Image.open(folder/"death"/"sheet-transparent.png").convert("RGBA")
        w.save(final/(name+"_Walk.png"));d.save(final/(name+"_Death.png"))
        atlas=Image.new("RGBA",(256,320),(0,0,0,0));atlas.paste(w,(0,0))
        for i in range(4):
            cell=d.crop(((i%2)*64,(i//2)*64,(i%2+1)*64,(i//2+1)*64))
            atlas.paste(cell,(i*64,256))
        atlas.save(final/(name+"_Atlas.png"))
        shutil.copy2(profile,final/"character-scale-profile.json")
        summaries[name]={"walk":walk.get("qc_summary"),"death":death.get("qc_summary"),"atlas":str(final/(name+"_Atlas.png"))}
        status({"state":"processing","completed":list(summaries),"summaries":summaries})
    folder=OUT/"Weapons";folder.mkdir(exist_ok=True)
    shutil.copy2(config["weapons"],folder/"weapons-raw.png")
    (folder/"prompt.txt").write_text(config["weaponPrompt"],encoding="utf-8")
    Image.open(config["weapons"]).convert("RGBA").resize((512,512),Image.Resampling.NEAREST).save(folder/"weapons-canonical.png")
    weapons=process(folder/"weapons-canonical.png","asset","prop_pack",2,2,folder/"processed",["--align","center"])
    final=ROOT/"Assets"/"Art"/"Weapons"/"Generated";final.mkdir(parents=True,exist_ok=True)
    shutil.copy2(folder/"processed"/"sheet-transparent.png",final/"Weapons_Atlas.png")
    summaries["Weapons"]=weapons.get("qc_summary")
    status({"state":"completed","summaries":summaries})
except Exception as e:
    status({"state":"failed","error":str(e),"trace":traceback.format_exc()})
