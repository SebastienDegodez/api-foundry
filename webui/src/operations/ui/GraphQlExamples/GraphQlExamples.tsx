import { CallText } from '../CallText/CallText';
import { ChoiceChips } from '../ChoiceChips/ChoiceChips';
import type { GraphQlOperationViewModel } from '../useGraphQlOperationViewModel/useGraphQlOperationViewModel';
import './GraphQlExamples.css';

export type GraphQlExamplesProps = { vm: Pick<GraphQlOperationViewModel, 'label' | 'operation' | 'example' | 'chooseExample' | 'copy' | 'copied'> };

// The examples the mock of an operation of a GraphQL API answers with: how it chooses, the choice between them, whether a person reviewed
// the one chosen, what the mock answers to its call, then its query, its variables, its response and its command, each with its button.
export const GraphQlExamples = ({ vm }: GraphQlExamplesProps) => {
  const { label, operation, example, copied } = vm;
  if (!operation?.mock) {
    return null;
  }
  const { examples, notes, leftOut } = operation.mock;
  return (
    <section className="card graphql-examples" aria-labelledby="graphql-examples">
      <h4 id="graphql-examples">{label('ui.graphql.examples')}</h4>
      <p className="notes">{notes.join(' ')}</p>
      {examples.length > 1 ? (
        <ChoiceChips group="graphql-example" legend={label('ui.graphql.examples.choose')} choices={examples} chosen={example?.key} choose={vm.chooseExample} />
      ) : null}
      {example ? (
        <>
          <p className="example-name">
            <strong>{example.name}</strong>
            <span className={example.reviewed ? 'standing reviewed' : 'standing'}>{example.standing}</span>
            {example.microcksUrl ? <a className="secondary small" href={example.microcksUrl} target="_blank" rel="noopener noreferrer">{label('ui.graphql.examples.openInMicrocks')}</a> : null}
          </p>
          <p className={example.answered ? 'answer' : 'answer unanswered'}>{example.answer}</p>
          {example.texts.map(text => (
            <CallText key={text.key} text={text} copied={copied === text.key ? label('ui.graphql.call.copied') : ''} copy={vm.copy} />
          ))}
        </>
      ) : null}
      {leftOut ? <p className="left-out">{leftOut}</p> : null}
    </section>
  );
};
