from PIL import Image
from pathlib import Path
p=Path(r"C:\My project\Assets\Art\Environments\Lobby\Frame.png")
im=Image.open(p).convert("RGBA")
im.crop(im.getbbox()).save(p)
