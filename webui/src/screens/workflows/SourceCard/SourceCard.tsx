import type { ReactNode } from 'react';

export type SourceCardProps = {
  id: string;
  title: string;
  intro: string;
  action: { id: string; text: string; disabled: boolean; run: () => void };
  // The files the way builds from, each a SourceFile.
  children: ReactNode;
};

// The sources of one way to build: its files, then the button that sends them.
export const SourceCard = ({ id, title, intro, action, children }: SourceCardProps) => (
  <section id={id} className="card" aria-labelledby={`${id}-title`}>
    <h3 id={`${id}-title`}>{title}</h3>
    <p className="intro">{intro}</p>
    {children}
    <p>
      <button type="button" id={action.id} className="primary" disabled={action.disabled} onClick={action.run}>{action.text}</button>
    </p>
  </section>
);
