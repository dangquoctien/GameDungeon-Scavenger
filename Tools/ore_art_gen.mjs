// Sinh art mỏ quặng cho Dungeon Scavenger.
// Chạy: node Tools/ore_art_gen.mjs
// Kết quả: Assets/Resources/Art/Ore/*.png (+ .meta) và Tools/preview_ore.png (ảnh xem trước 6x).
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import crypto from 'node:crypto';

const W = 64;
const H = 48;
const OUT_DIR = 'Assets/Resources/Art/Ore';
const PREVIEW = 'Tools/preview_ore.png';

// ---------- PNG ----------
const crcTable = (() => {
  const t = new Int32Array(256);
  for (let n = 0; n < 256; n++) {
    let c = n;
    for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
    t[n] = c;
  }
  return t;
})();

function crc32(buf) {
  let c = -1;
  for (let i = 0; i < buf.length; i++) c = crcTable[(c ^ buf[i]) & 0xff] ^ (c >>> 8);
  return (c ^ -1) >>> 0;
}

function chunk(type, data) {
  const len = Buffer.alloc(4);
  len.writeUInt32BE(data.length, 0);
  const body = Buffer.concat([Buffer.from(type, 'ascii'), data]);
  const crc = Buffer.alloc(4);
  crc.writeUInt32BE(crc32(body), 0);
  return Buffer.concat([len, body, crc]);
}

function encodePng(width, height, rgba) {
  const ihdr = Buffer.alloc(13);
  ihdr.writeUInt32BE(width, 0);
  ihdr.writeUInt32BE(height, 4);
  ihdr[8] = 8; ihdr[9] = 6; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
  const stride = width * 4;
  const raw = Buffer.alloc((stride + 1) * height);
  for (let y = 0; y < height; y++) {
    raw[y * (stride + 1)] = 0;
    rgba.copy(raw, y * (stride + 1) + 1, y * stride, (y + 1) * stride);
  }
  return Buffer.concat([
    Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]),
    chunk('IHDR', ihdr),
    chunk('IDAT', zlib.deflateSync(raw, { level: 9 })),
    chunk('IEND', Buffer.alloc(0))
  ]);
}

// ---------- màu ----------
const rgb = (hex) => [(hex >> 16) & 255, (hex >> 8) & 255, hex & 255];

const ROCK = {
  deep: rgb(0x232130),
  dark: rgb(0x322f42),
  mid: rgb(0x45415a),
  light: rgb(0x585471),
  hi: rgb(0x706b8b),
  outline: rgb(0x14121c)
};

const TIERS = {
  blue: { dark: rgb(0x123f66), mid: rgb(0x2f8ade), light: rgb(0x74caff), white: rgb(0xe8f8ff), glow: rgb(0x40aaff) },
  red: { dark: rgb(0x5a1710), mid: rgb(0xd8402c), light: rgb(0xff9678), white: rgb(0xfff0e8), glow: rgb(0xff5a3c) },
  gold: { dark: rgb(0x684604), mid: rgb(0xe8a82a), light: rgb(0xffd97a), white: rgb(0xfffce8), glow: rgb(0xffc846) }
};

// ---------- tiện ích pixel ----------
function newImage() {
  return {
    buf: Buffer.alloc(W * H * 4),
    rock: new Uint8Array(W * H),
    solid: new Uint8Array(W * H)
  };
}

function opaque(img, x, y, color) {
  x = Math.round(x); y = Math.round(y);
  if (x < 0 || y < 0 || x >= W || y >= H) return;
  const i = (y * W + x) * 4;
  img.buf[i] = color[0]; img.buf[i + 1] = color[1]; img.buf[i + 2] = color[2]; img.buf[i + 3] = 255;
}

function blend(img, x, y, color, alpha) {
  x = Math.round(x); y = Math.round(y);
  if (alpha <= 0 || x < 0 || y < 0 || x >= W || y >= H) return;
  const i = (y * W + x) * 4;
  const da = img.buf[i + 3] / 255;
  const na = alpha + da * (1 - alpha);
  if (na <= 0) return;
  for (let k = 0; k < 3; k++) img.buf[i + k] = Math.round((color[k] * alpha + img.buf[i + k] * da * (1 - alpha)) / na);
  img.buf[i + 3] = Math.round(na * 255);
}

function alphaAt(img, x, y) {
  if (x < 0 || y < 0 || x >= W || y >= H) return 0;
  return img.buf[(y * W + x) * 4 + 3];
}

function mulberry32(seed) {
  let a = seed >>> 0;
  return function () {
    a = (a + 0x6d2b79f5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), 1 | t);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function fillPolygon(img, mask, poly) {
  let minY = 0, maxY = H - 1;
  for (let y = minY; y <= maxY; y++) {
    const cy = y + 0.5;
    const xs = [];
    for (let i = 0; i < poly.length; i++) {
      const [x1, y1] = poly[i];
      const [x2, y2] = poly[(i + 1) % poly.length];
      if ((y1 <= cy && y2 > cy) || (y2 <= cy && y1 > cy)) {
        xs.push(x1 + ((cy - y1) / (y2 - y1)) * (x2 - x1));
      }
    }
    xs.sort((a, b) => a - b);
    for (let i = 0; i + 1 < xs.length; i += 2) {
      const from = Math.round(xs[i]);
      const to = Math.round(xs[i + 1]);
      for (let x = from; x < to; x++) {
        if (x < 0 || x >= W || y < 0 || y >= H) continue;
        mask[y * W + x] = 1;
      }
    }
  }
}

/// Một tảng đá riêng: polyline 8 cạnh, 2 mặt phẳng sáng/tối, viền tối riêng.
function drawStone(img, cx, cy, rx, ry, seed, tone) {
  const rnd = mulberry32(seed);
  const poly = [];
  const n = 8;
  for (let i = 0; i < n; i++) {
    const a = (i / n) * Math.PI * 2 + Math.PI / 8;
    const k = 0.86 + rnd() * 0.26;
    poly.push([cx + Math.cos(a) * rx * k, cy + Math.sin(a) * ry * k]);
  }

  const mask = new Uint8Array(W * H);
  fillPolygon(img, mask, poly);

  for (let y = 0; y < H; y++) {
    for (let x = 0; x < W; x++) {
      if (!mask[y * W + x]) continue;
      const nx = (x + 0.5 - cx) / rx;
      const ny = (y + 0.5 - cy) / ry;
      let color;
      if (nx * 0.55 + ny * 0.85 < -0.25) color = tone.light;
      else if (nx * 0.55 + ny * 0.85 > 0.3) color = tone.dark;
      else color = tone.body;

      const r = rnd();
      if (r > 0.975) color = tone.light;
      else if (r < 0.02) color = tone.dark;

      opaque(img, x, y, color);
      img.rock[y * W + x] = 1;
      img.solid[y * W + x] = 1;
    }
  }

  // viền tối bao quanh riêng tảng đá này để đọc ra từng cục
  for (let y = 0; y < H; y++)
    for (let x = 0; x < W; x++) {
      if (mask[y * W + x]) continue;
      let edge = false;
      for (let dy = -1; dy <= 1 && !edge; dy++)
        for (let dx = -1; dx <= 1; dx++) {
          const nx2 = x + dx, ny2 = y + dy;
          if (nx2 < 0 || ny2 < 0 || nx2 >= W || ny2 >= H) continue;
          if (mask[ny2 * W + nx2]) { edge = true; break; }
        }
      if (!edge) continue;
      opaque(img, x, y, ROCK.outline);
      img.solid[y * W + x] = 1;
    }
}

function drawRock(img, seed, tier) {
  const rnd = mulberry32(seed);
  const j = (k) => (rnd() - 0.5) * k;
  const stones = [
    [25 + j(2), 33 + j(2), 11 + j(1.5), 9 + j(1.5), { body: ROCK.mid, light: ROCK.light, dark: ROCK.dark }],
    [37 + j(2), 34 + j(2), 10 + j(1.5), 10 + j(1.5), { body: ROCK.dark, light: ROCK.mid, dark: ROCK.deep }],
    [19 + j(2), 40 + j(1), 8 + j(1.5), 6 + j(1), { body: ROCK.dark, light: ROCK.mid, dark: ROCK.deep }],
    [34 + j(2), 41 + j(1), 9 + j(1.5), 6 + j(1), { body: ROCK.mid, light: ROCK.light, dark: ROCK.dark }]
  ];

  for (let i = 0; i < stones.length; i++) {
    const [cx, cy, rx, ry, tone] = stones[i];
    drawStone(img, cx, cy, rx, ry, seed + i * 91, tone);
  }

  // ánh khoáng màu bám trên mặt đá
  const sparkle = mulberry32(seed * 13 + 29);
  for (let y = 0; y < H; y++)
    for (let x = 0; x < W; x++) {
      if (!img.rock[y * W + x]) continue;
      if (sparkle() > 0.035) continue;
      const i = (y * W + x) * 4;
      const c = mix([img.buf[i], img.buf[i + 1], img.buf[i + 2]], tier.mid, 0.35);
      img.buf[i] = c[0]; img.buf[i + 1] = c[1]; img.buf[i + 2] = c[2];
    }
}

// ---------- vẽ ----------
function drawShadow(img, cx, cy, rx, ry, strength) {
  for (let y = 0; y < H; y++) {
    for (let x = 0; x < W; x++) {
      const nx = (x + 0.5 - cx) / rx;
      const ny = (y + 0.5 - cy) / ry;
      const d = nx * nx + ny * ny;
      if (d > 1) continue;
      const falloff = Math.pow(1 - d, 1.3);
      blend(img, x, y, [8, 6, 14], falloff * strength);
    }
  }
}

function mix(a, b, t) {
  return [Math.round(a[0] + (b[0] - a[0]) * t), Math.round(a[1] + (b[1] - a[1]) * t), Math.round(a[2] + (b[2] - a[2]) * t)];
}

function drawPrism(img, cx, baseY, tipY, halfW, lean, tier, dull) {
  const body = dull ? mix(tier.mid, ROCK.mid, 0.45) : tier.mid;
  const light = dull ? mix(tier.light, ROCK.light, 0.45) : tier.light;
  const dark = dull ? mix(tier.dark, ROCK.deep, 0.35) : tier.dark;
  for (let y = Math.round(tipY); y <= Math.round(baseY); y++) {
    const t = (baseY - y) / Math.max(1, baseY - tipY);
    let hw = halfW * (1 - t * 0.34);
    if (t > 0.82) hw *= 0.62;
    if (t > 0.95) hw *= 0.4;
    const px = cx + lean * t;
    const left = Math.round(px - hw);
    const right = Math.round(px + hw);
    for (let x = left; x <= right; x++) {
      const i = x - left;
      const w = right - left;
      const litWidth = Math.max(1, Math.round(w * 0.42));
      const shadeWidth = Math.max(1, Math.round(w * 0.26));
      let c;
      if (i < litWidth) c = light;
      else if (i >= w - shadeWidth + 1) c = dark;
      else c = body;
      if (i === litWidth) c = dark;
      opaque(img, x, y, c);
      img.solid[y * W + x] = 1;
    }
  }
  if (!dull) {
    const tx = Math.round(cx + lean);
    opaque(img, tx, Math.round(tipY), tier.white);
    opaque(img, tx, Math.round(tipY) + 1, light);
  }
}

function drawCracks(img, basePoints, tier, bright, seed) {
  const rnd = mulberry32(seed * 17 + 3);
  for (const [sx, sy] of basePoints) {
    let x = sx, y = sy;
    const dirX = rnd() > 0.5 ? 1 : -1;
    const steps = 6 + Math.floor(rnd() * 6);
    for (let s = 0; s < steps; s++) {
      x += dirX * (rnd() * 2.4 - 0.6);
      y += rnd() * 2.6 + 0.6;
      const px = Math.round(x), py = Math.round(y);
      if (py >= H - 2 || px < 1 || px >= W - 1) break;
      if (!img.rock[py * W + px]) break;
      opaque(img, px, py, ROCK.outline);
      if (bright) {
        blend(img, px + 1, py, tier.glow, 0.55);
        if (rnd() > 0.5) blend(img, px, py + 1, tier.glow, 0.3);
      }
    }
  }
}

function outlineAll(img) {
  const src = Uint8Array.from(img.solid);
  const near = (x, y) => {
    for (let dy = -1; dy <= 1; dy++)
      for (let dx = -1; dx <= 1; dx++) {
        const nx = x + dx, ny = y + dy;
        if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
        if (src[ny * W + nx]) return true;
      }
    return false;
  };
  for (let y = 0; y < H; y++)
    for (let x = 0; x < W; x++) {
      if (img.solid[y * W + x]) continue;
      if (!near(x, y)) continue;
      opaque(img, x, y, ROCK.outline);
    }
}

function rimLight(img, crystals, tier) {
  for (let y = 0; y < H; y++)
    for (let x = 0; x < W; x++) {
      if (!img.rock[y * W + x]) continue;
      let nearest = 99;
      for (let dy = -3; dy <= 3; dy++)
        for (let dx = -3; dx <= 3; dx++) {
          const nx = x + dx, ny = y + dy;
          if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
          if (!crystals[ny * W + nx]) continue;
          nearest = Math.min(nearest, Math.max(Math.abs(dx), Math.abs(dy)));
        }
      if (nearest > 3) continue;
      const strength = 0.26 * (1 - nearest / 4);
      const i = (y * W + x) * 4;
      const cur = [img.buf[i], img.buf[i + 1], img.buf[i + 2]];
      const out = mix(cur, tier.glow, strength);
      img.buf[i] = out[0]; img.buf[i + 1] = out[1]; img.buf[i + 2] = out[2];
    }
}

function pebbles(img, tier, seed) {
  const rnd = mulberry32(seed * 53 + 11);
  const spots = [[12, 44], [45, 45], [33, 46], [16, 45], [41, 46]];
  for (const [cx, cy] of spots) {
    if (rnd() > 0.62) continue;
    const rx = 1.4 + rnd() * 2.2;
    const ry = 1.0 + rnd() * 1.2;
    for (let y = 0; y < H; y++)
      for (let x = 0; x < W; x++) {
        const nx = (x + 0.5 - cx) / rx;
        const ny = (y + 0.5 - cy) / ry;
        if (nx * nx + ny * ny > 1) continue;
        opaque(img, x, y, ny < 0 ? ROCK.light : ROCK.mid);
        img.solid[y * W + x] = 1;
      }
  }
  // mảnh khoáng vụn dưới chân
  for (const [cx, cy] of [[14, 43], [45, 43], [24, 46], [38, 46], [10, 41]]) {
    if (rnd() > 0.7) continue;
    opaque(img, cx, cy, tier.mid);
    opaque(img, cx, cy - 1, tier.light);
    img.solid[cy * W + cx] = 1;
  }
}

function buildOre(tierName, variant, cracked) {
  const tier = TIERS[tierName];
  const seed = 101 + variant * 37 + (tierName === 'blue' ? 0 : tierName === 'red' ? 500 : 1000);
  const img = newImage();
  drawShadow(img, 30, 43, 21, 4.5, 0.6);

  drawRock(img, seed, tier);

  // mạch khoáng nhỏ cắm trên mặt đá
  const embedded = [[22, 32], [44, 33], [31, 36]];
  const rnd = mulberry32(seed + 77);
  for (const [cx, cy] of embedded) {
    if (rnd() > 0.8) continue;
    drawPrism(img, cx, cy + 4, cy - 1, 2.0, 0.4, tier, false);
  }

  const shorten = cracked ? 0.42 : 0;
  const crystals = new Uint8Array(W * H);
  const prisms = [
    [23, 33, 13, 4.6, -1.0],
    [32, 33, 7, 5.2, 1.2],
    [41, 34, 20, 3.6, 0.8],
    [29, 38, 26, 2.6, 0.4]
  ];
  for (let i = 0; i < prisms.length; i++) {
    const [cx, base, tip, hw, lean] = prisms[i];
    if (cracked && i < 2) continue;
    const tipY = base - (base - tip) * (1 - shorten);
    const before = Uint8Array.from(img.solid);
    drawPrism(img, cx, base, tipY, hw, lean, tier, false);
    for (let p = 0; p < W * H; p++) if (img.solid[p] && !before[p]) crystals[p] = 1;
  }

  drawCracks(img, [[20, 34], [43, 35], [30, 38]], tier, cracked, seed);
  pebbles(img, tier, seed);
  outlineAll(img);
  rimLight(img, crystals, tier);

  if (cracked) {
    // tia khoáng bắn ra từ vết nứt
    for (let i = 0; i < 5; i++) {
      const cx = 14 + Math.floor(rnd() * 36);
      const cy = 28 + Math.floor(rnd() * 12);
      if (!img.rock[cy * W + cx]) continue;
      blend(img, cx, cy, tier.white, 0.8);
    }
  }

  return img;
}

function buildRubble(tierName, variant) {
  const tier = TIERS[tierName];
  const seed = 700 + variant * 91 + (tierName === 'blue' ? 0 : tierName === 'red' ? 300 : 600);
  const img = newImage();
  const rnd = mulberry32(seed);
  drawShadow(img, 32, 42, 24, 5, 0.45);

  const chunks = [[22, 40, 8, 5], [36, 41, 7, 4.4], [29, 38, 5, 3.4], [44, 42, 4, 3]];
  for (const [cx, cy, rx, ry] of chunks) {
    const poly = [];
    const n = 9;
    for (let i = 0; i < n; i++) {
      const a = (i / n) * Math.PI * 2;
      poly.push([cx + Math.cos(a) * rx * (0.8 + rnd() * 0.35), cy + Math.sin(a) * ry * (0.8 + rnd() * 0.35)]);
    }
    fillPolygon(img, img.solid, poly);
    for (let y = 0; y < H; y++)
      for (let x = 0; x < W; x++) {
        if (!img.solid[y * W + x]) continue;
        if ((x + y) % 3 === 0) continue;
        const top = y < cy;
        opaque(img, x, y, top ? ROCK.mid : ROCK.dark);
        img.solid[y * W + x] = 1;
      }
  }
  // mảnh tinh thể gãy, xỉn màu
  drawPrism(img, 25, 39, 34, 1.6, 1.2, tier, true);
  drawPrism(img, 38, 40, 36, 1.3, -0.8, tier, true);
  outlineAll(img);
  return img;
}

// ---------- xuất ----------
function guidFor(name) {
  return crypto.createHash('md5').update('dungeonscavenger:ore:' + name).digest('hex');
}

function metaFor(guid, pivotY) {
  return `fileFormatVersion: 2
guid: ${guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 7
  spritePivot: {x: 0.5, y: 0}
  spritePixelsToUnits: 32
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData: 
    physicsShape: []
    bones: []
    spriteID: 5e97eb03825dee720800000000000000
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
`;
}

function writeAsset(name, img, pivotY) {
  const pngPath = path.join(OUT_DIR, name + '.png');
  const metaPath = pngPath + '.meta';
  fs.writeFileSync(pngPath, encodePng(W, H, img.buf));
  fs.writeFileSync(metaPath, metaFor(guidFor(name), pivotY));
}

// ảnh xem trước: lưới 6x, nền tối như sàn hầm
function writePreview(items, file) {
  const scale = 6;
  const cols = 5;
  const rows = Math.ceil(items.length / cols);
  const pw = W * scale, ph = H * scale;
  const width = cols * pw, height = rows * ph;
  const buf = Buffer.alloc(width * height * 4);
  for (let y = 0; y < height; y++)
    for (let x = 0; x < width; x++) {
      const i = (y * width + x) * 4;
      const cell = (Math.floor(y / ph) * cols + Math.floor(x / pw)) % 2 === 0;
      const base = cell ? 62 : 54;
      buf[i] = base; buf[i + 1] = base + 3; buf[i + 2] = base + 12; buf[i + 3] = 255;
    }
  items.forEach((img, index) => {
    const ox = (index % cols) * pw;
    const oy = Math.floor(index / cols) * ph;
    for (let y = 0; y < H * scale; y++)
      for (let x = 0; x < W * scale; x++) {
        const src = (Math.floor(y / scale) * W + Math.floor(x / scale)) * 4;
        const a = img.buf[src + 3] / 255;
        if (a <= 0) continue;
        const dst = ((oy + y) * width + ox + x) * 4;
        for (let k = 0; k < 3; k++) buf[dst + k] = Math.round(img.buf[src + k] * a + buf[dst + k] * (1 - a));
      }
  });
  fs.writeFileSync(file, encodePng(width, height, buf));
}

fs.mkdirSync(OUT_DIR, { recursive: true });
fs.mkdirSync(path.dirname(PREVIEW), { recursive: true });

const previewItems = [];
for (const tierName of ['blue', 'red', 'gold']) {
  for (let v = 0; v < 3; v++) {
    const normal = buildOre(tierName, v, false);
    writeAsset(`ore_${tierName}_${v}`, normal, 0.04);
    previewItems.push(normal);

    const cracked = buildOre(tierName, v, true);
    writeAsset(`ore_${tierName}_${v}_cracked`, cracked, 0.04);
    previewItems.push(cracked);
  }
  for (let v = 0; v < 2; v++) {
    const rubble = buildRubble(tierName, v);
    writeAsset(`rubble_${tierName}_${v}`, rubble, 0.04);
    previewItems.push(rubble);
  }
}

writePreview(previewItems, PREVIEW);
console.log(`Đã ghi ${previewItems.length} sprite vào ${OUT_DIR}`);
