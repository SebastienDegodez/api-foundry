import type { AdminViewModel } from '../useAdminViewModel';

export type AiCallsProps = Pick<AdminViewModel, 'label'> & { calls: NonNullable<AdminViewModel['calls']> };

// The latest AI calls, with their team space, time, provider and model, skill, score and input.
export const AiCalls = ({ label, calls }: AiCallsProps) => (
  <section className="card calls" aria-labelledby="calls-heading">
    <h3 id="calls-heading">{label('ui.admin.calls')}</h3>
    <p className="hint">{label('ui.admin.calls.intro')}</p>
    <div className="scroll">
      <table id="ai-calls">
        <thead>
          <tr>
            <th scope="col">{label('ui.admin.calls.space')}</th>
            <th scope="col">{label('ui.admin.calls.when')}</th>
            <th scope="col">{label('ui.admin.providers.provider')}</th>
            <th scope="col">{label('ui.admin.calls.skill')}</th>
            <th scope="col">{label('ui.admin.calls.score')}</th>
            <th scope="col">{label('ui.admin.calls.input')}</th>
          </tr>
        </thead>
        <tbody>
          {calls.empty !== null ? (
            <tr><td colSpan={6} className="empty">{calls.empty}</td></tr>
          ) : calls.rows.map(call => (
            <tr key={call.key}>
              <td>{call.teamSpace}</td>
              <td className="when">{call.when}</td>
              <td>
                {call.name}
                <br />
                <code className="model">{call.model}</code>
              </td>
              <td><code>{call.skill}</code></td>
              <td className="count">{call.score}</td>
              <td><pre className="input">{call.input}</pre></td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  </section>
);
