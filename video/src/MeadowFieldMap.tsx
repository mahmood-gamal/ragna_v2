import React from 'react';
import {AbsoluteFill, Easing, Img, interpolate, spring, staticFile, useCurrentFrame, useVideoConfig} from 'remotion';
import data from './map-data.json';

export const DURATION = 600;

const T = data.tile;
const MAP_W = data.width * T;
const MAP_H = data.height * T;
// Game tiles are centred on integer coordinates, so world x sits at pixel (x + 0.5) * T.
const px = (v: number) => (v + 0.5) * T;

const FONT = '"Trebuchet MS", "Segoe UI", sans-serif';
const TITLE_FONT = 'Georgia, "Times New Roman", serif';
const INK = '#2b2116';
const PARCHMENT = '#f3e6c4';

// Camera keyframes: frame -> focus point (tile coords), zoom, pitch (deg), yaw (deg).
type Key = {f: number; x: number; z: number; zoom: number; pitch: number; yaw: number};
const KEYS: Key[] = [
	{f: 0, x: 19.5, z: 19.5, zoom: 0.78, pitch: 0, yaw: 0},
	{f: 70, x: 19.5, z: 19.5, zoom: 0.8, pitch: 0, yaw: 0},
	{f: 130, x: 19.5, z: 21, zoom: 1.05, pitch: 45, yaw: 0},
	{f: 190, x: 23.5, z: 32, zoom: 2.3, pitch: 45, yaw: -45},
	{f: 260, x: 23.5, z: 32, zoom: 2.45, pitch: 45, yaw: -45},
	{f: 320, x: 13, z: 18, zoom: 1.55, pitch: 45, yaw: 0},
	{f: 380, x: 13, z: 18, zoom: 1.6, pitch: 45, yaw: 0},
	{f: 440, x: 31.5, z: 20, zoom: 1.25, pitch: 45, yaw: 45},
	{f: 480, x: 31.5, z: 20, zoom: 1.3, pitch: 45, yaw: 45},
	{f: 520, x: 29, z: 9, zoom: 2.4, pitch: 45, yaw: 0},
	{f: 545, x: 29, z: 9, zoom: 2.5, pitch: 45, yaw: 0},
	{f: 590, x: 19.5, z: 20.5, zoom: 0.95, pitch: 40, yaw: 0},
];
const ease = Easing.inOut(Easing.cubic);
const cam = (frame: number, k: keyof Omit<Key, 'f'>) =>
	interpolate(frame, KEYS.map((key) => key.f), KEYS.map((key) => key[k]), {
		easing: ease,
		extrapolateLeft: 'clamp',
		extrapolateRight: 'clamp',
	});

// Route from the village up the dirt road and the east ramp to the hill overlook.
const ROUTE: [number, number][] = [
	[24, 30], [27, 29], [27.5, 15], [27.5, 13.5], [25, 11.5], [25, 7.5], [26.5, 7.5], [30, 8],
];
const ROUTE_D = ROUTE.map(([x, z], i) => `${i ? 'L' : 'M'}${px(x)} ${px(z)}`).join(' ');

const fadeIn = (frame: number, start: number, len = 15) =>
	interpolate(frame, [start, start + len], [0, 1], {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'});

/** A label that stands upright toward the camera, like the game's billboard sprites. */
const Billboard: React.FC<{
	x: number;
	z: number;
	pitch: number;
	yaw: number;
	zoom: number;
	appear: number;
	hideFrom?: number;
	children: React.ReactNode;
}> = ({x, z, pitch, yaw, zoom, appear, hideFrom, children}) => {
	const frame = useCurrentFrame();
	const {fps} = useVideoConfig();
	const pop = spring({frame: frame - appear, fps, config: {damping: 12, stiffness: 160}});
	const hide = hideFrom === undefined ? 1 : interpolate(frame, [hideFrom, hideFrom + 12], [1, 0], {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'});
	// Labels shrink a little when the camera is far out so the overview stays readable.
	const size = interpolate(zoom, [0.9, 2], [0.62, 1], {extrapolateLeft: 'clamp', extrapolateRight: 'clamp'});
	return (
		<div style={{position: 'absolute', left: px(x), top: px(z), transformStyle: 'preserve-3d'}}>
			<div
				style={{
					position: 'absolute',
					transformOrigin: '0 0',
					// Undo the plane rotation, then keep text a constant on-screen size.
					transform: `rotateZ(${-yaw}deg) rotateX(${-pitch}deg) scale(${(pop * size) / zoom})`,
					opacity: Math.min(1, pop) * hide,
				}}
			>
				<div style={{position: 'absolute', transform: 'translate(-50%, -100%)', paddingBottom: 18}}>{children}</div>
			</div>
		</div>
	);
};

const Tag: React.FC<{color: string; title: string; sub?: string}> = ({color, title, sub}) => (
	<div
		style={{
			fontFamily: FONT,
			whiteSpace: 'nowrap',
			background: PARCHMENT,
			color: INK,
			border: `3px solid ${INK}`,
			borderLeft: `10px solid ${color}`,
			borderRadius: 6,
			padding: '6px 14px',
			boxShadow: '0 6px 0 rgba(0,0,0,0.35)',
			textAlign: 'center',
		}}
	>
		<div style={{fontSize: 26, fontWeight: 700}}>{title}</div>
		{sub ? <div style={{fontSize: 18, opacity: 0.75}}>{sub}</div> : null}
	</div>
);

const Ring: React.FC<{x: number; z: number; r: number; color: string; appear: number; dashed?: boolean}> = ({
	x,
	z,
	r,
	color,
	appear,
	dashed,
}) => {
	const frame = useCurrentFrame();
	const grow = interpolate(frame, [appear, appear + 18], [0, 1], {
		easing: Easing.out(Easing.back(1.6)),
		extrapolateLeft: 'clamp',
		extrapolateRight: 'clamp',
	});
	const pulse = 1 + 0.06 * Math.sin((frame - appear) / 6);
	return (
		<circle
			cx={px(x)}
			cy={px(z)}
			r={Math.max(0, r * T * grow * pulse)}
			fill={color}
			fillOpacity={0.22}
			stroke={color}
			strokeWidth={4}
			strokeDasharray={dashed ? '14 10' : undefined}
		/>
	);
};

const Dot: React.FC<{x: number; z: number; color: string; appear: number}> = ({x, z, color, appear}) => {
	const frame = useCurrentFrame();
	const {fps} = useVideoConfig();
	const s = spring({frame: frame - appear, fps, config: {damping: 10}});
	return <circle cx={px(x)} cy={px(z)} r={9 * s} fill={color} stroke={INK} strokeWidth={3} />;
};

const COLORS = {player: '#ffd23f', npc: '#4fc3f7', jelly: '#e84a8a', shroomling: '#b06cff', story: '#ff8c2b'};
const monsterColor = (m: string) => (m === 'jelly' ? COLORS.jelly : COLORS.shroomling);

export const MeadowFieldMap: React.FC = () => {
	const frame = useCurrentFrame();
	const {width, height} = useVideoConfig();
	const x = cam(frame, 'x');
	const z = cam(frame, 'z');
	const zoom = cam(frame, 'zoom');
	const pitch = cam(frame, 'pitch');
	const yaw = cam(frame, 'yaw');

	// When each group of markers appears.
	const VILLAGE = 175;
	const JELLY = 300;
	const SHROOM = 420;
	const ROUTE_START = 330;
	const OVERLOOK = 505;
	const LEGEND = 560;

	const routeDraw = interpolate(frame, [ROUTE_START, OVERLOOK + 10], [0, 1], {
		easing: Easing.inOut(Easing.quad),
		extrapolateLeft: 'clamp',
		extrapolateRight: 'clamp',
	});

	const titleOpacity = interpolate(frame, [10, 30, 95, 120], [0, 1, 1, 0], {
		extrapolateLeft: 'clamp',
		extrapolateRight: 'clamp',
	});
	const endOpacity = fadeIn(frame, LEGEND);
	const fadeFromBlack = interpolate(frame, [0, 15, DURATION - 12, DURATION], [1, 0, 0, 1], {
		extrapolateLeft: 'clamp',
		extrapolateRight: 'clamp',
	});

	const CAPTIONS: {from: number; to: number; text: string}[] = [
		{from: VILLAGE - 10, to: JELLY - 20, text: 'The village — start here'},
		{from: JELLY - 20, to: SHROOM - 20, text: 'Jelly meadows — easy hunting'},
		{from: SHROOM - 20, to: OVERLOOK - 15, text: 'Shroomling patches — tougher foes'},
		{from: OVERLOOK - 15, to: LEGEND - 5, text: 'The hill overlook — a story awaits'},
	];
	const active = CAPTIONS.find((c) => frame >= c.from && frame < c.to);
	const caption = active?.text;
	const captionStart = active?.from;

	const mb = {pitch, yaw, zoom};

	return (
		<AbsoluteFill style={{background: 'radial-gradient(circle at 50% 40%, #31465a 0%, #121a24 75%)', overflow: 'hidden'}}>
			<AbsoluteFill style={{perspective: 2200, perspectiveOrigin: '50% 45%'}}>
				<div
					style={{
						position: 'absolute',
						left: width / 2 - MAP_W / 2,
						top: height / 2 - MAP_H / 2,
						width: MAP_W,
						height: MAP_H,
						transformStyle: 'preserve-3d',
						transform: `scale(${zoom}) rotateX(${pitch}deg) rotateZ(${yaw}deg) translate(${MAP_W / 2 - px(x - 0.5) - T / 2}px, ${MAP_H / 2 - px(z - 0.5) - T / 2}px)`,
					}}
				>
					{/* Cliff skirt under the map so the tilted board has some thickness. */}
					<div
						style={{
							position: 'absolute',
							inset: 0,
							background: '#5a4630',
							transform: 'translateZ(-40px)',
							boxShadow: '0 0 120px rgba(0,0,0,0.7)',
						}}
					/>
					<Img
						src={staticFile('meadow-field.svg')}
						style={{position: 'absolute', inset: 0, width: MAP_W, height: MAP_H, imageRendering: 'pixelated'}}
					/>
					<svg width={MAP_W} height={MAP_H} style={{position: 'absolute', inset: 0, overflow: 'visible'}}>
						{data.monsters.map((m, i) => (
							<Ring
								key={i}
								x={m.x}
								z={m.z}
								r={m.radius}
								color={monsterColor(m.monster)}
								appear={(m.monster === 'jelly' ? JELLY : SHROOM) + i * 6}
							/>
						))}
						{data.triggers.map((t) => (
							<Ring key={t.id} x={t.x} z={t.z} r={t.radius} color={COLORS.story} appear={OVERLOOK} dashed />
						))}
						<path
							d={ROUTE_D}
							pathLength={1}
							fill="none"
							stroke={PARCHMENT}
							strokeWidth={7}
							strokeLinecap="round"
							strokeLinejoin="round"
							strokeDasharray={`${routeDraw * 1} 1`}
							opacity={routeDraw > 0 ? 0.95 : 0}
							style={{filter: 'drop-shadow(0 3px 0 rgba(0,0,0,0.45))'}}
						/>
						<Dot x={data.spawn.x} z={data.spawn.z} color={COLORS.player} appear={VILLAGE} />
						{data.npcs.map((n, i) => (
							<Dot key={n.id} x={n.x} z={n.z} color={COLORS.npc} appear={VILLAGE + 8 + i * 8} />
						))}
					</svg>

					<Billboard x={data.spawn.x} z={data.spawn.z} appear={VILLAGE} hideFrom={LEGEND - 30} {...mb}>
						<Tag color={COLORS.player} title="Spawn" />
					</Billboard>
					{data.npcs.map((n, i) => (
						<Billboard key={n.id} x={n.x} z={n.z} appear={VILLAGE + 8 + i * 8} hideFrom={LEGEND - 30} {...mb}>
							<Tag color={COLORS.npc} title={n.name} sub={n.id === 'merchant' ? 'Shop' : 'Quest'} />
						</Billboard>
					))}
					{data.monsters.map((m, i) => (
						<Billboard
							key={i}
							x={m.x}
							z={m.z + m.radius * 0.9}
							appear={(m.monster === 'jelly' ? JELLY : SHROOM) + 10 + i * 6}
							{...mb}
						>
							<Tag color={monsterColor(m.monster)} title={`${m.name} ×${m.count}`} />
						</Billboard>
					))}
					<Billboard x={data.spawn.x} z={data.spawn.z + 1} appear={LEGEND - 18} {...mb}>
						<Tag color={COLORS.npc} title="Village" sub="Spawn · Elder · Shop" />
					</Billboard>
					{data.triggers.map((t) => (
						<Billboard key={t.id} x={t.x} z={t.z} appear={OVERLOOK + 8} {...mb}>
							<Tag color={COLORS.story} title="Hill Overlook" sub="Story scene" />
						</Billboard>
					))}
				</div>
			</AbsoluteFill>

			{/* Opening title */}
			<AbsoluteFill style={{justifyContent: 'center', alignItems: 'center', opacity: titleOpacity}}>
				<div
					style={{
						fontFamily: TITLE_FONT,
						color: PARCHMENT,
						textAlign: 'center',
						textShadow: '0 6px 0 rgba(0,0,0,0.6), 0 0 40px rgba(0,0,0,0.8)',
						transform: `translateY(${interpolate(titleOpacity, [0, 1], [20, 0])}px)`,
					}}
				>
					<div style={{fontSize: 34, letterSpacing: 12, textTransform: 'uppercase'}}>Field 01</div>
					<div style={{fontSize: 130, fontWeight: 700}}>{data.name}</div>
				</div>
			</AbsoluteFill>

			{/* Section caption */}
			{caption && captionStart !== undefined ? (
				<div
					style={{
						position: 'absolute',
						left: 80,
						bottom: 80,
						fontFamily: TITLE_FONT,
						fontSize: 54,
						color: PARCHMENT,
						textShadow: '0 4px 0 rgba(0,0,0,0.7)',
						opacity: fadeIn(frame, captionStart),
						transform: `translateX(${interpolate(fadeIn(frame, captionStart), [0, 1], [-30, 0])}px)`,
					}}
				>
					{caption}
				</div>
			) : null}

			{/* Closing legend */}
			<div
				style={{
					position: 'absolute',
					right: 70,
					top: 70,
					opacity: endOpacity,
					fontFamily: FONT,
					background: PARCHMENT,
					color: INK,
					border: `4px solid ${INK}`,
					borderRadius: 10,
					padding: '22px 30px',
					fontSize: 28,
					boxShadow: '0 8px 0 rgba(0,0,0,0.4)',
				}}
			>
				<div style={{fontFamily: TITLE_FONT, fontSize: 40, fontWeight: 700, marginBottom: 10}}>{data.name}</div>
				{[
					[COLORS.player, 'Spawn'],
					[COLORS.npc, 'NPCs'],
					[COLORS.jelly, 'Jelly spawns'],
					[COLORS.shroomling, 'Shroomling spawns'],
					[COLORS.story, 'Story trigger'],
				].map(([c, label]) => (
					<div key={label} style={{display: 'flex', alignItems: 'center', gap: 14, margin: '6px 0'}}>
						<div style={{width: 22, height: 22, borderRadius: 11, background: c, border: `3px solid ${INK}`}} />
						{label}
					</div>
				))}
			</div>

			<AbsoluteFill style={{background: 'black', opacity: fadeFromBlack}} />
		</AbsoluteFill>
	);
};
