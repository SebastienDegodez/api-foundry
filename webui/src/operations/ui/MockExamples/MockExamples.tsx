import type { CopiedText } from '../../application/copiedText';
import type { MockExamplesView, MockExampleView } from '../../application/mockExamples';
import type { Label } from '../../../shared/kernel/labels';
import { CallText } from '../CallText/CallText';
import { ChoiceChips } from '../ChoiceChips/ChoiceChips';
import './MockExamples.css';

export type MockExamplesProps = {
  label: Label;
  // The protocol whose texts are said: « ui.graphql.examples », « ui.grpc.examples ».
  protocol: 'graphql' | 'grpc';
  mock: MockExamplesView;
  example: MockExampleView | null;
  chooseExample: (key: string) => void;
  copy: (text: CopiedText) => void;
  copied: string | null;
};

// The examples the mock of an operation answers with: how it chooses, the choice between them, whether a person reviewed the one chosen,
// what the mock answers to its call, then its texts and its command, each with its button.
export const MockExamples = ({ label, protocol, mock, example, chooseExample, copy, copied }: MockExamplesProps) => {
  const text = (key: string) => label(`ui.${protocol}.${key}`);
  return (
    <section className="card mock-examples" aria-labelledby={`${protocol}-examples`}>
      <h4 id={`${protocol}-examples`}>{text('examples')}</h4>
      <p className="notes">{mock.notes.join(' ')}</p>
      {mock.examples.length > 1 ? (
        <ChoiceChips group={`${protocol}-example`} legend={text('examples.choose')} choices={mock.examples} chosen={example?.key} choose={chooseExample} />
      ) : null}
      {example ? (
        <>
          <p className="example-name">
            <strong>{example.name}</strong>
            <span className={example.reviewed ? 'standing reviewed' : 'standing'}>{example.standing}</span>
            {example.microcksUrl ? <a className="secondary small" href={example.microcksUrl} target="_blank" rel="noopener noreferrer">{text('examples.openInMicrocks')}</a> : null}
          </p>
          <p className={example.answered ? 'answer' : 'answer unanswered'}>{example.answer}</p>
          {example.texts.map(one => (
            <CallText key={one.key} text={one} copied={copied === one.key ? text('call.copied') : ''} copy={copy} />
          ))}
        </>
      ) : null}
      {mock.leftOut ? <p className="left-out">{mock.leftOut}</p> : null}
    </section>
  );
};
