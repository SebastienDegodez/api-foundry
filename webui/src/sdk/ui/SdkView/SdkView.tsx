// The « SDK » panel of an API (FR-401, FR-410, FR-411, EP-004-S02), as the mock-up draws it (docs/portal/maquettes/portal-sdk.png),
// with the decision in force: no package of the API is published, Kiota generates the code in the person's repository. On
// the left, one card per language: its logo, its name, which is the button that chooses it, how far Kiota has brought it and
// whether Foundry proved it, the chosen one outlined; under the cards, « Appeler acme-payments en C# »:
// the command to copy, beside it the one of the operations used with what to replace in it (EP-004-S04), each a group named
// by what it is, the hint describing the second; the packages of Kiota to add, with the command that installs them when
// there is one, then in .NET a call of the generated client aimed at the mock. On the right,
// « D'où vient ce client » (the contract, its dated audit and divergences, Kiota and its last proof) and « Vérifié avant
// publication » (how many examples of the API were verified on its mock, « non vérifié » when none). Above them, the SDK
// repositories of the API (EP-007): to its owner team, « Initialiser le dépôt .NET » with the logo of its language; while the pull request
// of the initialisation, or of a regeneration, is open, its link. The repository links its page on its forge, whatever its state; both links open
// a new window, which their name says (RGAA 13.2). Every expression is a row of the ViewModel.
import type { SdkViewModel } from '../useSdkViewModel/useSdkViewModel';
import { LanguageLogo } from '../../../shared/LanguageLogo/LanguageLogo';
import { LanguageMentions } from '../../../shared/LanguageMentions/LanguageMentions';
import { SdkCallCard } from '../SdkCallCard/SdkCallCard';
import './SdkView.css';

export const SdkView = ({ viewModel: vm }: { viewModel: SdkViewModel }) => {
  const { label, lines } = vm;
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
                  <li key={card.language} className="card language">
                    <LanguageLogo language={card.language} size={32} />
                    <div>
                      <button type="button" className="choose" aria-pressed={card.language === lines.chosen} onClick={() => vm.choose(card.language)}>{card.title}</button>
                      <LanguageMentions mentions={card.mentions} />
                    </div>
                  </li>
                ))}
              </ul>
              {lines.call ? <SdkCallCard call={lines.call} viewModel={vm} /> : null}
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
                        <LanguageLogo language={line.initialise} size={16} />{label('ui.sdk.repository.initialise', label(`ui.sdk.language.${line.initialise}`))}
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
                  <dd>{row.value ?? '–'}</dd>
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
