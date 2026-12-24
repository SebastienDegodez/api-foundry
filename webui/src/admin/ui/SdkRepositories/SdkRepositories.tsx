import type { AdminViewModel } from '../useAdminViewModel';
import './SdkRepositories.css';

export type SdkRepositoriesProps = Pick<AdminViewModel, 'label'> & { sdk: NonNullable<AdminViewModel['sdk']> };

// The SDK repositories (EP-007): those the administrators gave to Foundry, and the setting « Dépôt SDK .NET » of an API,
// which gives Foundry a repository the administrator created. Foundry never creates one.
export const SdkRepositories = ({ label, sdk }: SdkRepositoriesProps) => (
  <section className="card sdk-repositories" aria-labelledby="sdk-repositories-title">
    <h3 id="sdk-repositories-title">{label('ui.admin.sdk.title')}</h3>
    <p className="hint">{label('ui.admin.sdk.intro')}</p>
    {sdk.empty ? (
      <p className="empty">{sdk.empty}</p>
    ) : (
      <table>
        <thead>
          <tr>
            <th scope="col">{label('ui.admin.sdk.api')}</th>
            <th scope="col">{label('ui.admin.sdk.language')}</th>
            <th scope="col">{label('ui.admin.sdk.repository')}</th>
            <th scope="col">{label('ui.admin.sdk.state')}</th>
          </tr>
        </thead>
        <tbody>
          {sdk.rows.map(row => (
            <tr key={row.key}>
              <td>{row.api}</td>
              <td>{row.language}</td>
              <td><code>{row.repository}</code></td>
              <td>{row.state}</td>
            </tr>
          ))}
        </tbody>
      </table>
    )}
    <form onSubmit={sdk.give}>
      <label>
        {label('ui.admin.sdk.api')}
        <select value={sdk.api} onChange={event => sdk.chooseApi(event.target.value)}>
          {sdk.apis.map(name => <option key={name} value={name}>{name}</option>)}
        </select>
      </label>
      <label>
        {label('ui.setup.contracts.forge')}
        <select value={sdk.forge} onChange={event => sdk.chooseForge(event.target.value)}>
          {sdk.forges.map(served => <option key={served.value} value={served.value}>{served.name}</option>)}
        </select>
      </label>
      <label>
        {label('ui.admin.sdk.field.csharp')}
        <input type="text" value={sdk.repository} onChange={event => sdk.typeRepository(event.target.value)}
          placeholder={sdk.example} spellCheck={false} autoComplete="off" />
      </label>
      <button type="submit" className="primary small" disabled={sdk.giving || !sdk.api || !sdk.repository.trim()}>{label('ui.admin.sdk.give')}</button>
    </form>
    {sdk.refusal ? <p className="refusal" role="alert">{sdk.refusal}</p> : null}
  </section>
);
