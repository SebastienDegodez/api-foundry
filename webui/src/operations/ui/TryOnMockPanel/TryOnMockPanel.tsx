// The trial of an operation on the mock of its API (EP-001-S08, FR-104, FR-105), in the main column of its page under its
// examples: its one target, the address of the mock, as text and never a field; the examples a person reviewed that
// pre-fill it, one chosen; the request of that example, read only; « Essayer »; then the answer of the mock as it is (its
// status, its media type and its body), or « mock injoignable » and nothing else. No field to type in. Every expression is
// a row of the ViewModel.
import type { TryOnMockViewModel } from '../useTryOnMockViewModel/useTryOnMockViewModel';

export type TryOnMockPanelProps = { viewModel: TryOnMockViewModel };

export const TryOnMockPanel = ({ viewModel: vm }: TryOnMockPanelProps) => {
  const { label } = vm;
  return (
    <section className="trial card" aria-labelledby="trial-title">
      <h4 id="trial-title">{label('ui.operations.try.title')}</h4>
      <p className="target">
        <span className="what">{label('ui.operations.try.target')}</span>
        <code>{vm.target}</code>
      </p>
      <p className="hint">{label('ui.operations.try.targetHint')}</p>
      {vm.choices.length === 0 ? <p className="none">{label('ui.operations.try.none')}</p> : (
        <>
          <h5 id="trial-examples">{label('ui.operations.try.examples')}</h5>
          <ul className="choices" aria-labelledby="trial-examples">
            {vm.choices.map(choice => (
              <li key={choice.key}>
                <button type="button" className="choice" aria-pressed={choice.chosen} onClick={() => vm.choose(choice.key)}>
                  <code>{choice.name}</code>
                  <span className="kind">{choice.kind}</span>
                </button>
              </li>
            ))}
          </ul>
          <h5 id="trial-request">{label('ui.operations.try.request')}</h5>
          <pre className="request" aria-labelledby="trial-request">{vm.request}</pre>
          <button type="button" className="primary send" disabled={vm.sending} onClick={vm.send}>
            {label(vm.sending ? 'ui.operations.try.sending' : 'ui.operations.try.send')}
          </button>
        </>
      )}
      {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
      {vm.unreachable ? <p className="unreachable" role="status">{vm.unreachable}</p> : null}
      {vm.answer ? (
        <section className="answer" aria-labelledby="trial-answer">
          <h5 id="trial-answer">{label('ui.operations.try.answer')}</h5>
          <p className="line">
            <span className={vm.answer.failed ? 'status failed' : 'status'}>{vm.answer.status}</span>
            {vm.answer.mediaType ? <code className="media">{vm.answer.mediaType}</code> : null}
          </p>
          {vm.answer.body === null ? <p className="empty">{label('ui.operations.try.emptyBody')}</p> : <pre className="body">{vm.answer.body}</pre>}
        </section>
      ) : null}
    </section>
  );
};
