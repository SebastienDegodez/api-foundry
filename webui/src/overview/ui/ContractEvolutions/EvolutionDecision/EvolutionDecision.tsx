import type { EvolutionDecided } from '../../../application/contractEvolutions';
import type { OverviewViewModel } from '../../useOverviewViewModel';

export type EvolutionDecisionProps = { decided: EvolutionDecided; label: OverviewViewModel['label'] };

// Who decided and when, then the pull request opened or why it was rejected.
export const EvolutionDecision = ({ decided, label }: EvolutionDecisionProps) => (
  <>
    <p className="decided">{decided.text}</p>
    {decided.rejection === null ? null : <p className="reason">{decided.rejection}</p>}
    {decided.pullRequest === null ? null : <p><a href={decided.pullRequest}>{label('ui.overview.contractEvolutions.pullRequest')}</a></p>}
  </>
);
