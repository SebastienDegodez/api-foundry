import './ScoringNote.css';
import type { ScoringViewModel } from '../useScoringViewModel/useScoringViewModel';

// Why the points shown are not those of the last contract: they are on their way, or could not be counted, and the owner team
// has it tried again. The date of the points shown moves up here, where it is needed.
export const ScoringNote = ({ scoring, scored }: { scoring: NonNullable<ScoringViewModel>; scored: string | null }) => (
  <div className="scoring">
    <div className="told" ref={scoring.node} tabIndex={-1} role="status">
      {scoring.failed ? <h4>{scored ? scoring.failed.outdated : scoring.failed.none}</h4> : null}
      <p>{scoring.text}</p>
      {scored ? <p className="last">{scoring.last} {scored}</p> : null}
      {scoring.failed?.owner ? <p>{scoring.failed.owner}</p> : null}
    </div>
    {scoring.failed?.restart ? (
      <button type="button" className="secondary" disabled={scoring.failed.restart.busy} onClick={scoring.failed.restart.act}>{scoring.failed.restart.text}</button>
    ) : null}
    {scoring.refusal ? <p className="refusal" role="alert">{scoring.refusal}</p> : null}
  </div>
);
