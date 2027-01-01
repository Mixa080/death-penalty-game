// Builds the Derzhprom (from 3d_defilade.html) and the two Karazin buildings
// (from 3d(1).html) headlessly with three.js + node-canvas and writes them straight
// into the game's streaming format (KRZ1 + manifest + PNG textures).
//
//   node Tools/gen/build.js
//
// Coordinate convention matches Tools/karazin2mesh.py: bin = (-x, y, -z), so the
// runtime root sits at (300, 0.05, 780) exactly like the rest of the city.

const fs = require('fs');
const path = require('path');
const THREE = require('three');
const { createCanvas } = require('canvas');

const DOWNLOADS = 'C:/Users/mixa080/Downloads';
const OUT_DIR = 'D:/WAR/Rubezh/Assets/StreamingAssets';
const TILE_DEFAULT = 4.0;   // metres per texture tile for world-projected UVs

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

const karazinSrc = moduleScript(path.join(DOWNLOADS, '3d(1).html'));
const defiladeSrc = moduleScript(path.join(DOWNLOADS, '3d_defilade.html'));

const karazinCode =
  slice(karazinSrc, '// ==================== PRNG & HELPERS', '// ==================== RENDERER & CAMERAS') +
  slice(karazinSrc, '// ==================== PROCEDURAL PBR TEXTURES', '// ==================== BUILD INSTANCES & SCENE GROUPS');

const defiladeCode =
  slice(defiladeSrc, '// ==================== DETERMINISTIC PRNG', '// ==================== RENDERER, SCENE, CAMERA') +
  slice(defiladeSrc, '// ==================== PROCEDURAL CANVAS PBR TEXTURES', '// ==================== GROUND, ROADS, RUTS, CRATERS');

// ---------------------------------------------------------------- sandboxes
const documentStub = {
  createElement(tag) {
    if (tag !== 'canvas') throw new Error('unexpected element ' + tag);
    return createCanvas(1, 1);
  },
};

function runKarazin() {
  const renderer = { capabilities: { getMaxAnisotropy: () => 8 } };
  const driver = `
    const main = buildKarazinMain();
    const north = buildKarazinNorth();
    main.position.set(-156, 0, 12); main.rotation.y = Math.PI / 2;
    north.position.set(156, 0, 12); north.rotation.y = -Math.PI / 2;
    return { groups: { karazin_main: main, karazin_north: north }, materials: MATS };
  `;
  const fn = new Function('THREE', 'document', 'renderer', karazinCode + '\n' + driver);
  return fn(THREE, documentStub, renderer);
}

function runDefilade() {
  const scene = new THREE.Scene();
  const driver = `
    flushBoxes();
    return { groups: { derzhprom: mapRoot }, materials: matState, defs: MAT_DEFS };
  `;
  const fn = new Function('THREE', 'document', 'scene', defiladeCode + '\n' + driver);
  return fn(THREE, documentStub, scene);
}

// ---------------------------------------------------------------- materials
// uv: 'world' -> box projection with a metre tile, 'keep' -> authored UV * repeat
const UV_MODE = {
  // decals and small parts keep their authored 0..1 mapping
  window: 'keep', window_dark: 'keep', glass: 'keep', glass_dmg: 'keep', lit: 'keep',
  street_lit: 'keep', mark: 'keep', select: 'keep', bronze: 'keep', frame: 'keep',
  iron: 'keep', metal_rust: 'keep', dome_white: 'keep', lamp_glow: 'keep',
  frost: 'keep', frost_branch: 'keep', trunk: 'keep', pine: 'keep', pine_blue: 'keep',
};
const TILE = {
  km_brick: 8.0, km_rustic: 5.0, km_portico: 6.0, km_trim: 4.0,
  kn_brick: 8.0, kn_trim: 4.0, kn_col: 6.0,
  dp_wall: 12.0, dp_wall2: 12.0, dp_trim: 4.0,
  wall: 12.0, wall2: 12.0, trim: 4.0, h1: 12.0, h2: 12.0, red: 12.0,
  roof: 10.0, roof_tar: 10.0, snow: 8.0, granite: 4.0, granite_dark: 4.0,
  walk: 5.0, road: 12.0, sand: 1.5, olive: 2.0, khaki: 2.0, dark: 2.0,
  wreck: 3.0, car: 2.0, car_w: 2.0, skin: 1.0,
};


// У игры нет reflection probe: металл без окружения рендерится чёрным.
// Компенсируем в экспорте — стекло и металл получают небо в альбедо.
const LOOK = {
  d_glass:      { color: [0.30, 0.40, 0.52], roughness: 0.16, metallic: 0.0 },
  d_glass_dmg:  { color: [0.10, 0.11, 0.13], roughness: 0.55, metallic: 0.0 },
  d_frame:      { color: [0.20, 0.20, 0.19], roughness: 0.55, metallic: 0.0 },
  d_metal_rust: { color: [0.24, 0.19, 0.15], roughness: 0.62, metallic: 0.1 },
  d_lit:        { color: [1.00, 0.72, 0.38], roughness: 0.40, metallic: 0.0 },
  k_window:     { color: [1.45, 1.55, 1.70], roughness: 0.18, metallic: 0.0 },
  k_window_dark:{ color: [0.16, 0.21, 0.28], roughness: 0.20, metallic: 0.0 },
  k_frame:      { color: [0.22, 0.22, 0.21], roughness: 0.55, metallic: 0.0 },
  k_bronze:     { color: [0.20, 0.17, 0.12], roughness: 0.45, metallic: 0.1 },
  k_iron:       { color: [0.13, 0.14, 0.16], roughness: 0.50, metallic: 0.1 },
  k_dome_white: { color: [0.86, 0.88, 0.90], roughness: 0.42, metallic: 0.0 },
  k_pine:       { color: [0.16, 0.34, 0.22], roughness: 0.85, metallic: 0.0 },
  k_pine_blue:  { color: [0.20, 0.36, 0.32], roughness: 0.85, metallic: 0.0 },
  k_trunk:      { color: [0.30, 0.24, 0.18], roughness: 0.9, metallic: 0.0 },
  k_snow:       { color: [0.88, 0.91, 0.95], roughness: 0.8, metallic: 0.0 },
};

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
        positions[i * 3] = -v.x; positions[i * 3 + 1] = v.y; positions[i * 3 + 2] = -v.z;
        if (norAttr) {
          n.fromBufferAttribute(norAttr, i).applyMatrix3(normalMatrix).normalize();
          normals[i * 3] = -n.x; normals[i * 3 + 1] = n.y; normals[i * 3 + 2] = -n.z;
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
        // UVs
        const short = key.replace(/^[dk]_/, '');
        const mode = UV_MODE[short] || 'world';
        const rep = mat.map && mat.map.repeat ? mat.map.repeat : { x: 1, y: 1 };
        const tile = TILE[short] || TILE_DEFAULT;
        for (let i = 0; i < posAttr.count; i++) {
          if (mode === 'keep' && uvAttr) {
            bucket.uvs.push(uvAttr.getX(i) * rep.x, uvAttr.getY(i) * rep.y);
          } else if (uvAttr && mode === 'keep') {
            bucket.uvs.push(0, 0);
          } else {
            // box projection from the vertex normal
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
          bucket.indices.push(base + a, base + b, base + c);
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
  for (const [key, b] of groups) {
    if (!b.indices.length) continue;
    const mat = b.material;
    const short = key.replace(/^[dk]_/, '');
    const look = LOOK[key] || LOOK[short];
    const rec = {
      name: key,
      texture: saveTexture(mat.map, fileBase + '_' + key),
      bump: saveTexture(mat.bumpMap, fileBase + '_b_' + key),
      bumpScale: mat.bumpScale !== undefined ? mat.bumpScale : 1,
      baseColor: look && look.color ? [look.color[0], look.color[1], look.color[2], mat.opacity]
        : (mat.color ? [mat.color.r, mat.color.g, mat.color.b, mat.opacity] : [1, 1, 1, 1]),
      metallic: look && look.metallic !== undefined ? look.metallic : (mat.metalness !== undefined ? Math.min(mat.metalness, 0.15) : 0),
      roughness: look && look.roughness !== undefined ? look.roughness : (mat.roughness !== undefined ? mat.roughness : 0.9),
      emissive: mat.emissive ? [mat.emissive.r, mat.emissive.g, mat.emissive.b] : [0, 0, 0],
      emissiveStrength: mat.emissiveIntensity !== undefined ? mat.emissiveIntensity : 1,
      doubleSided: mat.side === THREE.DoubleSide,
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
  for (const rec of manifest.groups) {
    console.log('   ' + rec.name.padEnd(18) + ' tris=' + String(rec.indexCount / 3).padStart(6) +
      ' tex=' + rec.texture + ' bump=' + rec.bump);
  }
}

// ---------------------------------------------------------------- main
const karazin = runKarazin();
const defilade = runDefilade();

// namespace material keys so the two generators cannot collide
const kMap = materialKeyMap(karazin.materials, 'k_');
const dMap = materialKeyMap(defilade.materials, 'd_');

const karazinGroups = new Map();
collect(karazin.groups.karazin_main, kMap, karazinGroups);
collect(karazin.groups.karazin_north, kMap, karazinGroups);
writeKrz(karazinGroups, 'karazin');

const derzhGroups = new Map();
collect(defilade.groups.derzhprom, dMap, derzhGroups);
writeKrz(derzhGroups, 'derzhprom');
