import type { AdminViewModel } from '../useAdminViewModel';

export type AiUsageProps = Pick<AdminViewModel, 'label' | 'usage'>;

// Zone 4: the calls of each provider over the last days, once the usage is read.
export const AiUsage = ({ label, usage }: AiUsageProps) => (
  <section className="card" aria-labelledby="usage-heading">
    <h3 id="usage-heading">{label('ui.admin.usage')}</h3>
    {usage ? (
      <>
        <table id="ai-usage">
          <thead>
            <tr>
              <th scope="col">{label('ui.admin.providers.provider')}</th>
              <th scope="col">{usage.callsHeading}</th>
            </tr>
          </thead>
          <tbody>
            {usage.empty !== null ? (
              <tr><td colSpan={2} className="empty">{usage.empty}</td></tr>
            ) : usage.rows.map(row => (
              <tr key={row.key}><td>{row.name}</td><td className="count">{row.calls}</td></tr>
            ))}
          </tbody>
        </table>
        {usage.unlisted ? <p className="hint unreadable" role="status">{label('ui.admin.usage.unlisted')}</p> : null}
        {usage.unreadable !== null ? <p className="hint unreadable" role="status">{usage.unreadable}</p> : null}
        <p className="hint">{label('ui.admin.usage.premium')}</p>
      </>
    ) : null}
  </section>
);
