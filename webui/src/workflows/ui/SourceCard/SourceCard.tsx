import type { ReactNode } from 'react';
import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import { OfOneApi } from '../../../shared/OfOneApi/OfOneApi';

export type SourceCardProps = {
  id: string;
  title: string;
  intro: string;
  // An action that opens a proposal is refused to a reader, unless they were given the API of its contract file; the others
  // only build a file.
  action: { id: string; text: string; disabled: boolean; run: () => void; changes?: boolean };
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
      {action.changes ? (
        <OfOneApi api={null}>
          <ChangeButton id={action.id} className="primary" disabled={action.disabled} onClick={action.run}>{action.text}</ChangeButton>
        </OfOneApi>
      ) : (
        <button type="button" id={action.id} className="primary" disabled={action.disabled} onClick={action.run}>{action.text}</button>
      )}
    </p>
  </section>
);
