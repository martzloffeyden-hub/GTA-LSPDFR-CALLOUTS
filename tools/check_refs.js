// Safety net for the reference-only RagePluginHook stub.
// Every RagePluginHook member our packs call must already be called by a working installed plugin
// (ref/rage_catalog.txt, built from LSPDFR, 686Callouts, NFS, SuperCallouts, Legacy Pursuits, RiskierTrafficStops),
// and every Rage type must keep the class/valuetype kind those plugins use. Otherwise RPH would throw
// MissingMethodException / TypeLoadException in game. Usage: node check_refs.js <catalog> <dll>...  (exit 1 on any miss)
const fs = require('fs');

function readMeta(file) {
  const b = fs.readFileSync(file);
  const pe = b.readUInt32LE(0x3c), nsec = b.readUInt16LE(pe + 6), optSize = b.readUInt16LE(pe + 20);
  const opt = pe + 24, magic = b.readUInt16LE(opt);
  const dd = opt + (magic === 0x20b ? 112 : 96);
  const secs = [];
  for (let i = 0; i < nsec; i++) {
    const s = opt + optSize + i * 40;
    secs.push({ va: b.readUInt32LE(s + 12), vs: b.readUInt32LE(s + 8), raw: b.readUInt32LE(s + 20), rs: b.readUInt32LE(s + 16) });
  }
  const off = rva => { for (const s of secs) if (rva >= s.va && rva < s.va + Math.max(s.vs, s.rs)) return rva - s.va + s.raw; throw new Error('rva ' + rva); };
  const cli = off(b.readUInt32LE(dd + 14 * 8)), md = off(b.readUInt32LE(cli + 8));
  let p = md + 16 + b.readUInt32LE(md + 12); const ns = b.readUInt16LE(p + 2); p += 4;
  const st = {};
  for (let i = 0; i < ns; i++) {
    const o = b.readUInt32LE(p); p += 8; let e = p; while (b[e] !== 0) e++;
    st[b.toString('ascii', p, e)] = md + o; p = (e + 4) & ~3;
  }
  const t = st['#~'] || st['#-'], heap = b[t + 6], valid = b.readBigUInt64LE(t + 8);
  let q = t + 24; const rows = new Array(64).fill(0);
  for (let i = 0; i < 64; i++) if ((valid >> BigInt(i)) & 1n) { rows[i] = b.readUInt32LE(q); q += 4; }
  const S = heap & 1 ? 4 : 2, G = heap & 2 ? 4 : 2, B = heap & 4 ? 4 : 2;
  const idx = tb => rows[tb] < 65536 ? 2 : 4;
  const coded = (tabs, bits) => Math.max(...tabs.map(x => x < 0 ? 0 : rows[x])) < (1 << (16 - bits)) ? 2 : 4;
  const TDOR = coded([2, 1, 0x1b], 2), HC = coded([4, 8, 0x17], 2);
  const HCA = coded([6, 4, 1, 2, 8, 9, 0xa, 0, 0xe, 0x17, 0x14, 0x11, 0x1a, 0x1b, 0x20, 0x23, 0x26, 0x27, 0x28, 0x2a, 0x2c, 0x2b], 5);
  const HFM = coded([4, 8], 1), HDS = coded([2, 6, 0x20], 2), MRP = coded([2, 1, 0x1a, 6, 0x1b], 3);
  const HS = coded([0x14, 0x17], 1), MDOR = coded([6, 0xa], 1), CAT = coded([-1, -1, 6, 0xa, -1], 3), RS = coded([0, 0x1a, 0x23, 1], 2);
  const schema = {
    0x00: [2, S, G, G, G], 0x01: [RS, S, S], 0x02: [4, S, S, TDOR, idx(4), idx(6)], 0x03: [idx(4)], 0x04: [2, S, B],
    0x05: [idx(6)], 0x06: [4, 2, 2, S, B, idx(8)], 0x07: [idx(8)], 0x08: [2, 2, S], 0x09: [idx(2), TDOR], 0x0a: [MRP, S, B],
    0x0b: [2, HC, B], 0x0c: [HCA, CAT, B], 0x0d: [HFM, B], 0x0e: [2, HDS, B], 0x0f: [2, 4, idx(2)], 0x10: [4, idx(4)],
    0x11: [B], 0x12: [idx(2), idx(0x14)], 0x13: [idx(0x14)], 0x14: [2, S, TDOR], 0x15: [idx(2), idx(0x17)], 0x16: [idx(0x17)],
    0x17: [2, S, B], 0x18: [2, idx(6), HS], 0x19: [idx(2), MDOR, MDOR], 0x1a: [S], 0x1b: [B]
  };
  const base = {}; let cur = q;
  for (let tb = 0; tb <= 0x1b; tb++) { base[tb] = cur; cur += rows[tb] * schema[tb].reduce((a, c) => a + c, 0); }
  const rd = (o, n) => n === 2 ? b.readUInt16LE(o) : b.readUInt32LE(o);
  const row = (tb, i) => { let o = base[tb] + (i - 1) * schema[tb].reduce((a, c) => a + c, 0); return schema[tb].map(sz => { const v = rd(o, sz); o += sz; return v; }); };
  const str = i => { let e = st['#Strings'] + i; while (b[e] !== 0) e++; return b.toString('utf8', st['#Strings'] + i, e); };
  const blob = i => {
    let o = st['#Blob'] + i, len = b[o];
    if ((len & 0x80) === 0) o += 1; else if ((len & 0xc0) === 0x80) { len = ((len & 0x3f) << 8) | b[o + 1]; o += 2; }
    else { len = ((len & 0x1f) << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3]; o += 4; }
    return b.subarray(o, o + len);
  };
  const typeRef = i => { const r = row(1, i); if ((r[0] & 3) === 3) return typeRef(r[0] >> 2) + '+' + str(r[1]); const n = str(r[2]); return (n ? n + '.' : '') + str(r[1]); };
  const typeDef = i => { const r = row(2, i); const n = str(r[2]); return (n ? n + '.' : '') + str(r[1]); };
  return { rows, row, str, blob, typeRef, typeDef };
}

function decoder(m, kinds) {
  const prim = { 1: 'void', 2: 'bool', 3: 'char', 4: 'i1', 5: 'u1', 6: 'i2', 7: 'u2', 8: 'i4', 9: 'u4', 0xa: 'i8', 0xb: 'u8', 0xc: 'r4', 0xd: 'r8', 0xe: 'string', 0x16: 'typedref', 0x18: 'native-int', 0x19: 'native-uint', 0x1c: 'object' };
  return function sig(buf) {
    let o = 0;
    const u = () => { const a = buf[o]; if ((a & 0x80) === 0) { o += 1; return a; } if ((a & 0xc0) === 0x80) { o += 2; return ((a & 0x3f) << 8) | buf[o - 1]; } o += 4; return ((a & 0x1f) << 24) | (buf[o - 3] << 16) | (buf[o - 2] << 8) | buf[o - 1]; };
    const tdor = kind => { const v = u(), tag = v & 3, r = v >> 2; const n = tag === 1 ? m.typeRef(r) : tag === 0 ? m.typeDef(r) : '[spec' + r + ']'; if (kind) kinds.push([n, kind]); return n; };
    const type = () => {
      const e = buf[o++];
      if (prim[e]) return prim[e];
      switch (e) {
        case 0x0f: return type() + '*';
        case 0x10: return type() + '&';
        case 0x11: return tdor('valuetype');
        case 0x12: return tdor('class');
        case 0x13: return 'var:' + u();
        case 0x1e: return 'mvar:' + u();
        case 0x1d: return type() + '[]';
        case 0x15: { const k = buf[o++]; const n = tdor(k === 0x11 ? 'valuetype' : 'class'); const c = u(); const a = []; for (let i = 0; i < c; i++) a.push(type()); return n + '<' + a.join(', ') + '>'; }
        case 0x14: { const t = type(); const rank = u(); const ns = u(); for (let i = 0; i < ns; i++) u(); const nl = u(); for (let i = 0; i < nl; i++) u(); return t + '[' + ','.repeat(rank - 1) + ']'; }
        case 0x1f: case 0x20: tdor(null); return type();
        case 0x45: return type();
        default: throw new Error('sig element 0x' + e.toString(16));
      }
    };
    const cc = buf[o++];
    if (cc === 0x06) return { field: true, type: type() };
    if (cc === 0x07) { const n = u(); const l = []; for (let i = 0; i < n; i++) l.push(type()); return { locals: l }; }
    if (cc === 0x0a) { const n = u(); const l = []; for (let i = 0; i < n; i++) l.push(type()); return { inst: l }; }
    const gen = cc & 0x10 ? u() : 0, n = u(), ret = type(), ps = [];
    for (let i = 0; i < n; i++) ps.push(type());
    return { hasThis: !!(cc & 0x20), gen, ret, ps };
  };
}

const [catalogFile, ...dlls] = process.argv.slice(2);
const text = fs.readFileSync(catalogFile, 'utf8');
const [membersPart, kindsPart] = text.split(/\n\s*KINDS\s*\n/);
const allowed = new Set(membersPart.split(/\r?\n/).map(s => s.trim()).filter(Boolean));
const knownKinds = new Map(kindsPart.split(/\r?\n/).filter(Boolean).map(l => l.split(' = ')));
// Static classes the plugins call (their members are checked line by line above).
for (const t of ['Rage.Game', 'Rage.World', 'Rage.MathHelper', 'Rage.Native.NativeFunction']) knownKinds.set(t, 'class');
let bad = 0, checked = 0;
for (const dll of dlls) {
  const m = readMeta(dll), kinds = [], sig = decoder(m, kinds);
  for (let i = 1; i <= m.rows[0x0a]; i++) {
    const r = m.row(0x0a, i), tag = r[0] & 7, pr = r[0] >> 3;
    const parent = tag === 1 ? m.typeRef(pr) : tag === 0 ? m.typeDef(pr) : '[other]';
    const name = m.str(r[1]), s = sig(m.blob(r[2]));
    if (!/^Rage[.]/.test(parent)) continue;
    checked++;
    const line = s.field ? `${parent} :: static field ${s.type} ${name}`
      : `${parent} :: ${s.hasThis ? '' : 'static '}${s.ret} ${name}${s.gen ? '<' + s.gen + '>' : ''}(${s.ps.join(', ')})`;
    if (!allowed.has(line)) { bad++; console.log('NOT_IN_CATALOG ' + dll.split(/[\\/]/).pop() + ' : ' + line); }
  }
  for (let i = 1; i <= m.rows[0x06]; i++) sig(m.blob(m.row(0x06, i)[4]));
  for (let i = 1; i <= m.rows[0x04]; i++) sig(m.blob(m.row(0x04, i)[2]));
  for (let i = 1; i <= m.rows[0x11]; i++) { try { sig(m.blob(m.row(0x11, i)[0])); } catch (e) { /* non-local standalone sigs */ } }
  for (let i = 1; i <= m.rows[0x1b]; i++) { const bl = m.blob(m.row(0x1b, i)[0]); sig(Buffer.concat([Buffer.from([0x07, 0x01]), bl])); }
  const seen = new Set();
  for (const [n, k] of kinds) {
    if (!/^Rage[.]/.test(n) || seen.has(n + k)) continue;
    seen.add(n + k);
    const want = knownKinds.get(n);
    if (!want) { bad++; console.log('UNKNOWN_KIND ' + n + ' used as ' + k); }
    else if (want !== k) { bad++; console.log('WRONG_KIND ' + n + ' is ' + want + ' but used as ' + k); }
  }
}
console.log('RAGE_REFS_CHECKED ' + checked + ' problems ' + bad);
process.exit(bad ? 1 : 0);
