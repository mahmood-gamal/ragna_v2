import React from 'react';
import {Composition} from 'remotion';
import {MeadowFieldMap, DURATION} from './MeadowFieldMap';

export const RemotionRoot: React.FC = () => (
	<Composition
		id="MeadowFieldMap"
		component={MeadowFieldMap}
		durationInFrames={DURATION}
		fps={30}
		width={1920}
		height={1080}
	/>
);
