// Gắn AI (BioSlime) vào 9 prefab MonsterPack và chuyển chúng vào Resources
// để tầng 3 nạp được bằng Resources.Load lúc chạy.
// Chạy: node Tools/monsterpack_ai.mjs
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';

const SRC = 'Assets/Prefabs/Enemies/MonsterPack';
const DST = 'Assets/Resources/Enemies/MonsterPack';
const BIOSLIME_GUID = '7e4a77071d2cdea4f96502eb00397529';

const stats = {
  'PF_Monster_Slime': { name: 'Bùn Xanh', hp: 34, speed: 2.4, dmg: 1 },
  'PF_Monster_Fire_Slime': { name: 'Bùn Lửa', hp: 42, speed: 2.9, dmg: 1 },
  'PF_Monster_Ice_Slime': { name: 'Bùn Băng', hp: 46, speed: 2.3, dmg: 1 },
  'PF_Monster_Orc_1': { name: 'Orc Lính', hp: 80, speed: 2.1, dmg: 2 },
  'PF_Monster_Orc_2': { name: 'Orc Đội Nặng', hp: 105, speed: 2.0, dmg: 2 },
  'PF_Monster_Orc_3': { name: 'Orc Chúa', hp: 155, speed: 1.9, dmg: 3 },
  'PF_Monster_Vampire_1': { name: 'Ma Cà Rồng Nhỏ', hp: 40, speed: 4.0, dmg: 1 },
  'PF_Monster_Vampire_2': { name: 'Ma Cà Rồng Săn', hp: 54, speed: 4.4, dmg: 2 },
  'PF_Monster_Vampire_3': { name: 'Ma Cà Rồng Chúa', hp: 72, speed: 4.6, dmg: 2 }
};

function fileIdFor(seed) {
  const hex = crypto.createHash('md5').update(seed).digest('hex').slice(0, 15);
  return BigInt('0x' + hex).toString();
}

fs.mkdirSync(DST, { recursive: true });

const names = fs.readdirSync(SRC).filter((f) => f.endsWith('.prefab'));
let patched = 0;

for (const file of names) {
  const base = path.basename(file, '.prefab');
  const config = stats[base] || { name: base, hp: 40, speed: 2.5, dmg: 1 };
  let text = fs.readFileSync(path.join(SRC, file), 'utf8');

  if (!text.includes(BIOSLIME_GUID)) {
    const goMatch = text.match(/^--- !u!1 &(\d+)\nGameObject:/m);
    if (!goMatch) throw new Error('Không thấy GameObject gốc trong ' + file);
    const goId = goMatch[1];

    const blockStart = text.indexOf(goMatch[0]);
    const nextDoc = text.indexOf('\n--- !u!', blockStart + 5);
    const blockEnd = nextDoc === -1 ? text.length : nextDoc;
    const block = text.slice(blockStart, blockEnd);

    const lastComponent = block.lastIndexOf('- component: {fileID:');
    if (lastComponent === -1) throw new Error('Không thấy danh sách component trong ' + file);
    const lineEnd = block.indexOf('\n', lastComponent);

    const newId = fileIdFor('monsterpack-ai:' + base);
    const withComponent =
      block.slice(0, lineEnd + 1) +
      `  - component: {fileID: ${newId}}\n` +
      block.slice(lineEnd + 1);

    text = text.slice(0, blockStart) + withComponent + text.slice(blockEnd);

    text = text.trimEnd() + '\n' + `--- !u!114 &${newId}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: ${goId}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {fileID: 11500000, guid: ${BIOSLIME_GUID}, type: 3}
  m_Name: 
  m_EditorClassIdentifier: 
  enemyName: ${config.name}
  maxHealth: ${config.hp}
  currentHealth: 0
  moveSpeed: ${config.speed}
  contactDamage: ${config.dmg}
  attackCooldown: 1
  crystalDropChance: 0.85
  healthDropChance: 0.18
  energyDropChance: 0.6
  alwaysEngaged: 0
  wanderRadius: 4
  wanderSpeedScale: 0.45
  wanderPause: 1.4
`;
    patched++;
  }

  fs.writeFileSync(path.join(DST, file), text);
  const metaPath = path.join(SRC, file + '.meta');
  if (fs.existsSync(metaPath)) fs.copyFileSync(metaPath, path.join(DST, file + '.meta'));
  fs.unlinkSync(path.join(SRC, file));
  if (fs.existsSync(metaPath)) fs.unlinkSync(metaPath);
}

const srcMeta = SRC + '.meta';
if (fs.existsSync(srcMeta)) fs.unlinkSync(srcMeta);
try { fs.rmdirSync(SRC); } catch (e) { /* còn file lạ thì để nguyên */ }

console.log(`Đã gắn AI cho ${patched} prefab và chuyển sang ${DST}`);
