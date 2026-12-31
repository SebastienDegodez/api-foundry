// The mock of an operation of a GraphQL API as the person reads it (FR-104, FR-105): the examples Microcks holds, each with its call to copy,
// whether a person reviewed it in Foundry, and what the mock answers to this very call; how the mock chooses, and that it has nothing to
// answer without example. A call the mock does not answer with its example is read, never given as a command.
import type { GraphQlExample, GraphQlMock } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { indentedJson } from './jsonScalars';

// A text with its own button; its key names it on the page.
export type CopiedText = { key: string; title: string; copy: string; text: string };
export type GraphQlExampleView = {
  key: string;
  name: string;
  reviewed: boolean;
  // « relu », or « pas relu dans Foundry ».
  standing: string;
  // What the mock answers to its call, and false when it is surely not this example.
  answer: string;
  answered: boolean;
  // Its query, its variables, its response and its command, in this order, those it has.
  texts: CopiedText[];
  microcksUrl: string | null;
};
export type GraphQlMockView = {
  examples: GraphQlExampleView[];
  // How the mock chooses its answer; that it has nothing to answer, or that the next pass tells it, when there is no example.
  notes: string[];
  leftOut: string | null;
};

const LEFT_OUT = 'ui.channels.examples.leftOut';

const leftOutText = (label: Label, count: number) => (count > 1 ? label(`${LEFT_OUT}.many`, count) : label(`${LEFT_OUT}.one`));

function exampleView(label: Label, example: GraphQlExample, index: number): GraphQlExampleView {
  const text = (name: string, written: string | null): CopiedText[] => (
    written ? [{ key: `example-${name}`, title: label(`ui.graphql.examples.${name}`), copy: label(`ui.graphql.examples.copy.${name}`), text: written }] : []
  );
  return {
    key: String(index),
    name: example.name,
    reviewed: example.reviewed,
    standing: label(example.reviewed ? 'ui.channels.examples.reviewed' : 'ui.channels.examples.notReviewed'),
    answer: label(`ui.graphql.answered.${example.answered}`, ...(example.given === null ? [] : [example.given])),
    answered: example.answered !== 'another' && example.answered !== 'nothing',
    texts: [
      ...text('query', example.query), ...text('variables', example.variables && indentedJson(example.variables)),
      ...text('response', indentedJson(example.response)), ...text('curl', example.curl)
    ],
    microcksUrl: example.microcksUrl
  };
}

export function graphQlMockView(label: Label, mock: GraphQlMock | null): GraphQlMockView {
  if (!mock) {
    return { examples: [], notes: [label('ui.graphql.examples.awaited')], leftOut: null };
  }
  const { dispatch, examples, leftOut } = mock;
  return {
    examples: examples.map((example, index) => exampleView(label, example, index)),
    notes: examples.length + leftOut === 0 ? [label('ui.graphql.examples.none')] : [label(`ui.graphql.mock.${dispatch}`), label('ui.graphql.mock.fields')],
    leftOut: leftOut > 0 ? leftOutText(label, leftOut) : null
  };
}

// What stands above the call written from the schema: its values are examples to replace, by those of an example when the mock knows no other.
export const callNoteKey = (mock: GraphQlMock | null) => (
  mock?.dispatch === 'arguments' && mock.examples.length > 0 ? 'ui.graphql.call.ofExamples' : 'ui.graphql.call.text'
);
