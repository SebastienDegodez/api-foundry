// The first launch of a stand-alone team space (PRD E5.6, §19 Premier lancement): markup only, every text and condition
// comes from the ViewModel.
import { useContext, type KeyboardEvent } from 'react';
import { ChangeButton, ReadOnlyReason } from '../../shared/ChangeButton/ChangeButton';
import { CompareTable } from './CompareTable/CompareTable';
import { SetupStep } from './SetupStep/SetupStep';
import { SetupStepHeader } from './SetupStepHeader/SetupStepHeader';
import type { OnboardingViewModel } from './useOnboardingViewModel';

const MISSING_RIGHT = 'setup-missing-right';

export type OnboardingViewProps = { viewModel: OnboardingViewModel };

// Enter commits a text field, as the browser's change event does.
const committedOnEnter = (commit: () => void) => (event: KeyboardEvent<HTMLInputElement>) => {
  if (event.key === 'Enter') {
    commit();
  }
};

export const OnboardingView = ({ viewModel: vm }: OnboardingViewProps) => {
  const { label, contracts, delivery, microcks, traffic } = vm;
  // A reader of the space is already told that they only read it.
  const inherited = useContext(ReadOnlyReason);
  const missingRight = inherited ? null : vm.missingRight;
  return (
    <section className="onboarding" aria-labelledby="setup-title">
      <div className="heading">
        <div className="intro">
          <h2 id="setup-title">{label('ui.setup.title')}</h2>
          <p>{label('ui.setup.intro')}</p>
        </div>
        <div className="actions">
          <button type="button" className="secondary" onClick={vm.skip}>{label('ui.setup.skipForNow')}</button>
          {' '}<ReadOnlyReason value={inherited ?? (missingRight ? MISSING_RIGHT : null)}>
            <ChangeButton className="primary" onClick={vm.finish}>{label('ui.setup.finish')}</ChangeButton>
          </ReadOnlyReason>
        </div>
      </div>
      {missingRight ? <p id={MISSING_RIGHT} className="missing-right">{missingRight}</p> : null}

      <div className="steps">
        <SetupStep titleId="step-space">
          <SetupStepHeader titleId="step-space" number={1} title={label('ui.setup.space')}>
            <span className="done found">{label('ui.setup.done')}</span>
          </SetupStepHeader>
          <label className="field" htmlFor="space-name">{label('ui.setup.space.name')}</label>
          {' '}<input id="space-name" value={vm.spaceName} readOnly />
          <p className="hint">{label('ui.setup.space.hint')}</p>
        </SetupStep>

        <SetupStep titleId="step-contracts">
          <SetupStepHeader titleId="step-contracts" number={2} title={label('ui.setup.contracts')}>
            <span className="chip">{label('ui.setup.required')}</span>
          </SetupStepHeader>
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
        </SetupStep>

        <SetupStep titleId="step-delivery" wide>
          <SetupStepHeader titleId="step-delivery" number={3} title={label('ui.setup.delivery')}>
            <span className="chip">{label('ui.setup.required')}</span>
          </SetupStepHeader>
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
            <a className="primary" href={delivery.install} target="_blank" rel="noopener">{label('ui.setup.delivery.install')}</a>
          ) : null}
          {delivery.askAdministrator ? <p id="ask-administrator" className="hint">{label('ui.setup.delivery.askAdministrator')}</p> : null}
        </SetupStep>

        <SetupStep titleId="step-microcks">
          <SetupStepHeader titleId="step-microcks" number={4} title={label('ui.setup.microcks')}>
            <span className="chip optional">{label('ui.setup.optional')}</span>
          </SetupStepHeader>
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
        </SetupStep>

        <SetupStep titleId="step-traffic">
          <SetupStepHeader titleId="step-traffic" number={5} title={label('ui.setup.traffic')}>
            <span className="chip optional">{label('ui.setup.optional')}</span>
          </SetupStepHeader>
          <p className="text">{label('ui.setup.traffic.hint')}</p>
          <pre className="collector">{traffic.collector}</pre>
          <button type="button" className="secondary" onClick={traffic.skip}>{label('ui.setup.skip')}</button>
          {traffic.skipped ? <p className="hint">{label('ui.setup.traffic.skipped')}</p> : null}
        </SetupStep>

        <SetupStep titleId="step-ai" wide>
          <SetupStepHeader titleId="step-ai" number={6} title={label('ui.setup.ai')}>
            <span className="chip optional">{label('ui.setup.optional')}</span>
          </SetupStepHeader>
          <p id="ai-choice" className="text">{label('ui.setup.ai.none')} <span className="muted">· {label('ui.setup.ai.default')}</span></p>
          <p className="hint">{label('ui.setup.ai.hint')}</p>
        </SetupStep>

        <CompareTable label={label} capabilities={vm.capabilities} />
      </div>
    </section>
  );
};
