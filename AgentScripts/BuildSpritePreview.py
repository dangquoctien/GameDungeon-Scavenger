from pathlib import Path
from PIL import Image
import json
root=Path(r"C:\My project")
out=root/"Assets"/"Documentation"/"SpritePreviews"
out.mkdir(parents=True,exist_ok=True)
names=["Knight","Rogue","Witch","Assassin"]
atlases=[Image.open(root/"Assets"/"Art"/"Characters"/"Playable"/n/(n+"_Atlas.png")).convert("RGBA") for n in names]
weapons=Image.open(root/"Assets"/"Art"/"Weapons"/"Generated"/"Weapons_Atlas.png").convert("RGBA")
frames=[]
for phase in range(4):
    canvas=Image.new("RGBA",(256,128),(0,0,0,0))
    for i,atlas in enumerate(atlases):
        canvas.paste(atlas.crop((phase*64,0,(phase+1)*64,64)),(i*64,0))
        weapon=weapons.crop(((i%2)*64,(i//2)*64,(i%2+1)*64,(i//2+1)*64))
        canvas.paste(weapon,(i*64,64))
    frames.append(canvas.resize((768,384),Image.Resampling.NEAREST))
frames[0].save(out/"CharactersWeapons_Preview.png")
frames[0].save(out/"CharactersWeapons_Walk.gif",save_all=True,append_images=frames[1:],duration=100,loop=0,disposal=2)
summary={}
for name in names:
    summary[name]={a:json.loads((root/"ArtSource"/"SpriteBuild_20261014"/name/a/"pipeline-meta.json").read_text())["qc_summary"] for a in ["walk","death"]}
summary["Weapons"]=json.loads((root/"ArtSource"/"SpriteBuild_20261014"/"Weapons"/"processed"/"pipeline-meta.json").read_text())["qc_summary"]
(root/"ArtSource"/"SpriteBuild_20261014"/"QC-summary.json").write_text(json.dumps(summary,indent=2))
