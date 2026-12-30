import { MockExamples } from '../MockExamples/MockExamples';
import type { GraphQlOperationViewModel } from '../useGraphQlOperationViewModel/useGraphQlOperationViewModel';

export type GraphQlExamplesProps = { vm: Pick<GraphQlOperationViewModel, 'label' | 'operation' | 'example' | 'chooseExample' | 'copy' | 'copied'> };

// The examples the mock of an operation of a GraphQL API answers with, each with its query, its variables, its response and its command.
export const GraphQlExamples = ({ vm }: GraphQlExamplesProps) => {
  const { label, operation, example, chooseExample, copy, copied } = vm;
  return operation?.mock ? <MockExamples label={label} protocol="graphql" mock={operation.mock} example={example} chooseExample={chooseExample} copy={copy} copied={copied} /> : null;
};
