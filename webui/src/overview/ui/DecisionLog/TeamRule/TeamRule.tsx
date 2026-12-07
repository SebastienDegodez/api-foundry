import type { RuleLine } from '../../useOverviewViewModel';

export type TeamRuleProps = {
  id: string;
  rule: RuleLine;
};

// A team rule under the log: what it did on its own, and whether it is on.
export const TeamRule = ({ id, rule }: TeamRuleProps) => (
  <p id={id} className="team-rule">
    <strong>{rule.title}</strong> {rule.summary}{' '}
    <span className="muted">· {rule.state}</span>
  </p>
);
