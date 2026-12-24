import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import { ApiChip } from '../../../shared/ApiChip/ApiChip';
import { OfOneApi } from '../../../shared/OfOneApi/OfOneApi';
import type { SourcesViewModel } from '../useSourcesViewModel';

export type TrafficCandidatesProps = { label: SourcesViewModel['label']; candidates: SourcesViewModel['candidates'] };

// The APIs the traffic holds candidate examples for, filtered by ownership, each opened into a proposal.
export const TrafficCandidates = ({ label, candidates }: TrafficCandidatesProps) => (
  <>
    <h4>{label('ui.sources.candidates')}</h4>
    {candidates ? (
      <>
        <label className="filter">
          {label('ui.ownership.filter')}
          {' '}<select className="foundry-select" id="candidates-filter" value={candidates.filter} onChange={event => candidates.setFilter(event.target.value)}>
            {candidates.options.map(option => <option key={option.value} value={option.value}>{option.text}</option>)}
          </select>
        </label>
        <ul id="traffic-candidates" className="candidates">
          {candidates.rows.map(candidate => (
            <li key={candidate.key} className="candidate">
              <ApiChip name={candidate.api} />
              {' '}<span className="count">{candidate.count}</span>
              {candidate.ownership ? (
                <span className={`${candidate.ownership.tone} ownership`} role="note" title={candidate.ownership.title}>
                  {candidate.ownership.chip}
                </span>
              ) : null}
              <OfOneApi api={candidate.apiName}>
                <ChangeButton className="primary small" disabled={candidate.open.disabled} title={candidate.open.title}
                  aria-label={candidate.open.ariaLabel} onClick={candidate.open.run}>
                  {label('ui.sources.openCandidates')}
                </ChangeButton>
              </OfOneApi>
            </li>
          ))}
          {candidates.empty ? <li className="empty">{candidates.empty}</li> : null}
        </ul>
      </>
    ) : null}
  </>
);
