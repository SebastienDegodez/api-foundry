import { ChangeButton } from '../../shared/ChangeButton/ChangeButton';
import { MicrocksTest } from './MicrocksTest/MicrocksTest';
import type { FollowUpViewModel } from './useFollowUpViewModel';

export type FollowUpViewProps = { viewModel: FollowUpViewModel };

// « Who is right? », zone 5 of the divergence detail (PRD §19): markup only, everything it shows comes ready from the
// ViewModel.
export const FollowUpView = ({ viewModel: vm }: FollowUpViewProps) => {
  const { label, divergence, proposal } = vm;
  return (
    <section id="who-is-right" className="who-is-right" aria-labelledby="who-is-right-title">
      <h3 id="who-is-right-title">{label('ui.followUp.heading')}</h3>
      <p className="intro">{label('ui.followUp.intro')}</p>
      <div className="divergence">
        <label htmlFor="follow-up-divergence">{label('ui.followUp.divergence')}</label>
        {' '}<select className="foundry-select" id="follow-up-divergence" value={divergence.value} disabled={divergence.busy} onChange={event => divergence.choose(Number(event.target.value))}>
          {divergence.options.map((option, index) => (
            <option key={option.key} value={index}>{option.text}</option>
          ))}
        </select>
        {' '}{divergence.state ? <span className="state">{divergence.state}</span> : null}
      </div>
      <fieldset>
        <legend className="hidden">{label('ui.followUp.heading')}</legend>
        {vm.choices.map(choice => (
          <label key={choice.value} className={`choice${choice.checked ? ' checked' : ''}`}>
            <input type="radio" name="follow-up-choice" value={choice.value} checked={choice.checked} disabled={choice.disabled}
              aria-describedby={choice.hintId} onChange={choice.choose} />
            <span>
              <strong>{choice.text}</strong>
              {' '}<span id={choice.hintId} className="hint">{choice.hint}</span>
            </span>
          </label>
        ))}
      </fieldset>
      <div className="actions">
        <ChangeButton className="primary" disabled={vm.follow.disabled} onClick={vm.follow.run}>{vm.follow.text}</ChangeButton>
        {' '}<ChangeButton className="secondary" disabled={vm.ignore.disabled} onClick={vm.ignore.run}>{vm.ignore.text}</ChangeButton>
      </div>
      {vm.decided ? <p className="decided" role="status">{vm.decided}</p> : null}
      {proposal ? <MicrocksTest proposal={proposal} /> : null}
    </section>
  );
};
