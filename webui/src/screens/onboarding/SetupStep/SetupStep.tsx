import type { ReactNode } from 'react';
import { SetupStepHeader } from './SetupStepHeader/SetupStepHeader';
import { SetupStepTitle } from './SetupStepTitle';

type SetupStepProps = { titleId: string; wide?: boolean; children: ReactNode };

const SetupStepFrame = ({ titleId, wide = false, children }: SetupStepProps) => (
  <SetupStepTitle value={titleId}>
    <section className={wide ? 'step wide' : 'step'} aria-labelledby={titleId}>{children}</section>
  </SetupStepTitle>
);

// A step of the first launch, labelled by its title; SetupStep.Header names it with its number and title.
export const SetupStep = Object.assign(SetupStepFrame, { Header: SetupStepHeader });
