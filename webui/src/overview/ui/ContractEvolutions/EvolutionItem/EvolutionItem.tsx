import type { EvolutionRow } from '../../../application/contractEvolutions';
import type { ContractEvolutionsZone } from '../../useContractEvolutions/useContractEvolutions';
import type { OverviewViewModel } from '../../useOverviewViewModel';
import { DecideEvolution } from '../DecideEvolution/DecideEvolution';
import { EvolutionDecision } from '../EvolutionDecision/EvolutionDecision';

export type EvolutionItemProps = { row: EvolutionRow; zone: ContractEvolutionsZone; label: OverviewViewModel['label'] };

// A change an agent proposes: who asks for what and why, then, unfolded, the exact lines, and its decision, taken or to take.
export const EvolutionItem = ({ row, zone, label }: EvolutionItemProps) => (
  <li>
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
    {row.decided === null ? <DecideEvolution id={row.key} zone={zone} label={label} /> : <EvolutionDecision decided={row.decided} label={label} />}
  </li>
);
