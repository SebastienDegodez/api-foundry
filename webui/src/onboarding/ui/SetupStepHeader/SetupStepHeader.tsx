import type { ReactNode } from 'react';

type SetupStepHeaderProps = { titleId: string; number: number; title: string; children: ReactNode };

// The number and title of a step, then what it says of the step (done, required, optional).
export const SetupStepHeader = ({ titleId, number, title, children }: SetupStepHeaderProps) => (
  <header>
    <span className="number">{number}</span><h3 id={titleId}>{title}</h3>
    {children}
  </header>
);
