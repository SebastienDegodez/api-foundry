import type { SourcesViewModel } from '../useSourcesViewModel';

export type RepositoriesProps = { label: SourcesViewModel['label']; repositories: SourcesViewModel['repositories'] };

// The repositories of the team space (zone 5), with the access Foundry has to them.
export const Repositories = ({ label, repositories }: RepositoriesProps) => (
  <section id="repositories" className="zone card repositories" aria-labelledby="repositories-title">
    <h3 id="repositories-title">{label('ui.sources.repositories')}</h3>
    <p className="intro">{label('ui.sources.repositories.intro')}</p>
    {repositories ? (
      <table aria-labelledby="repositories-title">
        <thead>
          <tr>
            <th scope="col">{label('ui.sources.repositories.provider')}</th>
            <th scope="col">{label('ui.sources.repositories.access')}</th>
            <th scope="col">{label('ui.sources.repositories.repository')}</th>
          </tr>
        </thead>
        <tbody>
          {repositories.map(repository => (
            <tr key={repository.key} className="repository">
              <td className="provider">{repository.provider}</td>
              <td className="access"><span className="granted">&#10003; {label('ui.sources.repositories.readWrite')}</span></td>
              <td><code>{repository.name}</code></td>
            </tr>
          ))}
          {repositories.length === 0 ? (
            <tr><td colSpan={3} className="empty">{label('ui.sources.repositories.none')}</td></tr>
          ) : null}
        </tbody>
      </table>
    ) : null}
  </section>
);
