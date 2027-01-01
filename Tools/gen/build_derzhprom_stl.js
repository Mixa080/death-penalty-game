// Builds the NEW Derzhprom (from 3d_derzhprom_stl(1).html — exact STL prisms,
// photoreal window blocks, lattice TV tower) headlessly with three.js + node-canvas
// and writes it straight into the game's streaming format (KRZ1 + manifest + PNG).
//
//   node Tools/gen/build_derzhprom_stl.js
//
// Coordinate convention: bin z = -z (front facade +Z html -> map -Z, south, towards
// the square), bin x = +x. Negating ONLY z is a mirror (det -1), so triangle
// winding is reversed to compensate. This makes the map view match the HTML
// author's three.js view (and real photos: TV tower right of center, «ДЕРЖПРОМ»
// sign on the left wing, text readable from the square). The old convention
// bin=(-x,y,-z) is a pure rotation in RH space but appears left-right mirrored
// once Unity (left-handed) interprets the same numbers.
//
// Placement (derived from STL extents x[-49.6..46.07], y[-17.2..20.69], S=3.15):
//   group.position = (5.56, 0, -109.18)
//   -> map X [149.3 .. 450.7] (301 m wide, centered on 300)
//   -> map Z [835.0 .. 954.4] (front wing tips at 835, same as the old model)
//   -> roof 64.5 m, tower top 103.6 m.

const fs = require('fs');
const path = require('path');
const THREE = require('three');
const { createCanvas } = require('canvas');

const SRC_HTML = 'C:/Users/mixa080/Downloads/3d_derzhprom_stl(1).html';
const OUT_DIR = 'D:/WAR/Rubezh/Assets/StreamingAssets';
const TILE_DEFAULT = 4.0;

// ---------------------------------------------------------------- extraction
function moduleScript(file) {
  const html = fs.readFileSync(file, 'utf8');
  const start = html.indexOf('<script type="module">');
  const end = html.indexOf('</script>', start);
  if (start < 0 || end < 0) throw new Error('no module script in ' + file);
  return html.slice(start + '<script type="module">'.length, end);
}

function slice(src, fromMarker, toMarker) {
  const a = src.indexOf(fromMarker);
  const b = src.indexOf(toMarker);
  if (a < 0 || b < 0 || b <= a) throw new Error('markers not found: ' + fromMarker + ' / ' + toMarker);
  return src.slice(a, b);
}

const src = moduleScript(SRC_HTML);

// Section 2 (STL data + PRNG) + sections 4..8 (textures, materials, utils,
// building, sign, TV tower). Section 3 (renderer/PMREM) is replaced by the
// preamble below; sections 1, 9..13 (WebGL check, ground disc, dims, UI) are
// deliberately excluded — the game has its own ground, trees and lighting.
let code =
  slice(src, '// ==================== 2.', '// ==================== 3.') +
  '\n// ---- preamble (replaces HTML section 3) ----\n' +
  'const scene = new THREE.Scene();\n' +
  'const exportRoot = new THREE.Group();\n' +
  'scene.add(exportRoot);\n' +
  slice(src, '// ==================== 4.', '// ==================== 9.');

// The HTML places roof props without checking what is underneath — some float
// in mid-air over courtyards. Keep only props that sit on an actual roof tier
// (prism top == prop z, point inside its polygon) and are not covered by a
// higher floor.
const ROOF_PROPS_LOOP = 'for (const [vx, vy, z, w, h, d] of roofProps) {';
const ROOF_PROPS_FILTERED =
  'for (const [vx, vy, z, w, h, d] of roofProps.filter(([px, py, pz]) =>' +
  ' PRISMS.some(p => Math.abs(p.z1 - pz) < 0.01 && pointInPolygon(px, py, p.poly))' +
  ' && !isInsideAnyPrism(px, py, pz + 0.3, -1))) {';
if (!code.includes(ROOF_PROPS_LOOP)) throw new Error('roofProps loop not found');
code = code.replace(ROOF_PROPS_LOOP, ROOF_PROPS_FILTERED);

// ---------------------------------------------------------------- sandbox
const documentStub = {
  createElement(tag) {
    if (tag !== 'canvas') throw new Error('unexpected element ' + tag);
    return createCanvas(1, 1);
  },
};

function runDerzhprom() {
  const driver = `
    derzhpromGroup.position.set(5.56, 0, -109.18);
    derzhpromGroup.updateMatrixWorld(true);
    const keptProps = roofProps.filter(([px, py, pz]) =>
      PRISMS.some(p => Math.abs(p.z1 - pz) < 0.01 && pointInPolygon(px, py, p.poly)) &&
      !isInsideAnyPrism(px, py, pz + 0.3, -1));
    console.log('roofProps kept: ' + JSON.stringify(keptProps) + ' of ' + roofProps.length);
    return { groups: { derzhprom: derzhpromGroup },
             materials: Object.assign({ sign: signMat }, MATS) };
  `;
  const fn = new Function('THREE', 'document', code + '\n' + driver);
  return fn(THREE, documentStub);
}

// ---------------------------------------------------------------- materials
// 'keep'  -> authored 0..1 UVs (window panels, glazing, sign plane)
// 'world' -> box projection with a metre tile (concrete, everything else)
function uvMode(short) {
  if (short.startsWith('win_')) return 'keep';
  if (short === 'stairGlass' || short === 'hallGlass' || short === 'sign') return 'keep';
  return 'world';
}

// metre tiles match the HTML's own tileMeters so texture density is identical
const TILE = { wall: 22.0, trim: 16.0, plinth: 12.0, roof: 16.0 };

// No reflection probes in the game: metal without an environment renders black,
// glass gets its sky baked into the albedo — compensate with a slight bright tint.
// Flat colors are passed as sRGB (0..1 hex/255): measurements on the previous
// build's shots show the Lit path renders passed values ~as authored sRGB
// (old d_glass 0.30/0.40/0.52 -> windows ~(80,112,144) on screen), while raw
// three.js linear values would crush dark colors to black.
const LOOK = {
  d_steel:      { color: [0.173, 0.188, 0.196], roughness: 0.50, metallic: 0.10 }, // #2c3032
  d_towerRed:   { color: [0.658, 0.180, 0.157], roughness: 0.50, metallic: 0.05 }, // #a82e28
  d_towerWhite: { color: [0.898, 0.906, 0.918], roughness: 0.50, metallic: 0.05 }, // #e5e7ea
  d_doorBronze: { color: [0.227, 0.149, 0.114], roughness: 0.45, metallic: 0.10 }, // #3a261d
  d_reveal:     { color: [0.231, 0.239, 0.235], roughness: 0.92, metallic: 0.05 }, // #3b3d3c
  d_soffit:     { color: [0.271, 0.278, 0.271], roughness: 0.90, metallic: 0.04 }, // #454745
  d_granite:    { color: [0.690, 0.678, 0.651], roughness: 0.86, metallic: 0.02 }, // #b0ada6
  d_beacon:     { color: [1.000, 0.169, 0.169], roughness: 0.20, metallic: 0.0 },  // #ff2b2b
  d_stairGlass: { color: [1.15, 1.20, 1.25], roughness: 0.20, metallic: 0.0 },
  d_hallGlass:  { color: [1.15, 1.20, 1.25], roughness: 0.20, metallic: 0.0 },
  d_sign:       { roughness: 0.60, metallic: 0.0 },
};
for (let i = 0; i < 8; i++) {
  LOOK['d_win_' + i] = { color: [1.15, 1.18, 1.22], roughness: 0.25, metallic: 0.0 };
}

function materialKeyMap(materials, prefix) {
  const map = new Map();
  for (const [key, mat] of Object.entries(materials)) {
    if (mat && mat.isMaterial) map.set(mat.uuid, prefix + key);
  }
  return map;
}

// ---------------------------------------------------------------- geometry
function collect(root, keyMap, out) {
  root.updateMatrixWorld(true);
  root.traverse((obj) => {
    if (!obj.isMesh || !obj.geometry) return;
    const geo = obj.geometry;
    const posAttr = geo.getAttribute('position');
    if (!posAttr) return;
    const norAttr = geo.getAttribute('normal');
    const uvAttr = geo.getAttribute('uv');
    const index = geo.getIndex();
    const mats = Array.isArray(obj.material) ? obj.material : [obj.material];
    const groups = (geo.groups && geo.groups.length) ? geo.groups : null;

    const instances = [];
    if (obj.isInstancedMesh) {
      const m = new THREE.Matrix4();
      for (let i = 0; i < obj.count; i++) {
        obj.getMatrixAt(i, m);
        instances.push(new THREE.Matrix4().multiplyMatrices(obj.matrixWorld, m));
      }
    } else {
      instances.push(obj.matrixWorld.clone());
    }

    const triCount = index ? index.count / 3 : posAttr.count / 3;
    for (const world of instances) {
      const normalMatrix = new THREE.Matrix3().getNormalMatrix(world);
      const v = new THREE.Vector3();
      const n = new THREE.Vector3();
      const positions = new Float32Array(posAttr.count * 3);
      const normals = new Float32Array(posAttr.count * 3);
      for (let i = 0; i < posAttr.count; i++) {
        v.fromBufferAttribute(posAttr, i).applyMatrix4(world);
        positions[i * 3] = v.x; positions[i * 3 + 1] = v.y; positions[i * 3 + 2] = -v.z;
        if (norAttr) {
          n.fromBufferAttribute(norAttr, i).applyMatrix3(normalMatrix).normalize();
          normals[i * 3] = n.x; normals[i * 3 + 1] = n.y; normals[i * 3 + 2] = -n.z;
        } else {
          normals[i * 3 + 1] = 1;
        }
      }

      const push = (mat, start, count) => {
        const key = keyMap.get(mat.uuid) || ('mat_' + mat.uuid.slice(0, 6));
        let bucket = out.get(key);
        if (!bucket) {
          bucket = { key, material: mat, positions: [], normals: [], uvs: [], indices: [] };
          out.set(key, bucket);
        }
        const base = bucket.positions.length / 3;
        for (let i = 0; i < posAttr.count; i++) {
          bucket.positions.push(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);
          bucket.normals.push(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2]);
        }
        const short = key.replace(/^d_/, '');
        const mode = uvMode(short);
        const rep = mat.map && mat.map.repeat ? mat.map.repeat : { x: 1, y: 1 };
        const tile = TILE[short] || TILE_DEFAULT;
        for (let i = 0; i < posAttr.count; i++) {
          if (mode === 'keep' && uvAttr) {
            bucket.uvs.push(uvAttr.getX(i) * rep.x, uvAttr.getY(i) * rep.y);
          } else if (uvAttr && mode === 'keep') {
            bucket.uvs.push(0, 0);
          } else {
            const nx = Math.abs(normals[i * 3]), ny = Math.abs(normals[i * 3 + 1]), nz = Math.abs(normals[i * 3 + 2]);
            const px = positions[i * 3], py = positions[i * 3 + 1], pz = positions[i * 3 + 2];
            let u, w;
            if (ny >= nx && ny >= nz) { u = px; w = pz; }
            else if (nx >= nz) { u = pz; w = py; }
            else { u = px; w = py; }
            bucket.uvs.push(u / tile, w / tile);
          }
        }
        for (let t = 0; t < count; t += 3) {
          const a = index ? index.getX(start + t) : start + t;
          const b = index ? index.getX(start + t + 1) : start + t + 1;
          const c = index ? index.getX(start + t + 2) : start + t + 2;
          // z-only negation mirrors the geometry (det -1): reverse winding to
          // keep front faces front in Unity.
          bucket.indices.push(base + a, base + c, base + b);
        }
      };

      if (groups && mats.length > 1) {
        for (const g of groups) push(mats[g.materialIndex] || mats[0], g.start, g.count);
      } else {
        push(mats[0], 0, triCount * 3);
      }
    }
  });
}

// ---------------------------------------------------------------- textures
const texCache = new Map();
function saveTexture(tex, fileBase) {
  if (!tex || !tex.image) return null;
  const img = tex.image;
  if (texCache.has(img)) return texCache.get(img);
  let name = null;
  if (img.toBuffer) {
    name = fileBase + '.png';
    fs.writeFileSync(path.join(OUT_DIR, name), img.toBuffer('image/png'));
  }
  texCache.set(img, name);
  return name;
}

// ---------------------------------------------------------------- writer
function writeKrz(groups, fileBase) {
  const manifest = { groups: [] };
  const chunks = [];
  let groupCount = 0;
  const bounds = { min: [1e9, 1e9, 1e9], max: [-1e9, -1e9, -1e9] };
  for (const [key, b] of groups) {
    if (!b.indices.length) continue;
    const mat = b.material;
    const short = key.replace(/^d_/, '');
    const look = LOOK[key] || LOOK[short];
    for (let i = 0; i < b.positions.length; i += 3) {
      for (let a = 0; a < 3; a++) {
        const val = b.positions[i + a];
        if (val < bounds.min[a]) bounds.min[a] = val;
        if (val > bounds.max[a]) bounds.max[a] = val;
      }
    }
    // Uniform emission only (the loader has no emissive-texture slot): the TV
    // beacon glows, windows stay day-lit like the HTML's day mode.
    let emissive = [0, 0, 0];
    let emissiveStrength = 1;
    if (short === 'beacon' && mat.emissive) {
      emissive = [mat.emissive.r, mat.emissive.g, mat.emissive.b];
      emissiveStrength = mat.emissiveIntensity !== undefined ? mat.emissiveIntensity : 1;
    }
    const rec = {
      name: key,
      texture: saveTexture(mat.map, fileBase + '_' + key),
      baseColor: look && look.color ? [look.color[0], look.color[1], look.color[2], mat.opacity]
        : (mat.color ? [mat.color.r, mat.color.g, mat.color.b, mat.opacity] : [1, 1, 1, 1]),
      metallic: look && look.metallic !== undefined ? look.metallic : (mat.metalness !== undefined ? Math.min(mat.metalness, 0.15) : 0),
      roughness: look && look.roughness !== undefined ? look.roughness : (mat.roughness !== undefined ? mat.roughness : 0.9),
      emissive,
      emissiveStrength,
      doubleSided: mat.side === THREE.DoubleSide,
      alphaClip: short === 'sign',
      vertexCount: b.positions.length / 3,
      indexCount: b.indices.length,
    };
    manifest.groups.push(rec);
    const header = Buffer.alloc(32 + 8);
    header.write(key, 0, 'ascii');
    header.writeUInt32LE(rec.vertexCount, 32);
    header.writeUInt32LE(rec.indexCount, 36);
    chunks.push(header);
    chunks.push(Buffer.from(new Float32Array(b.positions).buffer));
    chunks.push(Buffer.from(new Float32Array(b.normals).buffer));
    chunks.push(Buffer.from(new Float32Array(b.uvs).buffer));
    chunks.push(Buffer.from(new Uint32Array(b.indices).buffer));
    groupCount++;
  }
  const head = Buffer.alloc(8);
  head.write('KRZ1', 0, 'ascii');
  head.writeUInt32LE(groupCount, 4);
  fs.writeFileSync(path.join(OUT_DIR, fileBase + '.bin'), Buffer.concat([head, ...chunks]));
  fs.writeFileSync(path.join(OUT_DIR, fileBase + '_mats.json'), JSON.stringify(manifest, null, 1));
  let tris = 0;
  for (const rec of manifest.groups) tris += rec.indexCount / 3;
  console.log(fileBase + ': ' + groupCount + ' groups, ' + tris + ' tris');
  console.log('  bin bounds min ' + bounds.min.map(v => v.toFixed(1)).join(', ') +
    '  max ' + bounds.max.map(v => v.toFixed(1)).join(', '));
  console.log('  map bounds X [' + (300 + bounds.min[0]).toFixed(1) + ' .. ' + (300 + bounds.max[0]).toFixed(1) +
    ']  Z [' + (780 + bounds.min[2]).toFixed(1) + ' .. ' + (780 + bounds.max[2]).toFixed(1) +
    ']  Y [0 .. ' + bounds.max[1].toFixed(1) + ']');
  for (const rec of manifest.groups) {
    console.log('   ' + rec.name.padEnd(18) + ' tris=' + String(rec.indexCount / 3).padStart(6) +
      ' tex=' + rec.texture);
  }
}

// ---------------------------------------------------------------- main
const derzh = runDerzhprom();
const dMap = materialKeyMap(derzh.materials, 'd_');
const derzhGroups = new Map();
collect(derzh.groups.derzhprom, dMap, derzhGroups);
writeKrz(derzhGroups, 'derzhprom');
