import type { PathPatternsViewModel } from '../usePathPatternsViewModel';

export type PatternJournalProps = {
  label: PathPatternsViewModel['label'];
  journal: NonNullable<PathPatternsViewModel['journal']>;
};

// The journal of the decisions taken on the patterns, the latest first.
export const PatternJournal = ({ label, journal }: PatternJournalProps) => (
  <>
    <h4>{label('ui.sources.patterns.journal')}</h4>
    <ul id="path-decisions" className="journal">
      {journal.rows.map(row => (
        <li key={row.key}>
          <span>{row.text}</span>
          {' '}<time dateTime={row.datetime}>{row.time}</time>
        </li>
      ))}
      {journal.rows.length === 0 ? <li className="muted">{label('ui.sources.patterns.journal.none')}</li> : null}
    </ul>
  </>
);
