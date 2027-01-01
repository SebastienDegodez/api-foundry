import type { ContractEvolutionsZone } from '../useOverviewViewModel';

export type ContractEvolutionsProps = { zone: ContractEvolutionsZone };

// The changes of contracts agents propose to the team (FR-204): who asks for what and why, then, unfolded, the exact lines.
export const ContractEvolutions = ({ zone }: ContractEvolutionsProps) => (
  <section className="zone panel" aria-labelledby="contract-evolutions-title">
    <h3 id="contract-evolutions-title">{zone.title}</h3>
    <p className="intro">{zone.intro}</p>
    {zone.rows.length > 0 && (
      <ul className="rows">
        {zone.rows.map(row => (
          <li key={row.key}>
            <p className="mono">{row.api}</p>
            <p className="who">{row.by}{' · '}{row.proposed}</p>
            <p className="reason">{row.reason}</p>
            <details>
              <summary>{row.read}</summary>
              {row.changes.map(change => (
                <div key={change.key} className="change">
                  <p className="who">{change.from}</p>
                  <pre>
                    {change.lines.map(line => <span key={line.key} className={line.kind}>{line.text}</span>)}
                  </pre>
                </div>
              ))}
            </details>
          </li>
        ))}
      </ul>
    )}
    {zone.unavailable === null ? null : <p className="intro">{zone.unavailable}</p>}
  </section>
);
