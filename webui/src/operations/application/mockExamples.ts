// The examples the mock of an operation answers with, as a page shows them (FR-104, FR-105), whatever the protocol: each with its texts to copy,
// whether a person reviewed it in Foundry, and what the mock answers to its very call; how the mock chooses, and how many are not shown.
import type { Label } from '../../shared/kernel/labels';
import type { CopiedText } from './copiedText';

export type MockExampleView = {
  key: string;
  name: string;
  reviewed: boolean;
  // « relu », or « pas relu dans Foundry ».
  standing: string;
  // What the mock answers to its call, and false when it is surely not this example.
  answer: string;
  answered: boolean;
  // Its texts in their order, those it has.
  texts: CopiedText[];
  microcksUrl: string | null;
};
export type MockExamplesView = {
  examples: MockExampleView[];
  // How the mock chooses its answer; that it has nothing to answer, or that the next pass tells it, when there is no example.
  notes: string[];
  leftOut: string | null;
};

const LEFT_OUT = 'ui.channels.examples.leftOut';

// « 1 autre exemple n'est pas montré »; none when all are.
export function leftOutText(label: Label, count: number): string | null {
  if (count === 0) {
    return null;
  }
  return count > 1 ? label(`${LEFT_OUT}.many`, count) : label(`${LEFT_OUT}.one`);
}

export const standingText = (label: Label, reviewed: boolean) => label(reviewed ? 'ui.channels.examples.reviewed' : 'ui.channels.examples.notReviewed');

// The example the person chose, the first one until then; none without example.
export const shownExample = (view: MockExamplesView | null | undefined, chosen: string | null): MockExampleView | null => (
  view?.examples.find(example => example.key === chosen) ?? view?.examples[0] ?? null
);
