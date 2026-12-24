import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import type { OverviewViewModel, ProposedContractsZone } from '../useOverviewViewModel';

export type ProposedContractsProps = {
  zone: ProposedContractsZone;
  label: OverviewViewModel['label'];
};

// The proposed contracts of the team space (FR-107): each contract Foundry deduced from the traffic of a flow without a
// contract, when it was proposed, its operations and its state; Read unfolds it whole, Accept and Reject decide it once.
export const ProposedContracts = ({ zone, label }: ProposedContractsProps) => (
  <section className="zone panel" aria-labelledby="proposed-contracts-title">
    <h3 id="proposed-contracts-title">{label('ui.overview.proposedContracts')}</h3>
    <p className="intro">{zone.intro}</p>
    {zone.refusal === null ? null : <p className="refusal" role="alert">{zone.refusal}</p>}
    {zone.rows.length > 0 && (
      <ul id="proposed-contracts" className="rows">
        {zone.rows.map(row => (
          <li key={row.key}>
            <div className="line">
              <span className="summary">
                <span className="mono">{row.flow}</span>{' · '}{row.proposed}{' · '}{row.operations}{' · '}
                <span className={row.decided ? 'state decided' : 'state'}>{row.state}</span>
              </span>
              <span className="actions">
                <button
                  type="button"
                  className="secondary small"
                  aria-expanded={row.read.expanded}
                  aria-controls={`proposed-contract-${row.key}`}
                  onClick={row.read.run}
                >
                  {row.read.text}
                </button>
                {row.decisions.map(decision => (
                  <ChangeButton
                    key={decision.id}
                   
                    className={decision.primary ? 'primary small' : 'secondary small'}
                    disabled={decision.disabled}
                    onClick={decision.run}
                  >
                    {decision.text}
                  </ChangeButton>
                ))}
              </span>
            </div>
            {row.read.expanded ? (
              <div id={`proposed-contract-${row.key}`} className="reading">
                {row.reading === null ? null : (
                  <>
                    <ul className="operations">
                      {row.reading.operations.map(operation => (
                        <li key={operation.key}>
                          <span className="mono">{operation.title}</span>
                          <ul className="fields">
                            {operation.fields.map(field => <li key={field}>{field}</li>)}
                          </ul>
                        </li>
                      ))}
                    </ul>
                    <h4>{row.reading.documentTitle}</h4>
                    <pre className="document">{row.reading.document}</pre>
                  </>
                )}
              </div>
            ) : null}
          </li>
        ))}
      </ul>
    )}
    {zone.empty === null ? null : <p className="empty">{zone.empty}</p>}
  </section>
);
