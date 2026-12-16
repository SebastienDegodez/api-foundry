// The panel « Essayer » of the page of an operation (EP-001-S08, FR-104, FR-105), opened from the card of the mock and shown
// under its examples: its one target, the address of the mock of the API, as text; the list of the reviewed examples
// offered, the one chosen pressed; its request, read only; the button « Essayer »; then the answer of the mock as it is,
// its status and its body, or « mock injoignable » and nothing else, or the refusal of Foundry. No field: nothing is typed.
// Read only; every expression is a row of the ViewModel.
import type { TryOnMockViewModel } from '../useTryOnMockViewModel/useTryOnMockViewModel';

export type TryOnMockPanelProps = { viewModel: TryOnMockViewModel };

export const TryOnMockPanel = ({ viewModel: vm }: TryOnMockPanelProps) => {
  const { label } = vm;
  return (
    <section id="trial" className="trial card" aria-labelledby="trial-title">
      <header>
        <h4 id="trial-title">{label('ui.operations.try.title')}</h4>
        <button type="button" className="secondary small" onClick={vm.toggle}>{label('ui.operations.try.close')}</button>
      </header>
      <p className="target">
        <span>{label('ui.operations.try.target')}</span>
        <code>{vm.target}</code>
      </p>
      {vm.choices.length === 0 ? <p className="none">{label('ui.operations.try.none')}</p> : (
        <>
          <h5 id="trial-examples">{label('ui.operations.try.example')}</h5>
          <ul className="choices" aria-labelledby="trial-examples">
            {vm.choices.map(choice => (
              <li key={choice.name}>
                <button type="button" className="choice" aria-pressed={choice.name === vm.chosen} onClick={() => vm.choose(choice.name)}>{choice.text}</button>
              </li>
            ))}
          </ul>
          <h5 id="trial-request">{label('ui.operations.try.request')}</h5>
          <pre className="request" aria-labelledby="trial-request">{vm.request}</pre>
          <button type="button" className="primary" disabled={vm.sending} onClick={vm.send}>
            {label(vm.sending ? 'ui.operations.try.sending' : 'ui.operations.try.send')}
          </button>
        </>
      )}
      <div className="outcome" role="status">
        {vm.answer ? (
          <>
            <h5 className="status">{vm.answer.status}</h5>
            {vm.answer.body ? <pre className="answer">{vm.answer.body}</pre> : null}
          </>
        ) : null}
        {vm.unreachable ? <p className="unreachable">{vm.unreachable}</p> : null}
        {vm.refusal ? <p className="refusal">{vm.refusal}</p> : null}
      </div>
    </section>
  );
};
