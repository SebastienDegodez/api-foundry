import type { ReactNode } from 'react';

type SetupStepProps = { titleId: string; wide?: boolean; children: ReactNode };

// A step of the first launch, labelled by its title.
export const SetupStep = ({ titleId, wide = false, children }: SetupStepProps) => (
  <section className={wide ? 'step wide' : 'step'} aria-labelledby={titleId}>{children}</section>
);
