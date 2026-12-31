// The page « Connecter un agent » of the portal (EP-002-S03, FR-206, NFR-04), in the order of its mock-up: the title and its
// sentence; the card of the server: « Serveur MCP », its address and « Copier », the connection by authorization flow (the
// command that adds it to Claude Code, the sign-in in the browser, no token to copy), « Accès » as pills, « Aussi
// disponible »; then the card « Outils exposés à l'agent », their count and one row per tool; then the way to the page of
// the command line (FR-501), and the command that writes the sheets of an API (P5.4). Read only; every text is a
// row of the ViewModel, and no token is ever shown.
import type { AgentsViewModel } from '../useAgentsViewModel/useAgentsViewModel';

export type AgentsViewProps = { viewModel: AgentsViewModel };

export const AgentsView = ({ viewModel: vm }: AgentsViewProps) => {
  const { label, page } = vm;
  return (
    <section id="agents" aria-labelledby="agents-title">
      <h2 id="agents-title">{label('ui.agents.title')}</h2>
      <p className="lead">{label('ui.agents.lead')}</p>
      {page ? (
        <>
          <article className="card server" aria-labelledby="agents-server">
            <h3 id="agents-server">{label('ui.agents.server')}</h3>
            {page.address ? (
              <p className="field">
                <code className="address">{page.address}</code>
                <button type="button" className="secondary small" onClick={vm.copy}>
                  {label(vm.copied ? 'ui.agents.copied' : 'ui.agents.copy')}
                </button>
              </p>
            ) : (
              <p className="unpublished">{label('ui.agents.unpublished')}</p>
            )}
            <h4 id="agents-connect">{label('ui.agents.connect')}</h4>
            <ol className="steps" aria-labelledby="agents-connect">
              <li>
                {label('ui.agents.connect.add')}
                {page.command ? <code className="command">{page.command}</code> : null}
              </li>
              <li>{label('ui.agents.connect.signIn')}</li>
              <li>{label('ui.agents.connect.noToken')}</li>
            </ol>
            <h4 id="agents-access">{label('ui.agents.access')}</h4>
            <ul className="pills" aria-labelledby="agents-access">
              {page.pills.map(pill => <li key={pill}>{pill}</li>)}
            </ul>
            {page.also.length > 0 ? (
              <>
                <h4 id="agents-also">{label('ui.agents.also')}</h4>
                <ul className="also" aria-labelledby="agents-also">
                  {page.also.map(item => (
                    <li key={item.key}>
                      {item.address ? <a href={item.address} target="_blank" rel="noreferrer">{item.text}</a> : item.text}
                    </li>
                  ))}
                </ul>
              </>
            ) : null}
          </article>
          <article className="card tools" aria-labelledby="agents-tools">
            <header>
              <h3 id="agents-tools">{label('ui.agents.tools')}</h3>
              <p className="count">{page.count}</p>
            </header>
            <table aria-labelledby="agents-tools">
              <thead>
                <tr>
                  <th scope="col">{label('ui.agents.tool.name')}</th>
                  <th scope="col">{label('ui.agents.tool.does')}</th>
                  <th scope="col">{label('ui.agents.tool.use')}</th>
                </tr>
              </thead>
              <tbody>
                {page.tools.map(tool => (
                  <tr key={tool.name}>
                    <td><code>{tool.name}</code></td>
                    <td>{tool.does}</td>
                    <td><span className={tool.writes ? 'use writes' : 'use'}>{tool.use}</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </article>
          <article className="card cli" aria-labelledby="agents-cli">
            <h3 id="agents-cli">{label('ui.cli.title')}</h3>
            <p>{label('ui.agents.cli')}</p>
            <button type="button" className="secondary small" onClick={vm.onCli}>{label('ui.agents.cli.open')}</button>
            {vm.agentDoc ? (
              <>
                <h4 id="agents-doc">{label('ui.cli.agentDoc')}</h4>
                <p>{label('ui.cli.agentDoc.text')}</p>
                <p className="field">
                  <code className="address">{vm.agentDoc}</code>
                  <button type="button" className="secondary small" aria-describedby="agents-doc" onClick={vm.copyAgentDoc}>
                    {label(vm.agentDocCopied ? 'ui.agents.copied' : 'ui.cli.agentDoc.copy')}
                  </button>
                </p>
              </>
            ) : null}
          </article>
        </>
      ) : null}
    </section>
  );
};
