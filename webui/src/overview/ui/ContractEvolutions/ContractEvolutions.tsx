import type { ContractEvolutionsZone } from '../useContractEvolutions/useContractEvolutions';
import type { OverviewViewModel } from '../useOverviewViewModel';
import { EvolutionDecision } from './EvolutionDecision/EvolutionDecision';
import { EvolutionItem } from './EvolutionItem/EvolutionItem';

export type ContractEvolutionsProps = { zone: ContractEvolutionsZone; label: OverviewViewModel['label'] };

// The changes of contracts agents propose to the team (FR-204): who asks for what and why, then, unfolded, the exact lines. A person accepts
// or rejects each once; the decided ones stay folded below.
export const ContractEvolutions = ({ zone, label }: ContractEvolutionsProps) => (
  <section className="zone panel" aria-labelledby="contract-evolutions-title">
    <h3 id="contract-evolutions-title">{zone.title}</h3>
    <p className="intro">{zone.intro}</p>
    {zone.refusal === null ? null : <p className="refusal" role="alert">{zone.refusal}</p>}
    <div role="status">{zone.outcome === null ? null : <EvolutionDecision decided={zone.outcome} label={label} />}</div>
    {zone.waiting.length > 0 && (
      <ul className="rows">{zone.waiting.map(row => <EvolutionItem key={row.key} row={row} zone={zone} label={label} />)}</ul>
    )}
    {zone.decided === null ? null : (
      <details className="past">
        <summary>{zone.decided.title}</summary>
        <ul className="rows">{zone.decided.rows.map(row => <EvolutionItem key={row.key} row={row} zone={zone} label={label} />)}</ul>
      </details>
    )}
    {zone.unavailable === null ? null : <p className="intro">{zone.unavailable}</p>}
  </section>
);
