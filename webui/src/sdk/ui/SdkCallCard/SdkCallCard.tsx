// « Appeler acme-payments en C# », what the person copies in the language chosen: the command of the whole client, the one of the
// operations used with what to replace in it, the packages of Kiota, then in .NET a call of the client.
import type { SdkCall } from '../../application/sdk';
import { CopyCommand } from '../../../shared/CopyCommand/CopyCommand';
import type { SdkViewModel } from '../useSdkViewModel/useSdkViewModel';
import './SdkCallCard.css';

export const SdkCallCard = ({ call, viewModel: { label, copy, copied } }: { call: SdkCall; viewModel: Pick<SdkViewModel, 'label' | 'copy' | 'copied'> }) => (
  <article className="card snippet" aria-labelledby="sdk-snippet-title">
    <h4 id="sdk-snippet-title">{call.title}</h4>
    <CopyCommand command={call.command} copyLabel={label('ui.sdk.copy')} onCopy={copy} namedBy="sdk-command-name">
      <span id="sdk-command-name" className="visually-hidden">{label('ui.sdk.command')}</span>
    </CopyCommand>
    {call.operations ? (
      <>
        <CopyCommand command={call.operations.command} copyLabel={label('ui.sdk.copyOps')} onCopy={copy} namedBy="sdk-ops-command-name" describedBy="sdk-ops-hint">
          <span id="sdk-ops-command-name" className="visually-hidden">{label('ui.sdk.opsCommand')}</span>
        </CopyCommand>
        <p id="sdk-ops-hint" className="hint">{call.operations.hint}</p>
      </>
    ) : null}
    {copied ? <p className="copied" role="status">{label('ui.sdk.copied')}</p> : null}
    <h5 id="sdk-packages-title">{call.packages.title}</h5>
    {call.packages.install ? (
      <CopyCommand command={call.packages.install} copyLabel={label('ui.sdk.copyInstall')} onCopy={copy} namedBy="sdk-packages-title" />
    ) : (
      <ul className="packages" aria-labelledby="sdk-packages-title">
        {call.packages.list.map(line => <li key={line}><code>{line}</code></li>)}
      </ul>
    )}
    {call.snippet ? <pre className="code"><code>{call.snippet}</code></pre> : null}
  </article>
);
