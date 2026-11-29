// Builds the map image and marker data for the video straight from the game's own data files,
// so the video always matches data/maps/field01.json.
import {readFileSync, writeFileSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import path from 'node:path';

const here = path.dirname(fileURLToPath(import.meta.url));
const gameRoot = path.resolve(here, '../..');
const readJsonc = (p) =>
	JSON.parse(readFileSync(path.join(gameRoot, p), 'utf8').replace(/^\s*\/\/.*$/gm, ''));

const map = readJsonc('data/maps/field01.json');
const tiles = Object.fromEntries(readJsonc('data/tiles.json').tiles.map((t) => [t.code, t]));
const TILE = 32;

const grid = map.rows.map((row) =>
	row.trim().split(/\s+/).map((cell) => {
		const m = /^([a-z])(\d)([nesw]?)$/.exec(cell);
		if (!m) throw new Error(`Bad cell ${cell}`);
		return {code: m[1], height: Number(m[2]), slope: m[3]};
	}),
);
const H = grid.length;
const W = grid[0].length;

const hex = (h) => [1, 3, 5].map((i) => parseInt(h.slice(i, i + 2), 16));
const shade = (h, f) =>
	'#' + hex(h).map((c) => Math.max(0, Math.min(255, Math.round(c * f))).toString(16).padStart(2, '0')).join('');
// Deterministic per-tile noise so the texture is stable across renders.
const noise = (x, z, k = 0) => {
	const s = Math.sin(x * 127.1 + z * 311.7 + k * 74.7) * 43758.5453;
	return s - Math.floor(s);
};

const out = [];
out.push(
	`<svg xmlns="http://www.w3.org/2000/svg" width="${W * TILE}" height="${H * TILE}" viewBox="0 0 ${W * TILE} ${H * TILE}" shape-rendering="crispEdges">`,
);
for (let z = 0; z < H; z++) {
	for (let x = 0; x < W; x++) {
		const c = grid[z][x];
		const t = tiles[c.code];
		const px = x * TILE;
		const pz = z * TILE;
		// Higher ground is brighter, like the game's lighting from above.
		const lift = 0.9 + c.height * 0.07 + (noise(x, z) - 0.5) * 0.08;
		out.push(`<rect x="${px}" y="${pz}" width="${TILE}" height="${TILE}" fill="${shade(t.topColor, lift)}"/>`);
		// 4x4 texel speckles for a nearest-filtered pixel look.
		for (let i = 0; i < 6; i++) {
			const sx = Math.floor(noise(x, z, i) * 8) * 4;
			const sz = Math.floor(noise(x, z, i + 10) * 8) * 4;
			const f = c.code === 'w' ? 1.18 : noise(x, z, i + 20) > 0.5 ? 1.12 : 0.86;
			out.push(`<rect x="${px + sx}" y="${pz + sz}" width="4" height="4" fill="${shade(t.topColor, lift * f)}"/>`);
		}
		if (c.slope) {
			// Ramp: stripes across the slope direction.
			for (let i = 0; i < 4; i++) {
				const o = i * 8 + 2;
				const r = c.slope === 'n' || c.slope === 's'
					? `x="${px}" y="${pz + o}" width="${TILE}" height="3"`
					: `x="${px + o}" y="${pz}" width="3" height="${TILE}"`;
				out.push(`<rect ${r} fill="${shade(t.topColor, lift * 0.78)}"/>`);
			}
		}
		// Cliff faces: a dark band on the south and east edge where the ground drops.
		const south = grid[z + 1]?.[x];
		if (south && south.height < c.height && !c.slope && !south.slope) {
			out.push(`<rect x="${px}" y="${pz + TILE - 6}" width="${TILE}" height="6" fill="${shade(t.sideColor ?? t.topColor, 0.8)}"/>`);
		}
		const east = grid[z][x + 1];
		if (east && east.height < c.height && !c.slope && !east.slope) {
			out.push(`<rect x="${px + TILE - 4}" y="${pz}" width="4" height="${TILE}" fill="${shade(t.sideColor ?? t.topColor, 0.7)}"/>`);
		}
	}
}
out.push('</svg>');
writeFileSync(path.join(here, '../public/meadow-field.svg'), out.join(''));

const monsterNames = Object.fromEntries(
	map.monsters.map((m) => [m.monster, readJsonc(`data/monsters/${m.monster}.json`).name ?? m.monster]),
);
writeFileSync(
	path.join(here, '../src/map-data.json'),
	JSON.stringify(
		{
			name: map.name,
			width: W,
			height: H,
			tile: TILE,
			spawn: map.spawn,
			npcs: map.npcs.map(({id, name, x, z}) => ({id, name, x, z})),
			triggers: map.triggers.map(({id, x, z, radius}) => ({id, x, z, radius})),
			monsters: map.monsters.map((m) => ({...m, name: monsterNames[m.monster]})),
		},
		null,
		2,
	),
);
console.log(`Map ${map.name}: ${W}x${H} tiles -> public/meadow-field.svg`);
