// The first launch of a stand-alone team space (PRD E5.6, §19 Premier lancement): markup only, every text and condition
// comes from the ViewModel.
import type { KeyboardEvent } from 'react';
import type { OnboardingViewModel } from './useOnboardingViewModel';

export type OnboardingViewProps = { viewModel: OnboardingViewModel };

// Enter commits a text field, as the browser's change event does.
const committedOnEnter = (commit: () => void) => (event: KeyboardEvent<HTMLInputElement>) => {
  if (event.key === 'Enter') {
    commit();
  }
};

export function OnboardingView({ viewModel: vm }: OnboardingViewProps) {
  const { label, contracts, delivery, microcks, traffic } = vm;
  return (
    <section className="onboarding" aria-labelledby="setup-title">
      <div className="heading">
        <div className="intro">
          <h2 id="setup-title">{label('ui.setup.title')}</h2>
          <p>{label('ui.setup.intro')}</p>
        </div>
        <div className="actions">
          <button type="button" className="secondary" onClick={vm.skip}>{label('ui.setup.skipForNow')}</button>
          {' '}<button type="button" className="primary" onClick={vm.finish}>{label('ui.setup.finish')}</button>
        </div>
      </div>

      <div className="steps">
        <section className="step" aria-labelledby="step-space">
          <header>
            <span className="number">1</span><h3 id="step-space">{label('ui.setup.space')}</h3>
            <span className="done found">{label('ui.setup.done')}</span>
          </header>
          <label className="field" htmlFor="space-name">{label('ui.setup.space.name')}</label>
          {' '}<input id="space-name" value={vm.spaceName} readOnly />
          <p className="hint">{label('ui.setup.space.hint')}</p>
        </section>

        <section className="step" aria-labelledby="step-contracts">
          <header>
            <span className="number">2</span><h3 id="step-contracts">{label('ui.setup.contracts')}</h3>
            <span className="chip">{label('ui.setup.required')}</span>
          </header>
          <label className="field" htmlFor="forge">{label('ui.setup.contracts.forge')}</label>
          {' '}<select className="foundry-select" id="forge" value={contracts.forge.value} onChange={event => contracts.forge.choose(event.target.value)}>
            {contracts.forge.options.map(option => <option key={option.value} value={option.value}>{option.text}</option>)}
          </select>
          {' '}<label className="field" htmlFor="repository">{label('ui.setup.contracts.repository')}</label>
          {' '}<input id="repository" className="mono" value={contracts.repository.value} placeholder={contracts.repository.placeholder}
            onChange={event => contracts.repository.setValue(event.target.value)} onBlur={contracts.repository.commit}
            onKeyDown={committedOnEnter(contracts.repository.commit)} />
          <label className="field" htmlFor="contract-files">{label('ui.setup.contracts.files')}</label>
          {' '}<input id="contract-files" className="mono" value={contracts.files.value}
            onChange={event => contracts.files.setValue(event.target.value)} onBlur={contracts.files.commit}
            onKeyDown={committedOnEnter(contracts.files.commit)} />
          {contracts.found ? (
            <p id="contracts-found" className={contracts.found.some ? 'found' : undefined} role="status">{contracts.found.text}</p>
          ) : null}
          {contracts.truncated ? <p id="contracts-truncated" className="hint">{contracts.truncated}</p> : null}
        </section>

        <section className="step wide" aria-labelledby="step-delivery">
          <header>
            <span className="number">3</span><h3 id="step-delivery">{label('ui.setup.delivery')}</h3>
            <span className="chip">{label('ui.setup.required')}</span>
          </header>
          <label className="choice">
            <input type="radio" name="delivery" value="pull-requests" checked={delivery.value === 'pull-requests'}
              onChange={() => delivery.choose('pull-requests')} />
            <span>{delivery.pullRequests.text}<small>{delivery.pullRequests.hint}</small></span>
          </label>
          {' '}<label className="choice">
            <input type="radio" name="delivery" value="zip" checked={delivery.value === 'zip'} onChange={() => delivery.choose('zip')} />
            <span>{label('ui.setup.delivery.zip')}<small>{label('ui.setup.delivery.zip.hint')}</small></span>
          </label>
          {delivery.install ? (
            <a className="primary button" href={delivery.install} target="_blank" rel="noopener">{label('ui.setup.delivery.install')}</a>
          ) : null}
          {delivery.askAdministrator ? <p id="ask-administrator" className="hint">{label('ui.setup.delivery.askAdministrator')}</p> : null}
        </section>

        <section className="step" aria-labelledby="step-microcks">
          <header>
            <span className="number">4</span><h3 id="step-microcks">{label('ui.setup.microcks')}</h3>
            <span className="chip optional">{label('ui.setup.optional')}</span>
          </header>
          <label className="field" htmlFor="microcks-url">{label('ui.setup.microcks.url')}</label>
          {' '}<input id="microcks-url" className="mono" value={microcks.url.value} placeholder="https://microcks.preprod.local"
            onChange={event => microcks.url.setValue(event.target.value)} />
          <label className="field" htmlFor="service-account">{label('ui.setup.microcks.account')}</label>
          {' '}<input id="service-account" className="mono" value={microcks.account.value}
            onChange={event => microcks.account.setValue(event.target.value)} />
          <div className="row">
            <button type="button" className="secondary" onClick={microcks.connect}>{label('ui.setup.microcks.connect')}</button>
            {' '}<button type="button" className="secondary" onClick={microcks.skip}>{label('ui.setup.skip')}</button>
          </div>
          {microcks.connected ? (
            <p id="microcks-connected" className="recorded">{microcks.connected}</p>
          ) : (
            <p id="microcks-skipped" className="hint">{label('ui.setup.microcks.skipped')}</p>
          )}
        </section>

        <section className="step" aria-labelledby="step-traffic">
          <header>
            <span className="number">5</span><h3 id="step-traffic">{label('ui.setup.traffic')}</h3>
            <span className="chip optional">{label('ui.setup.optional')}</span>
          </header>
          <p className="text">{label('ui.setup.traffic.hint')}</p>
          <pre className="collector">{traffic.collector}</pre>
          <button type="button" className="secondary" onClick={traffic.skip}>{label('ui.setup.skip')}</button>
          {traffic.skipped ? <p className="hint">{label('ui.setup.traffic.skipped')}</p> : null}
        </section>

        <section className="step wide" aria-labelledby="step-ai">
          <header>
            <span className="number">6</span><h3 id="step-ai">{label('ui.setup.ai')}</h3>
            <span className="chip optional">{label('ui.setup.optional')}</span>
          </header>
          <p id="ai-choice" className="text">{label('ui.setup.ai.none')} <span className="muted">· {label('ui.setup.ai.default')}</span></p>
          <p className="hint">{label('ui.setup.ai.hint')}</p>
        </section>

        <section className="step wide" aria-labelledby="step-compare">
          <h3 id="step-compare">{label('ui.setup.compare')}</h3>
          <table>
            <thead>
              <tr>
                <th>{label('ui.setup.compare.capability')}</th>
                <th>{label('ui.setup.compare.without')}</th>
                <th>{label('ui.setup.compare.with')}</th>
              </tr>
            </thead>
            <tbody>
              {vm.capabilities.map(capability => (
                <tr key={capability.key}>
                  <td>{capability.name}</td>
                  <td className={capability.muted ? 'muted' : undefined}>{capability.without}</td>
                  <td>{capability.with}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </section>
      </div>
    </section>
  );
}
