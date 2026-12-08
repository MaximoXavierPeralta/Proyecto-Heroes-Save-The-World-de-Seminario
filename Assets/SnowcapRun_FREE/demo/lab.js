// Snowcap Run (winter-peaks kit) – playable asset lab. Canvas 2D only. Grey figure = player stand-in.
// Endless runner built from assets/chunks.json (any chunk can follow any other), real collision:
// full tiles, 45 / 22.5 deg slopes (surface sampled under the player's centre), one-way planks, slippery ice,
// cracked ice blocks that fall, icicles that crack + fall + shatter, springs, checkpoint flags, ice spikes,
// ceiling slopes (rock overhangs), ski-jump ramps, power-ups (magnet, shield, boost), distance posts, day / sunset sky.
// URL options: ?runner=1 &sunset=1 &cam=x,y (fixed camera in tiles) &nohud=1 &noplayer=1 &order=1
'use strict';
const V = '?v=' + (window.KIT_V || 1);
const TS = 64, VW = 1280, VH = 720, ROWS = 12;
const cv = document.getElementById('game'), ctx = cv.getContext('2d');
cv.width = VW; cv.height = VH;
const $ = id => document.getElementById(id);
const AB = window.ASSET_BASE || 'assets/';      // the FREE zip's demo/ sets '../'
const img = src => new Promise((ok, no) => { const i = new Image(); i.onload = () => ok(i); i.onerror = () => no(src); i.src = AB + src + V; });
const at64 = f => f.replace('{size}', '64');
let K, CH, FX, PX, PXS, IM = {};

const PROPS = { T: 'pine_big', t: 'pine_small', L: 'lantern', P: 'signpost', X: 'crate', K: 'crystals', B: 'bush', R: 'boulder', G: 'logs', N: 'fence', D: 'drift' };
const ICONS = { o: 'coin', g: 'gem_blue', e: 'gem_green', h: 'heart', '*': 'star', k: 'key', m: 'magnet', s: 'shield', u: 'boost' };
const POWER = { magnet: 8, shield: 0, boost: 4 };          // seconds (shield lasts until it saves you once)
const OBJ_PROPS = { Q: 'start_gate', M: 'marker_pole' };
const SLOPE = { '/': ['45', 0], '\\': ['45', 1], a: ['22a', 0], b: ['22b', 0], c: ['22b', 1], d: ['22a', 1] };
const SURF = { '/': f => 1 - f, '\\': f => f, a: f => 1 - f / 2, b: f => .5 - f / 2, c: f => f / 2, d: f => .5 + f / 2 };
const CEIL = { '(': ['45', 0, f => f], ')': ['45', 1, f => 1 - f], w: ['22a', 0, f => f / 2], x: ['22b', 0, f => .5 + f / 2], y: ['22b', 1, f => 1 - f / 2], z: ['22a', 1, f => .5 - f / 2] };
const SNOWSET = '#~/\\abcd()wxyz';
const Q = new URLSearchParams(location.search);

async function boot() {
  // everything comes from the kit's manifest (tiles.json) + the chunk file (chunks.json)
  [K, CH] = await Promise.all(['tiles.json', 'chunks.json'].map(f => fetch(AB + f + V).then(r => r.json())));
  FX = K.fx; PX = K.parallax; PXS = K.parallax_sunset;
  const jobs = [], add = (k, s) => jobs.push(img(s).then(i => IM[k] = i).catch(e => console.warn('missing', e)));
  add('snow', at64(K.terrain.snow.sheet)); add('slopes', at64(K.terrain.slopes.sheet)); add('ice', at64(K.terrain.ice.sheet));
  for (const n in K.pieces) add('pc:' + n, at64(K.pieces[n].file));
  for (const n in K.props) add('pr:' + n, at64(K.props[n].file));
  for (const n in (K.icons || {})) add('ic:' + n, at64(K.icons[n].file));
  for (const n in FX) add('fx:' + n, at64(FX[n].file));
  for (const l of PX.layers) add('px:' + l.id, l.file);
  for (const l of PXS.layers) add('pxs:' + l.id, l.file);
  for (const [k, id] of [['runner', 'runner'], ['sunset', 'sunset'], ['order', 'order']]) if (Q.get(k) === '1') ui[id].checked = true;
  await Promise.all(jobs);
  K._blob = {}; for (const t of K.terrain.snow.tiles) if (!t.variant) K._blob[t.mask] = t;
  K._slope = {}; for (const t of K.terrain.slopes.tiles) K._slope[t.name] = t;
  reset(); requestAnimationFrame(loop);
}

// ------------------------------------------------------------------ world (column-major, endless)
let cols, refs, objs, chunkMarks, worldW, lastChunk, rngSeed = 7;
const rnd = () => (rngSeed = (rngSeed * 16807) % 2147483647) / 2147483647;
function cell(x, y) { if (y < 0) return ' '; if (y >= ROWS) return ' '; if (x < 0) return '#'; if (x >= worldW) return ' '; return cols[x][y]; }
function addChunk(name) {
  const c = CH.chunks[name], x0 = worldW;
  chunkMarks.push({ x: x0, name });
  for (let x = 0; x < c.w; x++) {
    const col = [];
    for (let y = 0; y < ROWS; y++) {
      let ch = c.rows[y][x];
      const wx = x0 + x;
      if (ch === '@') { objs.push({ type: 'start', x: wx, y }); ch = ' '; }
      else if (PROPS[ch]) { objs.push({ type: 'prop', name: PROPS[ch], x: wx, y }); ch = ' '; }
      else if (OBJ_PROPS[ch]) { objs.push({ type: 'prop', name: OBJ_PROPS[ch], x: wx, y, front: ch === 'Q' }); ch = ' '; }
      else if (ch === 'J') { objs.push({ type: 'ramp', x: wx, y }); ch = ' '; }
      else if (ICONS[ch]) { objs.push({ type: 'pick', name: ICONS[ch], x: wx, y, got: false, ph: rnd() * 6 }); ch = ' '; }
      else if (ch === 'V') { objs.push({ type: 'icicle', x: wx, y, st: 'hang', t: 0, dy: 0, vy: 0 }); ch = ' '; }
      else if (ch === 'S') { objs.push({ type: 'spring', x: wx, y, t: 9 }); ch = ' '; }
      else if (ch === 'F') { objs.push({ type: 'flag', x: wx, y, on: false }); ch = ' '; }
      else if (ch === 'C') { objs.push({ type: 'crack', x: wx, y, st: 0, t: 0, fall: null }); }
      col.push(ch);
    }
    cols.push(col);
  }
  worldW += c.w; lastChunk = name;
  placePosts(x0);
  for (let x = Math.max(0, x0 - 1); x < worldW; x++) for (let y = 0; y < ROWS; y++) refs[x] = refs[x] || [], refs[x][y] = tileRef(x, y);
}
function tileRef(x, y) {
  const c = cell(x, y);
  if (c === '#' || c === '~') {
    const up = cell(x, y - 1);
    if (SLOPE[up] && (SLOPE[up][0] === '45' || SLOPE[up][0] === '22a')) return { k: 'slope', t: K._slope[`slope${SLOPE[up][0]}_${SLOPE[up][1] ? 'down' : 'up'}_foot`], ice: c === '~' };
    const B = K.terrain.snow.bits; let m = 0;
    for (const [bit, dx, dy] of [[B.N, 0, -1], [B.NE, 1, -1], [B.E, 1, 0], [B.SE, 1, 1], [B.S, 0, 1], [B.SW, -1, 1], [B.W, -1, 0], [B.NW, -1, -1]])
      if (SNOWSET.includes(cell(x + dx, y + dy)) || (dy === 1 && y + 1 >= ROWS)) m |= bit;
    if (!(m & B.N && m & B.E)) m &= ~B.NE; if (!(m & B.S && m & B.E)) m &= ~B.SE;
    if (!(m & B.S && m & B.W)) m &= ~B.SW; if (!(m & B.N && m & B.W)) m &= ~B.NW;
    let ice = null;
    if (c === '~') { const l = cell(x - 1, y) === '~', r = cell(x + 1, y) === '~'; ice = 'icesheet_' + (l && r ? 'm' : l ? 'r' : r ? 'l' : 'single'); }
    return { k: 'snow', t: K._blob[m], ice };
  }
  if (SLOPE[c]) return { k: 'slope', t: K._slope[`slope${SLOPE[c][0]}_${SLOPE[c][1] ? 'down' : 'up'}`] };
  if (CEIL[c]) return { k: 'slope', t: K._slope[`ceil${CEIL[c][0]}_${CEIL[c][1] ? 'down' : 'up'}`] };
  if (c === 'I') { let m = 0; [[1, 0, -1], [2, 1, 0], [4, 0, 1], [8, -1, 0]].forEach(([b, dx, dy]) => { if (cell(x + dx, y + dy) === 'I') m |= b; }); return { k: 'ice', m }; }
  if (c === '=') { const l = cell(x - 1, y) === '=', r = cell(x + 1, y) === '='; return { k: 'piece', n: 'plank_' + (l && r ? 'm' : l ? 'r' : r ? 'l' : 'single') }; }
  if (c === '^') return { k: 'piece', n: 'icespikes' };
  return null;
}
function placePosts(x0) {
  // a distance post every 100 tiles (1 tile = 1 m), on the first flat snow column at or after the mark
  if (!K.props.distance_post) return;
  for (let m = Math.max(100, Math.ceil(x0 / 100) * 100); m < worldW; m += 100) {
    for (let x = m; x < Math.min(worldW, m + 12); x++) {
      let y = 6; while (y < ROWS && cell(x, y) === ' ') y++;      // the running surface, not a cave roof
      if (y >= ROWS || cell(x, y) !== '#' || cell(x - 1, y) !== '#' || cell(x + 1, y) !== '#' || cell(x, y - 1) !== ' ') continue;
      objs.push({ type: 'post', x, y: y - 1, m }); break;
    }
  }
}
const crackAt = (x, y) => objs.find(o => o.type === 'crack' && o.x === x && o.y === y);
function full(x, y) { const c = cell(x, y); if (c === '#' || c === '~' || c === 'I') return true; if (c === 'C') { const o = crackAt(x, y); return o && o.st < 3; } return false; }

// ------------------------------------------------------------------ state
const P = { w: 48, h: 96 };
const st = { t: 0, coins: 0, gems: 0, deaths: 0, dist: 0, best: 0, wind: 0, windT: 0, windTarget: 0, gustT: 4, magnet: 0, shield: false, boost: 0, inv: 0 };
let player, cam, spawn, fx, flakes, streaks;
function reset() {
  cols = []; refs = []; objs = []; chunkMarks = []; worldW = 0; rngSeed = 7;
  addChunk('start');
  const s = objs.find(o => o.type === 'start');
  spawn = { x: s.x * TS + TS / 2, y: (s.y + 1) * TS };
  player = { x: spawn.x - P.w / 2, y: spawn.y - P.h, vx: 0, vy: 0, on: false, ice: false, coy: 0, buf: 0, dead: 0, face: 1, squash: 0 };
  cam = { x: 0, y: 48 }; fx = []; streaks = [];
  flakes = []; for (let i = 0; i < 240; i++) flakes.push(newFlake(true));
  Object.assign(st, { coins: 0, gems: 0, deaths: 0, dist: 0, x0: spawn.x, magnet: 0, shield: false, boost: 0, inv: 0 });
  if (Q.get('cam')) { const [cx, cy] = Q.get('cam').split(',').map(Number); cam.x = cx * TS; cam.y = cy * TS; cam.fixed = true; }
  ensureWorld();
}
function ensureWorld(minCols = 0) {
  while (worldW * TS < cam.x + VW * 2.2 || worldW < minCols) {
    const all = Object.keys(CH.chunks).filter(n => n !== 'start'), names = all.filter(n => n !== lastChunk);
    addChunk(ui.order.checked ? all[(chunkMarks.length - 1) % all.length] : names[Math.floor(rnd() * names.length)]);
  }
}

// ------------------------------------------------------------------ input
const keys = {}, pressed = {};
const MAP = { ArrowLeft: 'l', KeyA: 'l', ArrowRight: 'r', KeyD: 'r', ArrowDown: 'd', KeyS: 'd', Space: 'j', KeyZ: 'j', ArrowUp: 'j', KeyW: 'j', KeyR: 'reset', KeyG: 'boxes' };
addEventListener('keydown', e => { const k = MAP[e.code]; if (!k) return; e.preventDefault(); if (!keys[k]) pressed[k] = true; keys[k] = true; });
addEventListener('keyup', e => { const k = MAP[e.code]; if (k) keys[k] = false; });
document.querySelectorAll('[data-k]').forEach(b => {
  const k = b.dataset.k;
  const on = e => { e.preventDefault(); if (!keys[k]) pressed[k] = true; keys[k] = true; b.classList.add('on'); };
  const off = e => { e.preventDefault(); keys[k] = false; b.classList.remove('on'); };
  b.addEventListener('pointerdown', on); b.addEventListener('pointerup', off); b.addEventListener('pointerleave', off); b.addEventListener('pointercancel', off);
});
cv.addEventListener('pointerdown', () => { if (ui.runner.checked) { pressed.j = true; keys.j = true; setTimeout(() => keys.j = false, 160); } });
const ui = { runner: $('runner'), wind: $('wind'), snow: $('snow'), boxes: $('boxes'), seams: $('seams'), order: $('order'), sunset: $('sunset') };
$('resetBtn').onclick = reset; ui.order.onchange = reset;

// ------------------------------------------------------------------ physics
const G = 2600, JUMP = Math.sqrt(2 * G * 3 * TS) + 8, RUN = 330, SPRING = 1450;
function surfaceIn(x, y, sx, center, allowOneWay) {
  // walkable surface y (px) of tile (x, y) at world px sx, or null
  const c = cell(x, y);
  if (full(x, y)) return y * TS;
  if (center && SLOPE[c]) return (y + SURF[c]((sx - x * TS) / TS)) * TS;
  if (c === '=' && allowOneWay) return y * TS;
  return null;
}
function groundBetween(y0, y1, allowOneWay) {
  // highest surface s with y0 <= s <= y1 under the player (centre samples slopes, edges sample flat tiles)
  let best = null;
  const xs = [[player.x + 5, false], [player.x + P.w / 2, true], [player.x + P.w - 5, false]];
  for (const [sx, center] of xs) {
    const tx = Math.floor(sx / TS);
    for (let ty = Math.floor((y0 - 2) / TS); ty <= Math.floor(y1 / TS); ty++) {
      const s = surfaceIn(tx, ty, sx, center, allowOneWay);
      if (s !== null && s >= y0 - 1 && s <= y1 && (best === null || s < best.s)) best = { s, tx, ty, c: cell(tx, ty) };
      // a slope tile one row below can also hold the centre (surface near its top)
    }
  }
  for (const o of objs) if (o.type === 'ramp') {
    // wooden kicker: walkable along kit.json props.ramp_kicker.surface (tile units from its anchor), sampled under the centre
    const h = rampHeight(o, player.x + P.w / 2); if (h === null) continue;
    const top = (o.y + 1) * TS - h * TS, lo = y0 - (player.wasOn ? 22 : 1);   // the snow lip at its foot is a small step up
    if (top >= lo && top <= y1 && (best === null || top < best.s)) best = { s: top, ramp: o, c: ' ' };
  }
  for (const o of objs) if (o.type === 'spring') {
    const top = (o.y + 1) * TS - TS * .56, l = o.x * TS + 8, r = o.x * TS + TS - 8;
    if (player.x + P.w > l && player.x < r && top >= y0 - 1 && top <= y1 && (best === null || top < best.s)) best = { s: top, spring: o };
  }
  return best;
}
function rampHeight(o, wx) {
  const sf = K.props.ramp_kicker && K.props.ramp_kicker.surface; if (!sf) return null;
  const u = wx / TS - (o.x + 1);
  if (u < sf[0][0] || u > sf[sf.length - 1][0]) return null;
  for (let i = 1; i < sf.length; i++) if (u <= sf[i][0]) { const [a, b] = [sf[i - 1], sf[i]]; return a[1] + (b[1] - a[1]) * (u - a[0]) / (b[0] - a[0] || 1); }
  return null;
}
function hitWall(x, y, stepTol) {
  const t0 = Math.floor((y + 4) / TS), t1 = Math.floor((y + P.h - 1 - stepTol) / TS);
  for (let ty = t0; ty <= t1; ty++) for (const sx of [x + 1, x + P.w - 1]) { const tx = Math.floor(sx / TS); if (full(tx, ty)) return { tx, ty }; }
  return null;
}
function die(why) {
  if (player.dead || st.inv > 0 || (Q.get('god') && why !== 'fell!')) return;
  if (st.shield && why !== 'fell!') { st.shield = false; st.inv = 1.2; player.vy = -JUMP * .6; spawnFx('ice_shatter', player.x + P.w / 2, player.y + P.h / 2, 1.4); st.msg = 'shield saved you'; st.msgT = 1.2; return; }
  player.dead = 0.9; st.deaths++;
  spawnFx('snow_puff', player.x + P.w / 2, player.y + P.h, 1.4);
  st.msg = why; st.msgT = 1.6;
}
function respawn() {
  player.x = spawn.x - P.w / 2; player.y = spawn.y - P.h; player.vx = 0; player.vy = 0; player.dead = 0;
  for (const o of objs) if (o.type === 'crack') { o.st = 0; o.t = 0; o.fall = null; }
  st.magnet = 0; st.boost = 0;
}
function step(dt) {
  const p = player;
  if (p.dead) { p.dead -= dt; if (p.dead <= 0) respawn(); return; }
  if (pressed.j) p.buf = 0.13;
  p.buf = Math.max(0, p.buf - dt); p.coy = Math.max(0, p.coy - dt);
  // horizontal intent
  let dir = ui.runner.checked ? 1 : (keys.r ? 1 : 0) - (keys.l ? 1 : 0);
  if (dir) p.face = dir;
  const target = dir * RUN * (st.boost > 0 ? 1.6 : 1);
  const acc = p.on ? (p.ice ? 520 : 3200) : 1900, dec = p.on ? (p.ice ? 140 : 2800) : 900;
  const a = dir ? acc : dec;
  if (p.vx < target) p.vx = Math.min(target, p.vx + a * dt); else if (p.vx > target) p.vx = Math.max(target, p.vx - a * dt);
  if (ui.wind.checked && !ui.runner.checked) p.vx += st.wind * 90 * dt;
  // jump
  if (p.buf && (p.on || p.coy) && !(keys.d && onPlank())) { p.vy = -JUMP; p.on = false; p.coy = 0; p.buf = 0; p.jumping = true; }
  if (p.buf && p.on && keys.d && onPlank()) { p.y += 6; p.on = false; p.buf = 0; p.drop = 0.2; }
  if (p.jumping && !keys.j && p.vy < -300) p.vy = -300;
  if (p.vy >= 0) p.jumping = false;
  p.drop = Math.max(0, (p.drop || 0) - dt);
  // move x
  const wasOn = p.on; p.wasOn = wasOn;
  p.x += p.vx * dt;
  const w = hitWall(p.x, p.y, wasOn ? 30 : 6);
  if (w) { p.x = p.vx > 0 ? w.tx * TS - P.w : (w.tx + 1) * TS; p.vx = 0; }
  // move y
  p.vy = Math.min(p.vy + G * dt, 1500);
  const prevB = p.y + P.h;
  p.y += p.vy * dt;
  p.on = false;
  if (p.vy >= 0) {
    const snap = wasOn ? 18 : 0;
    const g = groundBetween(prevB - (wasOn ? 6 : 0), p.y + P.h + snap, !p.drop);
    if (g) {
      p.y = g.s - P.h;
      if (g.spring) { p.vy = -SPRING; p.jumping = false; g.spring.t = 0; spawnFx('sparkle', p.x + P.w / 2, g.s, .8); }
      else {
        if (!wasOn && p.vy > 700) { spawnFx('snow_puff', p.x + P.w / 2, g.s, 1); p.squash = .12; }
        p.vy = 0; p.on = true; p.coy = 0.1;
        p.ice = g.c === '~' || g.c === 'I';
        if (g.c === 'C') { const o = crackAt(g.tx, g.ty); if (o && o.st === 0) { o.st = 1; o.t = 0; } }
        if (g.ramp) { p.rampNow = true; p.ice = false; }
      }
    }
  } else {
    for (const sx of [p.x + 4, p.x + P.w - 4]) {
      const tx = Math.floor(sx / TS), ty = Math.floor(p.y / TS);
      if (full(tx, ty)) { p.y = (ty + 1) * TS; p.vy = 0; break; }
    }
  }
  for (const sx of [p.x + 6, p.x + P.w / 2, p.x + P.w - 6]) {
    const tx = Math.floor(sx / TS), ty = Math.floor(p.y / TS), c = cell(tx, ty);
    if (CEIL[c]) { const u = (ty + CEIL[c][2]((sx - tx * TS) / TS)) * TS; if (p.y < u) { p.y = u; if (p.vy < 0) p.vy = 0; } }
  }
  if (!p.on && wasOn) {
    p.coy = p.vy >= 0 ? 0.1 : 0;
    if (p.lastRamp && p.vx > 120 && p.vy >= 0) { p.vy = -p.vx * 1.9; p.jumping = false; spawnFx('snow_puff', p.x + P.w / 2, p.y + P.h, .8); }
  }
  p.lastRamp = p.on && p.rampNow; p.rampNow = false;
  p.squash = Math.max(0, p.squash - dt);
  // hazards
  const box = { l: p.x + 6, r: p.x + P.w - 6, t: p.y + 6, b: p.y + P.h };
  const tx0 = Math.floor(box.l / TS), tx1 = Math.floor(box.r / TS), ty0 = Math.floor(box.t / TS), ty1 = Math.floor((box.b - 1) / TS);
  const hb = K.pieces.icespikes.hitbox;
  for (let ty = ty0; ty <= ty1; ty++) for (let tx = tx0; tx <= tx1; tx++) if (cell(tx, ty) === '^') {
    const l = (tx + hb[0]) * TS, r = (tx + hb[2]) * TS, t = (ty + hb[1]) * TS, b = (ty + hb[3]) * TS;
    if (box.r > l && box.l < r && box.b > t && box.t < b) die('ice spikes!');
  }
  if (p.y > ROWS * TS + 160) die('fell!');
  // objects
  for (const o of objs) {
    const ox = o.x * TS + TS / 2;
    if (o.type === 'pick' && !o.got) {
      if (o.px === undefined) { o.px = ox; o.py = o.y * TS + TS / 2; }
      const pcx = p.x + P.w / 2, pcy = p.y + P.h / 2;
      if (st.magnet > 0 && !(o.name in POWER) && Math.hypot(o.px - pcx, o.py - pcy) < 4.5 * TS) {
        const d = Math.hypot(o.px - pcx, o.py - pcy) || 1, v = Math.min(d, 900 * dt);
        o.px -= (o.px - pcx) / d * v; o.py -= (o.py - pcy) / d * v;
      }
      if (Math.abs(o.px - pcx) < 40 && o.py > p.y - 10 && o.py < p.y + P.h + 10) {
        o.got = true; spawnFx('sparkle', o.px, o.py, 1.2);
        if (o.name === 'coin') st.coins++;
        else if (o.name === 'magnet') { st.magnet = POWER.magnet; st.msg = 'magnet'; st.msgT = 1; }
        else if (o.name === 'shield') { st.shield = true; st.msg = 'shield'; st.msgT = 1; }
        else if (o.name === 'boost') { st.boost = POWER.boost; st.msg = 'boost!'; st.msgT = 1; }
        else st.gems++;
      }
    } else if (o.type === 'flag' && !o.on && Math.abs(ox - (p.x + P.w / 2)) < 40 && p.y + P.h > o.y * TS - TS) {
      o.on = true; spawn = { x: ox, y: (o.y + 1) * TS }; spawnFx('sparkle', ox, o.y * TS - 40, 2); st.msg = 'checkpoint'; st.msgT = 1.2;
    } else if (o.type === 'icicle') icicleStep(o, dt);
    else if (o.type === 'crack') crackStep(o, dt);
    else if (o.type === 'spring') o.t += dt;
  }
  st.dist = Math.max(st.dist, Math.floor((p.x - st.x0) / TS));
  st.magnet = Math.max(0, st.magnet - dt); st.boost = Math.max(0, st.boost - dt); st.inv = Math.max(0, st.inv - dt);
  if (st.boost > 0 && p.on && Math.random() < dt * 30) spawnFx('snow_puff', p.x + (p.vx > 0 ? 0 : P.w), p.y + P.h, .45);
}
function onPlank() { const g = groundBetween(player.y + P.h - 1, player.y + P.h + 2, true); return g && g.c === '='; }
function icicleStep(o, dt) {
  const p = player, ox = o.x * TS + TS / 2, pc = p.x + P.w / 2;
  if (o.st === 'hang' && pc > ox - 3.2 * TS && pc < ox + TS && p.y > o.y * TS) { o.st = 'crack'; o.t = 0; }
  else if (o.st === 'crack') { o.t += dt; if (o.t > .5) { o.st = 'fall'; o.vy = 0; } }
  else if (o.st === 'fall') {
    o.vy += G * .8 * dt; o.dy += o.vy * dt;
    const tipY = o.y * TS + o.dy + TS * 1.75;
    // ground under the tip
    const tx = o.x, ty = Math.floor(tipY / TS);
    let s = null;
    for (let y = ty - 1; y <= ty; y++) { const v = surfaceIn(tx, y, ox, true, true); if (v !== null && v <= tipY) s = v; }
    if (s !== null || tipY > ROWS * TS + 100) { o.st = 'shards'; o.t = 0; o.gy = s ?? ROWS * TS; spawnFx('ice_shatter', ox, o.gy - 20, 1.3); }
    const l = ox - 12, r = ox + 12, t = o.y * TS + o.dy + TS * .3, b = tipY;
    if (p.x + P.w - 6 > l && p.x + 6 < r && p.y + P.h > t && p.y < b) die('icicle!');
  } else if (o.st === 'shards') { o.t += dt; if (o.t > 6 && Math.abs(ox - cam.x - VW / 2) > VW) { o.st = 'hang'; o.dy = 0; } }
}
function crackStep(o, dt) {
  if (o.st >= 1 && o.st < 3) {
    o.t += dt; o.st = o.t < .28 ? 1 : o.t < .56 ? 2 : 3;
    if (o.st === 3) { o.fall = { dy: 0, vy: 0, a: 1 }; spawnFx('ice_shatter', o.x * TS + TS / 2, o.y * TS + TS / 2, 1.2); o.t = 0; }
  } else if (o.st === 3) {
    o.t += dt; if (o.fall) { o.fall.vy += G * .7 * dt; o.fall.dy += o.fall.vy * dt; o.fall.a = Math.max(0, 1 - o.t / 0.9); }
    const pc = player.x + P.w / 2;
    if (o.t > 4 && Math.abs(pc - (o.x * TS + TS / 2)) > TS * 2) { o.st = 0; o.t = 0; o.fall = null; }
  }
}

// ------------------------------------------------------------------ fx, weather
function spawnFx(name, x, y, scale = 1) { if (FX[name]) fx.push({ name, x, y, t: 0, scale }); }
function newFlake(anywhere) {
  const d = [.35, .7, 1][Math.floor(Math.random() * 3)];
  return { x: Math.random() * (VW + 200) - 100, y: anywhere ? Math.random() * VH : -10 - Math.random() * 40, d, s: (.35 + Math.random() * .5) * d, k: Math.floor(Math.random() * 4), ph: Math.random() * 6, vy: (30 + Math.random() * 50) * (.5 + d) };
}
function weather(dt) {
  if (ui.wind.checked) {
    st.gustT -= dt;
    if (st.gustT <= 0) { st.windTarget = st.windTarget ? 0 : (Math.random() < .5 ? -1 : 1) * (0.6 + Math.random() * .4); st.gustT = st.windTarget ? 3 + Math.random() * 2 : 4 + Math.random() * 4; }
  } else st.windTarget = 0;
  st.wind += (st.windTarget - st.wind) * Math.min(1, dt * 1.5);
  if (Math.abs(st.wind) > .3 && Math.random() < dt * 4 * Math.abs(st.wind)) streaks.push({ x: st.wind > 0 ? -260 : VW + 260, y: 60 + Math.random() * (VH - 200), t: 0, v: st.wind * 900, s: .7 + Math.random() * .6 });
  for (const s of streaks) { s.t += dt; s.x += s.v * dt; }
  streaks = streaks.filter(s => s.t < 8 / 12 * 1.4 && s.x > -400 && s.x < VW + 400);
  if (!ui.snow.checked) return;
  for (const f of flakes) {
    f.ph += dt * 1.7; f.y += f.vy * dt; f.x += (Math.sin(f.ph) * 18 + st.wind * 260) * f.d * dt;
    if (f.y > VH + 10 || f.x < -120 || f.x > VW + 120) Object.assign(f, newFlake(false), f.x < -120 ? { x: VW + 100 } : f.x > VW + 120 ? { x: -100 } : {});
  }
}

// ------------------------------------------------------------------ draw
function drawParallax() {
  const s = VH / 1080, set = ui.sunset.checked ? PXS : PX, pre = ui.sunset.checked ? 'pxs:' : 'px:';
  for (const L of set.layers) {
    const im = IM[pre + L.id]; if (!im) continue;
    const w = L.w * s, h = L.h * s, y = L.y * s;
    if (L.id === 'sky') { ctx.drawImage(im, 0, 0, VW, VH); continue; }
    if (L.loop_x === false) { ctx.drawImage(im, (L.x || 0) * s - (cam.x * L.factor) % VW, y, w, h); continue; }
    let x = -((cam.x * L.factor - (L.auto_px_s || 0) * st.t * s) % w); if (x > 0) x -= w;
    const yy = y + (48 - cam.y) * L.factor;
    for (; x < VW; x += w) ctx.drawImage(im, Math.floor(x), yy, Math.ceil(w) + 1, h);
    if (L.fill_below) { ctx.fillStyle = L.fill_below; ctx.fillRect(0, yy + h - 2, VW, VH); }
  }
}
function drawFlakes(layerMax, layerMin) {
  if (!ui.snow.checked) return;
  const im = IM['fx:snowflakes']; if (!im) return;
  const c = FX.snowflakes.cell / 2;
  for (const f of flakes) if (f.d <= layerMax && f.d >= layerMin) {
    const sz = 22 * f.s + 4;
    ctx.globalAlpha = .55 + .45 * f.d;
    ctx.drawImage(im, f.k * c, 0, c, c, f.x - sz / 2, f.y - sz / 2, sz, sz);
  }
  ctx.globalAlpha = 1;
}
function drawTiles(x0, x1) {
  const sheetDraw = (im, col, row, x, y) => ctx.drawImage(im, col * TS, row * TS, TS, TS, x * TS, y * TS, TS, TS);
  for (let x = x0; x <= x1; x++) for (let y = 0; y < ROWS; y++) {
    const r = refs[x] && refs[x][y]; if (!r) continue;
    if (r.k === 'snow') sheetDraw(IM.snow, r.t.col, r.t.row, x, y);
    else if (r.k === 'slope') sheetDraw(IM.slopes, r.t.col, r.t.row, x, y);
    else if (r.k === 'ice') sheetDraw(IM.ice, r.m % 4, Math.floor(r.m / 4), x, y);
    else if (r.k === 'piece') ctx.drawImage(IM['pc:' + r.n], x * TS, y * TS);
    if (r.ice) ctx.drawImage(IM['pc:' + r.ice], x * TS, y * TS);
  }
}
function drawProp(name, cx, by, alpha = 1, dx = 0, dy = 0) {
  const p = K.props[name], im = IM['pr:' + name]; if (!im) return;
  const ax = p.anchor[0] / 2, ay = p.anchor[1] / 2;
  ctx.globalAlpha = alpha;
  if (p.anchor_kind === 'top_centre') ctx.drawImage(im, Math.round(cx - ax + dx), Math.round(by + dy));
  else ctx.drawImage(im, Math.round(cx - ax + dx), Math.round(by - ay + dy));
  ctx.globalAlpha = 1;
}
function drawObjects(x0, x1, layer) {
  for (const o of objs) {
    if (o.x < x0 - 3 || o.x > x1 + 3) continue;
    const cx = o.x * TS + TS / 2, by = (o.y + 1) * TS;
    if (layer === 'back' && o.type === 'ramp') drawProp('ramp_kicker', o.x * TS + TS, by);
    else if (layer === 'back' && o.type === 'post') drawPost(o, cx, by);
    else if (layer === 'front' && o.type === 'prop' && o.front) drawProp(o.name, cx, by);
    else if (layer === 'back' && o.type === 'prop' && !o.front) {
      drawProp(o.name, cx, by);
      const p = K.props[o.name];
      if (p.light_px && IM['fx:lantern_glow']) {
        const lx = cx - p.anchor[0] / 2 + p.light_px[0] / 2, ly = by - p.anchor[1] / 2 + p.light_px[1] / 2, r = 90 + 6 * Math.sin(st.t * 3 + o.x);
        ctx.globalCompositeOperation = 'screen'; ctx.drawImage(IM['fx:lantern_glow'], lx - r, ly - r, 2 * r, 2 * r); ctx.globalCompositeOperation = 'source-over';
      }
    } else if (layer === 'mid') {
      if (o.type === 'flag') drawProp(o.on ? 'flag_on' : 'flag_off', cx, by);
      else if (o.type === 'spring') drawProp(o.t < .25 ? 'spring_boing' : 'spring_idle', cx, by);
      else if (o.type === 'crack') {
        if (o.st < 3) drawProp(['iceblock_intact', 'iceblock_cracked', 'iceblock_breaking'][o.st], cx, by, 1, o.st === 2 ? Math.sin(st.t * 80) * 2 : 0);
        else if (o.fall && o.fall.a > 0) drawProp('iceblock_broken', cx, by, o.fall.a, 0, o.fall.dy);
      } else if (o.type === 'icicle') {
        if (o.st === 'hang') drawProp('icicle_hang', cx, o.y * TS);
        else if (o.st === 'crack') drawProp('icicle_crack', cx, o.y * TS, 1, Math.sin(st.t * 70) * 3);
        else if (o.st === 'fall') drawProp('icicle_fall', cx, o.y * TS, 1, 0, o.dy);
        else if (o.st === 'shards') drawProp('icicle_shards', cx, o.gy, Math.max(0, 1 - Math.max(0, o.t - 4) / 2));
      } else if (o.type === 'pick' && !o.got) {
        const bob = Math.sin(st.t * 3 + o.ph) * 4, cy = (o.py ?? o.y * TS + TS / 2) + bob, cx = o.px ?? o.x * TS + TS / 2;
        if (o.name === 'coin' && IM['fx:coin_spin']) {
          const f = Math.floor(st.t * 12 + o.ph * 2) % FX.coin_spin.frames, c = FX.coin_spin.cell / 2;
          ctx.drawImage(IM['fx:coin_spin'], f * c, 0, c, c, cx - 24, cy - 24, 48, 48);
        } else if (IM['ic:' + o.name]) {
          if (o.name in POWER) { ctx.fillStyle = 'rgba(255,255,255,.35)'; ctx.beginPath(); ctx.arc(cx, cy, 30 + 3 * Math.sin(st.t * 5), 0, 7); ctx.fill(); }
          ctx.drawImage(IM['ic:' + o.name], cx - 26, cy - 26, 52, 52);
        }
        else { ctx.fillStyle = '#f2c94c'; ctx.beginPath(); ctx.arc(cx, cy, 14, 0, 7); ctx.fill(); }
      }
    }
  }
}
function drawPost(o, cx, by) {
  // blank distance post (prop) + the distance written by code inside its text box
  const p = K.props.distance_post; if (!p || !IM['pr:distance_post']) return;
  drawProp('distance_post', cx, by);
  const tb = p.text_box; if (!tb) return;
  const x0 = cx - p.anchor[0] / 2 + tb[0] / 2, y0 = by - p.anchor[1] / 2 + tb[1] / 2, w = (tb[2] - tb[0]) / 2, h = (tb[3] - tb[1]) / 2;
  ctx.fillStyle = '#3a2a20'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  ctx.font = `bold ${Math.round(h * .62)}px system-ui`; ctx.fillText(o.m + ' m', x0 + w / 2, y0 + h / 2 + 1, w * .9);
  ctx.textAlign = 'left'; ctx.textBaseline = 'alphabetic';
}
function drawPlayer() {
  const p = player; if (p.dead || Q.get('noplayer')) return;
  if (st.inv > 0 && Math.floor(st.t * 16) % 2) return;
  const cx = p.x + P.w / 2, b = p.y + P.h;
  const sq = p.squash > 0 ? 1 - p.squash * 1.2 : 1, sx = 2 - sq;
  const run = p.on && Math.abs(p.vx) > 40 ? Math.sin(st.t * 18) * 3 : 0;
  ctx.save(); ctx.translate(cx, b); ctx.scale(sx, sq);
  ctx.fillStyle = 'rgba(30,40,60,.18)'; ctx.beginPath(); ctx.ellipse(0, 0, 22, 5, 0, 0, 7); ctx.fill();
  ctx.fillStyle = '#8b909c'; ctx.strokeStyle = '#4b5060'; ctx.lineWidth = 3;
  ctx.beginPath(); ctx.roundRect(-18, -66 + run * .3, 36, 64, 14); ctx.fill(); ctx.stroke();
  ctx.beginPath(); ctx.arc(p.face * 2, -78 + run * .5, 16, 0, 7); ctx.fill(); ctx.stroke();
  if (st.shield) { ctx.strokeStyle = 'rgba(120,220,255,.85)'; ctx.lineWidth = 4; ctx.beginPath(); ctx.ellipse(0, -50, 40, 62, 0, 0, 7); ctx.stroke(); }
  if (st.magnet > 0) { ctx.strokeStyle = `rgba(255,90,90,${.25 + .2 * Math.sin(st.t * 8)})`; ctx.lineWidth = 3; ctx.beginPath(); ctx.arc(0, -50, 4.5 * TS * ((st.t * 1.5) % 1), 0, 7); ctx.stroke(); }
  ctx.restore();
}
function drawFx() {
  for (const f of fx) {
    const m = FX[f.name], im = IM['fx:' + f.name]; if (!m || !im) continue;
    const fr = Math.floor(f.t * m.fps); if (fr >= m.frames) { f.dead = 1; continue; }
    const cw = (Array.isArray(m.cell) ? m.cell[0] : m.cell) / 2, ch = (Array.isArray(m.cell) ? m.cell[1] : m.cell) / 2;
    const w = cw * f.scale, h = ch * f.scale;
    const y = m.anchor === 'bottom_centre' ? f.y - h * .85 : f.y - h / 2;
    ctx.drawImage(im, fr * cw, 0, cw, ch, f.x - w / 2, y, w, h);
  }
  fx = fx.filter(f => !f.dead);
}
function drawStreaks() {
  const m = FX.wind_streak, im = IM['fx:wind_streak']; if (!m || !im) return;
  for (const s of streaks) {
    const fr = Math.min(m.frames - 1, Math.floor(s.t * m.fps)), cw = m.cell[0] / 2, ch = m.cell[1] / 2;
    ctx.save(); ctx.translate(s.x, s.y); if (s.v < 0) ctx.scale(-1, 1);
    ctx.globalAlpha = .8; ctx.drawImage(im, fr * cw, 0, cw, ch, -cw * s.s, -ch * s.s / 2, cw * 2 * s.s, ch * s.s); ctx.restore();
  }
  ctx.globalAlpha = 1;
}
function drawBoxes(x0, x1) {
  ctx.lineWidth = 2;
  for (let x = x0; x <= x1; x++) for (let y = 0; y < ROWS; y++) {
    const c = cell(x, y), X = x * TS, Y = y * TS;
    if (full(x, y)) { ctx.strokeStyle = cell(x, y) === 'I' || c === '~' ? 'rgba(0,200,255,.9)' : 'rgba(255,60,60,.7)'; ctx.strokeRect(X + 1, Y + 1, TS - 2, TS - 2); }
    else if (SLOPE[c] || CEIL[c]) {
      const t = SLOPE[c] ? K._slope[`slope${SLOPE[c][0]}_${SLOPE[c][1] ? 'down' : 'up'}`] : K._slope[`ceil${CEIL[c][0]}_${CEIL[c][1] ? 'down' : 'up'}`];
      ctx.strokeStyle = 'rgba(255,220,0,.95)'; ctx.beginPath();
      t.hitbox_poly.forEach(([u, v], i) => ctx[i ? 'lineTo' : 'moveTo'](X + u * TS, Y + v * TS)); ctx.closePath(); ctx.stroke();
    } else if (c === '=') { ctx.strokeStyle = 'rgba(80,255,120,.9)'; ctx.strokeRect(X, Y, TS, 6); }
    else if (c === '^') { const h = K.pieces.icespikes.hitbox; ctx.strokeStyle = 'rgba(255,0,200,.9)'; ctx.strokeRect(X + h[0] * TS, Y + h[1] * TS, (h[2] - h[0]) * TS, (h[3] - h[1]) * TS); }
  }
  for (const o of objs) if (o.type === 'ramp' && o.x >= x0 - 2 && o.x <= x1) {
    ctx.strokeStyle = 'rgba(255,220,0,.95)'; ctx.beginPath();
    K.props.ramp_kicker.hitbox_poly.forEach(([u, v], i) => ctx[i ? 'lineTo' : 'moveTo']((o.x + 1 + u) * TS, (o.y + 1 - v) * TS)); ctx.closePath(); ctx.stroke();
  }
  ctx.strokeStyle = '#fff'; ctx.strokeRect(player.x, player.y, P.w, P.h);
}
function draw() {
  ctx.clearRect(0, 0, VW, VH);
  drawParallax();
  drawFlakes(.4, 0);
  ctx.save(); ctx.translate(-Math.round(cam.x), -Math.round(cam.y));
  const x0 = Math.max(0, Math.floor(cam.x / TS) - 1), x1 = Math.min(worldW - 1, Math.floor((cam.x + VW) / TS) + 1);
  drawObjects(x0, x1, 'back');
  drawTiles(x0, x1);
  drawObjects(x0, x1, 'mid');
  drawPlayer();
  drawObjects(x0, x1, 'front');
  drawFx();
  if (ui.sunset.checked) {        // warm the day-painted tiles + props so they sit in the sunset sky
    ctx.globalCompositeOperation = 'multiply'; ctx.fillStyle = 'rgba(255,196,178,.55)';
    ctx.fillRect(cam.x - 2, cam.y - 2, VW + 4, VH + 4); ctx.globalCompositeOperation = 'source-over';
  }
  if (ui.seams.checked) for (const m of chunkMarks) {
    ctx.strokeStyle = 'rgba(255,80,40,.8)'; ctx.setLineDash([8, 6]); ctx.beginPath(); ctx.moveTo(m.x * TS, 0); ctx.lineTo(m.x * TS, ROWS * TS); ctx.stroke(); ctx.setLineDash([]);
    ctx.fillStyle = 'rgba(255,80,40,.9)'; ctx.font = 'bold 16px system-ui'; ctx.fillText(m.name, m.x * TS + 6, 96);
  }
  if (ui.boxes.checked) drawBoxes(x0, x1);
  ctx.restore();
  drawStreaks();
  drawFlakes(1, .5);
  if (Q.get('nohud')) return;
  // HUD
  ctx.fillStyle = 'rgba(20,30,50,.55)'; ctx.beginPath(); ctx.roundRect(12, 12, 330, 44, 12); ctx.fill();
  if (IM['ic:coin']) ctx.drawImage(IM['ic:coin'], 20, 16, 36, 36);
  ctx.fillStyle = '#fff'; ctx.font = 'bold 22px system-ui';
  ctx.fillText(`${st.coins}   ◆ ${st.gems}   ${st.dist} m   ✖ ${st.deaths}`, 62, 42);
  if (Math.abs(st.wind) > .3) { ctx.fillText(st.wind > 0 ? 'gust →' : '← gust', VW - 120, 42); }
  let hx = 356;
  for (const [n, on, left] of [['magnet', st.magnet > 0, st.magnet / POWER.magnet], ['shield', st.shield, 1], ['boost', st.boost > 0, st.boost / POWER.boost]]) {
    if (!on || !IM['ic:' + n]) continue;
    ctx.fillStyle = 'rgba(20,30,50,.55)'; ctx.beginPath(); ctx.roundRect(hx, 12, 52, 52, 12); ctx.fill();
    ctx.drawImage(IM['ic:' + n], hx + 4, 14, 44, 44);
    ctx.fillStyle = '#7fd6ea'; ctx.fillRect(hx + 6, 58, 40 * left, 4); hx += 60;
  }
  if (st.msgT > 0) { ctx.font = 'bold 34px system-ui'; ctx.textAlign = 'center'; ctx.fillText(st.msg, VW / 2, 140); ctx.textAlign = 'left'; }
}

// ------------------------------------------------------------------ loop
let last = 0;
function loop(t) {
  const dt = Math.min(0.05, (t - last) / 1000 || 0); last = t;
  frame(dt);
  if (Q.get('manual') !== '1') requestAnimationFrame(loop);
}
function frame(dt) {
  st.t += dt;
  if (pressed.reset) reset();
  if (pressed.boxes) ui.boxes.checked = !ui.boxes.checked;
  const n = Math.max(1, Math.ceil(dt / (1 / 240)));
  for (let i = 0; i < n; i++) { step(dt / n); for (const k in pressed) pressed[k] = false; }
  weather(dt);
  st.msgT = Math.max(0, (st.msgT || 0) - dt);
  for (const f of fx) f.t += dt;
  const look = ui.runner.checked ? 260 : 80 * player.face;
  if (!cam.fixed) {
    cam.x += (player.x + P.w / 2 - VW * .4 + look - cam.x) * Math.min(1, dt * 5);
    cam.x = Math.max(0, cam.x);
    cam.y += (Math.max(0, Math.min(ROWS * TS - VH, player.y - VH * .45)) - cam.y) * Math.min(1, dt * 4);
  }
  ensureWorld();
  draw();
}
window.__lab = { tick: dt => frame(dt), ui, cam, get player() { return player; }, get objs() { return objs; }, st, cell, keys, pressed, reset, grow: n => ensureWorld(n), get chunkMarks() { return chunkMarks; } };
boot();
