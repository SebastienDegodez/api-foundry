import type { ReactNode } from 'react';

export type FigureCardProps = {
  titleId: string;
  title: string;
  hint: string;
  children: ReactNode;
};

// One card of the row of figures: its title, its figure (or status) and a hint below.
export const FigureCard = ({ titleId, title, hint, children }: FigureCardProps) => (
  <section className="zone card" aria-labelledby={titleId}>
    <h3 id={titleId} className="eyebrow">{title}</h3>
    {children}
    <p className="hint">{hint}</p>
  </section>
);
