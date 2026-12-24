import type { RightsViewModel } from '../useRightsViewModel/useRightsViewModel';
import './RoleJournal.css';

export type RoleJournalProps = Pick<RightsViewModel, 'label'> & { journal: NonNullable<RightsViewModel['journal']> };

// Every decision on the roles of the space, the most recent first.
export const RoleJournal = ({ label, journal }: RoleJournalProps) => (
  <section className="card" aria-labelledby="rights-journal-title">
    <h3 id="rights-journal-title">{label('ui.rights.journal.title')}</h3>
    <p className="hint">{label('ui.rights.journal.intro')}</p>
    {journal.empty ? <p className="empty">{journal.empty}</p> : (
      <ul className="role-journal" aria-labelledby="rights-journal-title">
        {journal.lines.map(line => (
          <li key={line.key}>
            {line.what}
            <span className="trace">{line.trace}</span>
          </li>
        ))}
      </ul>
    )}
  </section>
);
