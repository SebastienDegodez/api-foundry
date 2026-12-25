// The « SDK » panel of an API (FR-401, FR-410, FR-411, EP-004-S02), as the mock-up draws it (docs/portal/maquettes/portal-sdk.png),
// with the decision in force: no package of the API is published, Kiota generates the code in the person's repository. On
// the left, one card per language: « prêt », its name is the button that chooses it, the chosen one outlined; « non éprouvé »,
// it says so without any button nor command (EP-004-S20, EP-004-S22); under the cards, « Appeler acme-payments en C# »:
// the command to copy, beside it the one of the operations used with what to replace in it (EP-004-S04), each a group named
// by what it is, the hint describing the second; the packages of Kiota to add, with the command that installs them when
// there is one, then in .NET a call of the generated client aimed at the mock. On the right,
// « D'où vient ce client » (the contract, its dated audit and divergences, Kiota and its last proof) and « Vérifié avant
// publication » (how many verified examples were replayed against the mock, « non vérifié » when none). Above them, the SDK
// repositories of the API (EP-007): to its owner team, « Initialiser le dépôt » with the logo of .NET; while the pull request
// of the initialisation is open, its link. The repository links its page on its forge, whatever its state; both links open
// a new window, which their name says (RGAA 13.2). Every expression is a row of the ViewModel.
import type { SdkViewModel } from '../useSdkViewModel/useSdkViewModel';
import './SdkView.css';

// The logo of .NET on the button that initialises its repository: decorative, the button says what it does.
const dotnetLogo = (
  <svg className="logo" viewBox="0 0 24 24" width="16" height="16" aria-hidden="true" focusable="false">
    <rect width="24" height="24" rx="4" fill="#512BD4" />
    <text x="12" y="15.5" textAnchor="middle" fontSize="7.5" fontWeight="700" fill="#FFFFFF" fontFamily="system-ui, sans-serif">.NET</text>
  </svg>
);

export const SdkView = ({ viewModel: vm }: { viewModel: SdkViewModel }) => {
  const { label, lines } = vm;
  const call = lines?.call;
  // A link that opens a new window says so in its name (RGAA 13.2), out of sight.
  const newWindow = <span className="visually-hidden"> {label('ui.sdk.repository.newWindow')}</span>;
  return (
    <section id="sdk" aria-labelledby="sdk-title">
      <h3 id="sdk-title">{label('ui.sdk.title')}</h3>
      <div className="columns">
        <div className="main">
          {lines ? (
            <>
              <ul className="cards" aria-label={label('ui.sdk.languages')}>
                {lines.cards.map(card => (
                  <li key={card.language} className={card.ready ? 'card language ready' : 'card language'}>
                    <p className="head">
                      {card.ready ? (
                        <button type="button" className="choose" aria-pressed={card.language === lines.chosen} onClick={() => vm.choose(card.language)}>{card.title}</button>
                      ) : <strong>{card.title}</strong>}{' '}
                      <span className="state">{card.state}</span>
                    </p>
                    <p className="line">{card.line}</p>
                  </li>
                ))}
              </ul>
              {call ? (
                <article className="card snippet" aria-labelledby="sdk-snippet-title">
                  <h4 id="sdk-snippet-title">{call.title}</h4>
                  <div className="command" role="group" aria-labelledby="sdk-command-name">
                    <span id="sdk-command-name" className="visually-hidden">{label('ui.sdk.command')}</span>
                    <code>{call.command}</code>
                    <button type="button" className="secondary small" onClick={() => vm.copy(call.command)}>{label('ui.sdk.copy')}</button>
                  </div>
                  {call.operations ? (
                    <>
                      <div className="command" role="group" aria-labelledby="sdk-ops-command-name" aria-describedby="sdk-ops-hint">
                        <span id="sdk-ops-command-name" className="visually-hidden">{label('ui.sdk.opsCommand')}</span>
                        <code>{call.operations.command}</code>
                        <button type="button" className="secondary small" onClick={() => vm.copy(call.operations!.command)}>{label('ui.sdk.copyOps')}</button>
                      </div>
                      <p id="sdk-ops-hint" className="hint">{call.operations.hint}</p>
                    </>
                  ) : null}
                  {vm.copied ? <p className="copied" role="status">{label('ui.sdk.copied')}</p> : null}
                  <h5 id="sdk-packages-title">{call.packages.title}</h5>
                  {call.packages.install ? (
                    <div className="command" role="group" aria-labelledby="sdk-packages-title">
                      <code>{call.packages.install}</code>
                      <button type="button" className="secondary small" onClick={() => vm.copy(call.packages.install!)}>{label('ui.sdk.copyInstall')}</button>
                    </div>
                  ) : (
                    <ul className="packages" aria-labelledby="sdk-packages-title">
                      {call.packages.list.map(line => <li key={line}><code>{line}</code></li>)}
                    </ul>
                  )}
                  {call.snippet ? <pre className="code"><code>{call.snippet}</code></pre> : null}
                </article>
              ) : null}
            </>
          ) : null}
        </div>
        <aside>
          {vm.repositories.length ? (
            <section className="card repositories" aria-labelledby="sdk-repositories-title">
              <h4 id="sdk-repositories-title">{label('ui.sdk.repository.title')}</h4>
              <ul>
                {vm.repositories.map(line => (
                  <li key={line.key}>
                    <strong>{line.text}</strong>{' '}
                    {line.address ? (
                      <a className="repository" href={line.address} target="_blank" rel="noreferrer">
                        <code>{line.repository}</code>{newWindow}
                      </a>
                    ) : <code>{line.repository}</code>}
                    {line.pullRequest ? (
                      <a className="pull-request" href={line.pullRequest} target="_blank" rel="noreferrer">{label('ui.sdk.repository.pullRequest')}{newWindow}</a>
                    ) : null}
                    {line.initialise ? (
                      <button type="button" className="primary small initialise" disabled={vm.initialising}
                        onClick={() => vm.initialise(line.initialise!)}>
                        {dotnetLogo}{label('ui.sdk.repository.initialise')}
                      </button>
                    ) : null}
                  </li>
                ))}
              </ul>
            </section>
          ) : null}
          <section className="card origin" aria-labelledby="sdk-origin-title">
            <h4 id="sdk-origin-title">{label('ui.sdk.origin.title')}</h4>
            <dl>
              {vm.origin.map(row => (
                <div key={row.name}>
                  <dt>{row.name}</dt>
                  <dd>{row.value}</dd>
                </div>
              ))}
            </dl>
          </section>
          <section className="card checked" aria-labelledby="sdk-checked-title">
            <h4 id="sdk-checked-title">{label('ui.sdk.checked.title')}</h4>
            {vm.verified ? (
              <p className="verified">
                {vm.verified.text}
                {vm.verified.unverified ? <> <strong className="unverified">{vm.verified.unverified}</strong></> : null}
              </p>
            ) : null}
            <ul>
              {vm.checked.map(line => <li key={line}>{line}</li>)}
            </ul>
          </section>
        </aside>
      </div>
    </section>
  );
};
