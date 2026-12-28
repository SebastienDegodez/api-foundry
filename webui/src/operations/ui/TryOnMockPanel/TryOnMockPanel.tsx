// The panel « Essayer sur le mock » of an operation (EP-001-S08, FR-104, FR-105), opened by « Essayer » of the card of the
// mock and shown in the main column under the examples (docs/portal/maquettes/portal-api.png): its one target, the address
// of the mock, as text; the reviewed examples to choose from; the values of its request to change (P1.5), each with
// what the contract expects in its place, « Revenir à l'exemple », and the request as it leaves; « Essayer »; then
// the answer of the mock as it is, its status and its body, or « mock injoignable » and nothing else. No field
// writes another target, a header nor a verb. Every expression is a row of the ViewModel.
import { useRef } from 'react';
import { TrialValueField } from '../TrialValueField/TrialValueField';
import type { TryOnMockViewModel } from '../useTryOnMockViewModel/useTryOnMockViewModel';

export type TryOnMockPanelProps = { viewModel: TryOnMockViewModel };

export const TryOnMockPanel = ({ viewModel: vm }: TryOnMockPanelProps) => {
  const { label } = vm;
  const values = useRef<HTMLHeadingElement>(null);
  // The button leaves with the changes: the focus goes to the title of the values, not to the top of the page.
  const reset = () => {
    vm.reset();
    values.current?.focus();
  };
  return (
    <section className="trial card" aria-labelledby="trial-title">
      <header>
        <h4 id="trial-title">{label('ui.operations.try.title')}</h4>
        <button type="button" className="secondary small" onClick={vm.close}>{label('ui.operations.try.close')}</button>
      </header>
      <p className="target">
        <span className="caption">{label('ui.operations.try.target')}</span>
        <code>{vm.target}</code>
        <span className="note">{label('ui.operations.try.targetNote')}</span>
      </p>
      {vm.choices.length === 0 ? <p className="none">{label('ui.operations.try.none')}</p> : (
        <>
          <h5>{label('ui.operations.try.example')}</h5>
          <ul className="choices">
            {vm.choices.map(choice => (
              <li key={choice.name}>
                <button type="button" className="choice" aria-pressed={choice.name === vm.chosen} onClick={() => vm.choose(choice.name)}>
                  <code>{choice.name}</code> <span className="kind">{choice.kind}</span>
                </button>
              </li>
            ))}
          </ul>
          {vm.values.length > 0 ? (
            <section className="values" aria-labelledby="trial-values">
              <header>
                <h5 id="trial-values" ref={values} tabIndex={-1}>{label('ui.operations.try.values')}</h5>
                {vm.changed ? <button type="button" className="secondary small" onClick={reset}>{label('ui.operations.try.reset')}</button> : null}
              </header>
              <p className="note">{label('ui.operations.try.valuesNote')}</p>
              {vm.values.map(({ place, title, values }) => (
                <fieldset key={`${vm.chosen}-${place}`}>
                  <legend>{title}</legend>
                  {values.map(value => <TrialValueField key={value.id} value={value} onChange={vm.change} />)}
                </fieldset>
              ))}
            </section>
          ) : null}
          <h5>{label('ui.operations.try.request')}</h5>
          <pre className="request">{vm.request}</pre>
          <button type="button" className="primary" disabled={vm.sending} onClick={vm.send}>
            {label(vm.sending ? 'ui.operations.try.sending' : 'ui.operations.try.send')}
          </button>
        </>
      )}
      {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
      {vm.unreachable ? <p className="unreachable" role="status">{label('ui.operations.try.unreachable')}</p> : null}
      {vm.answer ? (
        <section className="answer" aria-labelledby="trial-answer">
          <h5 id="trial-answer">{label('ui.operations.try.answer')}</h5>
          <p className="status"><strong>{vm.answer.status}</strong>{vm.answer.mediaType ? <span className="media">{vm.answer.mediaType}</span> : null}</p>
          <pre className="body">{vm.answer.body}</pre>
        </section>
      ) : null}
    </section>
  );
};
