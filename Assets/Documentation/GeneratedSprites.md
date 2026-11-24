# Generated sprite assets
Created with the built-in image generator on 2026-10-14. These are new images, not downloads of Soul Knight's original sprites.
Characters: Knight, Rogue, Witch, Assassin. Each has a 256x320 transparent atlas, 64x64 cells:
Rows 1-4: Down, Left, Right, Up locomotion; four frames per row. Column 1 is also the idle pose.
Row 5: four death frames.
Weapons: Blowpipe, Bomber, Bow Plus, Broom; 128x128 transparent atlas, 64x64 cells.

Final PNGs: Assets/Art/Characters/Playable/<Name>/ and Assets/Art/Weapons/Generated/.
Source images, per-frame PNGs, previews, processing logs, QC reports and exact prompts: ArtSource/SpriteBuild_20261014/.
The raw magenta images are production intermediates; Unity uses transparent atlases.
Body imports: Point filtering, no mipmaps or compression, 40 pixels per unit, consistent pivot.
Weapons use 60 pixels per unit with a grip-oriented pivot.
Controllers use instant state changes, directional idle/walk and a one-shot death.
The old PlayerSpriteFlip component is disabled for the generated directional artwork to avoid mirroring a left-facing sprite twice.
Switch characters using Dungeon Cleaner > Character before Play as before.
Only visual asset references and Animator controllers were changed. Movement, physics and skill code are unchanged.
Restorable copies of the previous references and prefabs are in Backups/GeneratedSprites_*.

Final PNGs were resampled with nearest-neighbor and binary alpha to preserve crisp pixel edges. Full prompt set: AgentScripts/sprite-config.json.
