import type { ContextViewModel } from '../useContextViewModel';

export type SkillsCardProps = {
  label: ContextViewModel['label'];
  skills: NonNullable<ContextViewModel['zones']>['skills'];
};

// The skills and agents of the company and the team, and the files refused, left out of generations.
export const SkillsCard = ({ label, skills }: SkillsCardProps) => (
  <section id="skills" className="card" aria-labelledby="skills-heading">
    <h3 id="skills-heading">{label('ui.context.skills')}</h3>
    <p className="hint">
      {label('ui.context.skills.intro')} {label('ui.context.skills.throughAi')}
      {skills.noAi ? <> <strong>{label('ui.context.skills.noAi')}</strong></> : null}
    </p>
    {skills.list ? (
      <>
        {skills.list.rows.length ? (
          <table id="team-skills" aria-labelledby="skills-heading">
            <thead>
              <tr>
                <th scope="col">{label('ui.context.skills.skill')}</th>
                <th scope="col">{label('ui.context.skills.from')}</th>
                <th scope="col">{label('ui.context.skills.effect')}</th>
              </tr>
            </thead>
            <tbody>
              {skills.list.rows.map(row => (
                <tr key={row.key}>
                  <td className="skill-name">
                    <code>{row.name}</code>
                    {row.agent ? <span className="kind">{label('ui.context.skills.agent')}</span> : null}
                  </td>
                  <td>
                    {row.origin}
                    {row.commit ? <><br /><code className="commit" title={row.commitTitle}>{row.commit}</code></> : null}
                  </td>
                  <td>{row.description}</td>
                </tr>
              ))}
            </tbody>
          </table>
        ) : (
          <p className="hint">{label('ui.context.skills.none')}</p>
        )}
        {skills.list.refused.length ? (
          <>
            <h4 className="refused-heading">{label('ui.context.skills.refused')}</h4>
            <ul id="refused-skills" className="refused-skills">
              {skills.list.refused.map(row => (
                <li key={row.key}>
                  <span className="origin">{row.origin}</span> <code>{row.file}</code> <span className="reason">{row.reason}</span>
                </li>
              ))}
            </ul>
          </>
        ) : null}
      </>
    ) : null}
  </section>
);
