// The Administration screen of the AI providers (PRD §19, Administration : fournisseurs IA; E4.5, §11 Audit): its header
// (zone 1), the providers the instance enables (zone 2), the data rules (zone 3), the calls of the last thirty days
// (zone 4) and the latest calls. Read only; every expression is a row of the ViewModel.
import type { AdminViewModel } from './useAdminViewModel';

export type AdminViewProps = { viewModel: AdminViewModel };

export function AdminView({ viewModel: vm }: AdminViewProps) {
  const { label } = vm;
  return (
    <section id="administration" className="administration">
      <p className="crumbs">
        {label('ui.admin.crumbs')}
        {vm.back ? (
          <>
            {' · '}
            <a href="#context" onClick={vm.back.open}>{vm.back.text}</a>
          </>
        ) : null}
      </p>
      <section className="zone-header" aria-labelledby="admin-heading">
        <h2 id="admin-heading">{label('ui.admin.title')}</h2>
        <p>{label('ui.admin.intro')}</p>
      </section>
      {vm.providers ? (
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
              {vm.providers.map(row => (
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
                      <span className="status enabled">✓ {label('ui.admin.providers.enabled')}</span>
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
      ) : null}
      <div className="columns">
        <section className="card rules" aria-labelledby="rules-heading">
          <h3 id="rules-heading">{label('ui.admin.rules')}</h3>
          <label className="rule"><input type="checkbox" checked disabled readOnly /> {label('ui.admin.rules.synthetic')}</label>
          {' '}<label className="rule"><input type="checkbox" checked disabled readOnly /> {label('ui.admin.rules.journal')}</label>
          {' '}<label className="rule"><input type="checkbox" disabled /> {label('ui.admin.rules.network')}</label>
          <p className="hint">{label('ui.admin.rules.hint')}</p>
        </section>
        <section className="card" aria-labelledby="usage-heading">
          <h3 id="usage-heading">{label('ui.admin.usage')}</h3>
          {vm.usage ? (
            <>
              <table id="ai-usage">
                <thead>
                  <tr>
                    <th scope="col">{label('ui.admin.providers.provider')}</th>
                    <th scope="col">{vm.usage.callsHeading}</th>
                  </tr>
                </thead>
                <tbody>
                  {vm.usage.empty !== null ? (
                    <tr><td colSpan={2} className="empty">{vm.usage.empty}</td></tr>
                  ) : vm.usage.rows.map(row => (
                    <tr key={row.key}><td>{row.name}</td><td className="count">{row.calls}</td></tr>
                  ))}
                </tbody>
              </table>
              {vm.usage.unlisted ? <p className="hint unreadable" role="status">{label('ui.admin.usage.unlisted')}</p> : null}
              {vm.usage.unreadable !== null ? <p className="hint unreadable" role="status">{vm.usage.unreadable}</p> : null}
              <p className="hint">{label('ui.admin.usage.premium')}</p>
            </>
          ) : null}
        </section>
      </div>
      {vm.calls ? (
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
                {vm.calls.empty !== null ? (
                  <tr><td colSpan={6} className="empty">{vm.calls.empty}</td></tr>
                ) : vm.calls.rows.map(call => (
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
      ) : null}
    </section>
  );
}
