import type { OverviewViewModel } from '../useOverviewViewModel';

export type WaitingZoneProps = Pick<OverviewViewModel, 'label' | 'waiting'>;

// What waits for the team, and where to begin: one sentence, one action, then each type of finding, which opens « Quality » on it.
export const WaitingZone = ({ label, waiting }: WaitingZoneProps) => (
  <section className="zone waiting" aria-labelledby="waiting-title">
    <div className="first">
      <div>
        <h3 id="waiting-title">{waiting.title}</h3>
        {waiting.levels ? <p>{waiting.levels}</p> : null}
      </div>
      {waiting.action ? <button type="button" className="primary" onClick={waiting.action.run}>{waiting.action.text}</button> : null}
    </div>
    {waiting.types.length > 0 ? (
      <ul aria-label={label('ui.overview.findings.byType')}>
        {waiting.types.map(type => (
          <li key={type.key}>
            <button type="button" onClick={type.open}><span>{type.name}</span> <strong>{type.count}</strong></button>
          </li>
        ))}
      </ul>
    ) : null}
    {waiting.notes.map(note => <p key={note} className="note">{note}</p>)}
  </section>
);
