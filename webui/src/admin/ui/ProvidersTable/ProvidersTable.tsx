import type { AdminViewModel } from '../useAdminViewModel';

export type ProvidersTableProps = Pick<AdminViewModel, 'label'> & { providers: NonNullable<AdminViewModel['providers']> };

// Zone 2: the providers Foundry's settings enable, with their connection, their status and the spaces each serves.
export const ProvidersTable = ({ label, providers }: ProvidersTableProps) => (
  <section className="card" aria-label={label('ui.admin.providers')}>
    <table id="ai-providers">
      <thead>
        <tr>
          <th scope="col">{label('ui.admin.providers.provider')}</th>
          <th scope="col">{label('ui.admin.providers.connection')}</th>
          <th scope="col">{label('ui.admin.providers.status')}</th>
          <th scope="col">{label('ui.admin.providers.enabledFor')}</th>
        </tr>
      </thead>
      <tbody>
        {providers.map(row => (
          <tr key={row.key} className={row.configured ? 'configured' : undefined}>
            <td>
              {row.name}
              {row.model ? (
                <>
                  <br />
                  <code className="model">{row.model}</code>
                </>
              ) : null}
            </td>
            <td>
              {row.configured ? (
                <>
                  <code className="endpoint">{row.endpoint}</code>
                  {' '}<span className="secret">{row.credential}</span>
                </>
              ) : (
                <span className="secret">{row.how}</span>
              )}
            </td>
            <td>
              {row.configured ? (
                <span className="status enabled"><span aria-hidden="true">✓</span> {label('ui.admin.providers.enabled')}</span>
              ) : (
                <span className="status">{label('ui.admin.providers.notConfigured')}</span>
              )}
            </td>
            <td>{row.enabledFor}</td>
          </tr>
        ))}
      </tbody>
    </table>
    <p className="hint">{label('ui.admin.providers.settings')}</p>
  </section>
);
