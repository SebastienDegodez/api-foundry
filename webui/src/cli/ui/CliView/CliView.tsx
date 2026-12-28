// The page « La CLI de vos API » of the portal (FR-501, FR-502), in the order of its mock-up: the title and its sentence, the
// terminal with a call of the operation chosen and its answer, « Copier », the command that describes the operation as JSON,
// the one that writes the sheets of the API for an agent (P5.4), then « Ce que la CLI apporte », « Lire la réponse »
// and « Codes de sortie » (FR-503), « D'où vient cette CLI » and how to create the token it signs in with (A6.1). The page
// shows only what the command line does today.
import { CliCommand } from '../CliCommand/CliCommand';
import { CliFacts } from '../CliFacts/CliFacts';
import type { CliViewModel } from '../useCliViewModel/useCliViewModel';

export type CliViewProps = { viewModel: CliViewModel };

export const CliView = ({ viewModel: vm }: CliViewProps) => {
  const { label, call } = vm;
  const shown = call && typeof call === 'object' ? call : null;
  return (
    <section id="cli" aria-labelledby="cli-title">
      <p className="back"><button type="button" className="secondary small" onClick={vm.onAgents}>{label('ui.cli.back')}</button></p>
      <h2 id="cli-title">{label('ui.cli.title')}</h2>
      <p className="lead">{label('ui.cli.lead')}</p>
      <div className="columns">
        <div>
          <div className="choices" id="cli-choices">
            <label htmlFor="cli-api">{label('ui.cli.api')}</label>
            <select id="cli-api" value={vm.chosenApi ?? ''} disabled={!vm.apis?.length} onChange={event => vm.chooseApi(event.target.value)}>
              {(vm.apis ?? []).map(name => <option key={name} value={name}>{name}</option>)}
            </select>
            <label htmlFor="cli-operation">{label('ui.cli.operation')}</label>
            <select id="cli-operation" value={vm.chosenOperation ?? ''} disabled={vm.operations.length === 0} onChange={event => vm.chooseOperation(event.target.value)}>
              {vm.operations.map(name => <option key={name} value={name}>{name}</option>)}
            </select>
          </div>
          <section className="terminal" aria-labelledby="cli-terminal">
            <header>
              <h3 id="cli-terminal">{vm.chosenOperation ?? label('ui.cli.terminal')}</h3>
              {shown ? (
                <button type="button" className="secondary small" onClick={vm.copy}>{label('ui.cli.copy')}</button>
              ) : null}
            </header>
            {call === 'loading' ? <p>{label('ui.cli.loading')}</p> : null}
            {call === null ? <p>{label('ui.cli.none')}</p> : null}
            {shown ? (
              <>
                <p className="command"><span aria-hidden="true">$ </span><code>{shown.command}</code></p>
                {shown.answer ? <p className="answer"><code>{shown.answer}</code></p> : null}
              </>
            ) : null}
          </section>
          <p className="copied" role="status">{vm.copied === 'call' ? label('ui.cli.copied') : ''}</p>
          {vm.schema ? (
            <CliCommand id="cli-schema" title={label('ui.cli.schema')} text={label('ui.cli.schema.text')} command={vm.schema} copy={label('ui.cli.schema.copy')}
              copied={vm.copied === 'schema' ? label('ui.cli.schema.copied') : null} onCopy={vm.copySchema} />
          ) : null}
          {vm.agentDoc ? (
            <CliCommand id="cli-agent-doc" title={label('ui.cli.agentDoc')} text={label('ui.cli.agentDoc.text')} command={vm.agentDoc} copy={label('ui.cli.agentDoc.copy')}
              copied={vm.copied === 'agentDoc' ? label('ui.cli.agentDoc.copied') : null} onCopy={vm.copyAgentDoc} />
          ) : null}
        </div>
        <aside aria-label={label('ui.cli.about')}>
          <CliFacts id="cli-brings" title={label('ui.cli.brings')} facts={vm.benefits} />
          <CliFacts id="cli-output" title={label('ui.cli.output')} facts={vm.outputs} />
          <CliFacts id="cli-exit" title={label('ui.cli.exit')} facts={vm.exitCodes} />
          <CliFacts id="cli-origin" title={label('ui.cli.origin')} facts={vm.origins} />
          <section className="card" aria-labelledby="cli-token">
            <h3 id="cli-token">{label('ui.cli.token')}</h3>
            <p>{label('ui.cli.token.text')}</p>
            <button type="button" className="secondary small" onClick={vm.onTokens}>{label('ui.cli.token.open')}</button>
          </section>
        </aside>
      </div>
    </section>
  );
};
