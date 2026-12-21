// The « SDK » panel of an API (FR-401, FR-410, FR-411, EP-004-S02), as the mock-up draws it (docs/portal/maquettes/portal-sdk.png),
// with the decision in force: no package of the API is published, Kiota generates the code in the person's repository. On
// the left, one card per language, .NET « prêt », the chosen one outlined; under the cards, « Appeler acme-payments en C# »:
// the command to copy, beside it the one of the operations used with what to replace in it (EP-004-S04), the packages of Kiota to add, then a call of the generated client aimed at the mock. On the right,
// « D'où vient ce client » (the contract, its dated audit and divergences, Kiota and its last proof) and « Vérifié avant
// publication » (how many verified examples were replayed against the mock, « non vérifié » when none). Read only; every
// expression is a row of the ViewModel.
import type { SdkViewModel } from '../useSdkViewModel/useSdkViewModel';
import './SdkView.css';

export const SdkView = ({ viewModel: vm }: { viewModel: SdkViewModel }) => {
  const { label, lines } = vm;
  return (
    <section id="sdk" aria-labelledby="sdk-title">
      <h3 id="sdk-title">{label('ui.sdk.title')}</h3>
      <div className="columns">
        <div className="main">
          {lines ? (
            <>
              <ul className="cards" aria-label={label('ui.sdk.languages')}>
                {lines.cards.map(card => (
                  <li key={card.language} className="card language" aria-current={card.language === lines.chosen ? 'true' : undefined}>
                    <p className="head"><strong>{card.title}</strong> <span className="state">{card.state}</span></p>
                    <p className="line">{card.line}</p>
                  </li>
                ))}
              </ul>
              <article className="card snippet" aria-labelledby="sdk-snippet-title">
                <h4 id="sdk-snippet-title">{lines.snippetTitle}</h4>
                <p className="command">
                  <code aria-label={label('ui.sdk.command')}>{lines.command}</code>
                  <button type="button" className="secondary small" onClick={() => vm.copy(lines.command)}>{label('ui.sdk.copy')}</button>
                </p>
                {lines.operations ? (
                  <>
                    <p className="command">
                      <code aria-label={label('ui.sdk.opsCommand')}>{lines.operations.command}</code>
                      <button type="button" className="secondary small" onClick={() => vm.copy(lines.operations!.command)}>{label('ui.sdk.copyOps')}</button>
                    </p>
                    <p className="hint">{lines.operations.hint}</p>
                  </>
                ) : null}
                {vm.copied ? <p className="copied" role="status">{label('ui.sdk.copied')}</p> : null}
                <h5>{label('ui.sdk.packages')}</h5>
                <ul className="packages">
                  {lines.packages.map(line => <li key={line}><code>{line}</code></li>)}
                </ul>
                <pre className="code"><code>{lines.snippet}</code></pre>
              </article>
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
                    <strong>{line.text}</strong> <code>{line.repository}</code>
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
