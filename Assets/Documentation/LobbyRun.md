# Cleaner404: Lobby and run
Open Assets/Scenes/Lobby.unity, Play. Build list starts in Lobby.
WASD/arrows/joystick: move. F/context button: interact. Space: dash.
Game: mouse/J/attack button shoot or hold charge; Q switches weapon; E/skill button uses skill.
Lobby: four character stations, four weapons, upgrade guide, supply chest and portal. Quick selection buttons support touch.
Run: 8 rooms plus boss. Enemy budgets 6,8,10,12,14,16,18,20 =104. Concurrent caps 3,4,4,5,5,6,6,7.
Each wave has a finite queue, refills when alive count is low, spawn warning 0.8s, minimum 3 world units from player, checks solid colliders again before spawn.
Room encounters: Assets/ScriptableObjects/Encounters/Room_*.asset.
Enemy prefabs: health 10/12/14/26, contact 1/1/2/2. Drone/tank bullets 1 damage. Boss 280 HP, contact/bullets/laser 2 damage.
Boss has 3 health phases, rotating bullet patterns, a fixed warning laser, maximum 4 summoned minions total, at most 3 alive. Boss death clears surviving minions before victory.
After regular rooms: 40 energy, 1 HP if below 60%, choose one of three distinct upgrades. Nine upgrade types, each cap 3. Run modifiers reset on restart/new run.
Upgrade sprites, frame, props, portal and CMS boss sprites are original generated art.
Boss atlas: Assets/Art/Enemies/Bosses/CMSCore/CMSCore_Atlas.png. 4 columns, 3 rows Idle/Attack/Death, 128px cells, 28PPU, Point, binary transparency. Animations separate, no locomotion sprite needed because boss hovers.
Lobby uses foundation-only Floor.png plus independent props, actors, walls/colliders and interactions. DressedReference.png is a concept reference only.
Art source, prompts, processor/QC and reference: ArtSource/LobbyRun_20261014.
Backup of prior scripts/scenes/prefabs/assets: Backups/LobbyRun_*.
Reference pages: https://soul-knight.fandom.com/wiki/Living_Room
https://soul-knight.fandom.com/wiki/Buffs
https://soul-knight.fandom.com/wiki/Bosses#Floor_1
This is a custom nine-room prototype adapting those general ideas to the CMS story, with original assets.
Result panels show CHƠI LẠI / VỀ SẢNH / THOÁT GAME on death and victory. Replay resets the run while retaining the selected loadout. Quit stops Play in the Unity Editor and exits the built application.
Editor preview: Dungeon Cleaner > Test View > Hiện bảng chết / Hiện bảng thắng / Hiện bảng nâng cấp while Game is playing.

Each regular room has two finite waves. Wave budgets 3,4,5,6,7,8,9,10; late waves keep a queue beyond the alive cap and refill after kills. Room clear also removes enemy projectiles.
Verification: VerifyLobbyRun-report.json (347 checks), VerifyResultButtons-report.json, VerifyRefill-report.json. These exercise automated flow and budgets, not human difficulty/play-feel validation.
