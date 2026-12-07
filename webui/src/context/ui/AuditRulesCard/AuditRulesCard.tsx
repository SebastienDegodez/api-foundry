import type { ContextViewModel } from '../useContextViewModel';

export type AuditRulesCardProps = {
  label: ContextViewModel['label'];
  rules: NonNullable<ContextViewModel['rules']>;
};

// The audit rules of the team, each with the level its ruleset sets.
export const AuditRulesCard = ({ label, rules }: AuditRulesCardProps) => (
  <section id="audit-rules" className="card rules" aria-labelledby="rules-heading">
    <div className="rules-header">
      <h3 id="rules-heading">{label('ui.context.rules.title')}</h3>
      <span className="ruleset">{rules.ruleset}</span>
    </div>
    <p className="intro">{label('ui.context.rules.intro')}</p>
    <table aria-labelledby="rules-heading">
      <thead>
        <tr>
          <th scope="col">{label('ui.context.rules.column.rule')}</th>
          <th scope="col">{label('ui.context.rules.column.what')}</th>
          <th scope="col">{label('ui.context.rules.column.version')}</th>
          <th scope="col">{label('ui.context.rules.column.level')}</th>
        </tr>
      </thead>
      <tbody>
        {rules.rows.map(row => (
          <tr key={row.key} className={`rule ${row.setting}`}>
            <td className="rule-name"><code>{row.rule}</code></td>
            <td>{row.title}</td>
            <td className="version">{row.version}</td>
            <td className="level"><span className={`setting ${row.setting}`}>{row.mark} {row.levelText}</span></td>
          </tr>
        ))}
      </tbody>
    </table>
  </section>
);
