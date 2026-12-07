import { use, type ReactNode } from 'react';
import { SetupStepTitle } from '../SetupStepTitle';

type SetupStepHeaderProps = { number: number; title: string; children: ReactNode };

// The number and title of a step, then what it says of the step (done, required, optional).
export const SetupStepHeader = ({ number, title, children }: SetupStepHeaderProps) => (
  <header>
    <span className="number">{number}</span><h3 id={use(SetupStepTitle)}>{title}</h3>
    {children}
  </header>
);
