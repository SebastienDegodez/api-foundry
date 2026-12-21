import type { LogRow, OverviewViewModel, RuleLine } from '../useOverviewViewModel';
import { TeamRule } from './TeamRule/TeamRule';

export type DecisionLogProps = {
  log: LogRow[];
  teamRule: RuleLine;
  mergeRule: RuleLine;
  label: OverviewViewModel['label'];
};

// The latest decisions, who took them and when, then the two team rules.
export const DecisionLog = ({ log, teamRule, mergeRule, label }: DecisionLogProps) => (
  <section id="decision-log" className="zone panel" aria-labelledby="log-title">
    <h3 id="log-title">{label('ui.overview.log')}</h3>
    {log.length > 0 ? (
      <ul className="log">
        {log.map(row => (
          <li key={row.key}>
            <strong>{row.who}</strong> {row.what}{' '}
            <span className="muted">· {row.day ? <time dateTime={row.day}>{row.when}</time> : row.when}</span>
          </li>
        ))}
      </ul>
    ) : (
      <p className="empty">{label('ui.overview.log.none')}</p>
    )}
    <TeamRule id="team-rule" rule={teamRule} />
    <TeamRule id="merge-rule" rule={mergeRule} />
  </section>
);
