import { describe, expect, it } from 'vitest';
import { aGraphQlExample } from '../../testing/fakeFoundryApi';
import { callNoteKey, graphQlMockView } from './graphQlMock';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');

describe('graphQlMockView', () => {
  it('gives the texts of an example, each to copy, the JSON indented', () => {
    const view = graphQlMockView(label, { dispatch: 'arguments', examples: [aGraphQlExample({ microcksUrl: 'https://microcks' })], leftOut: 0 });
    expect(view).toMatchObject({ notes: ['ui.graphql.mock.arguments', 'ui.graphql.mock.fields'], leftOut: null });
    const [example] = view.examples;
    expect(example).toMatchObject({ key: '0', name: 'un film', reviewed: false, standing: 'ui.channels.examples.notReviewed', answer: 'ui.graphql.answered.itself', answered: true, microcksUrl: 'https://microcks' });
    expect(example!.texts.map(text => [text.key, text.title, text.copy])).toEqual(['query', 'variables', 'response', 'curl'].map(
      name => [`example-${name}`, `ui.graphql.examples.${name}`, `ui.graphql.examples.copy.${name}`]
    ));
    expect(example!.texts[1]!.text).toBe('{\n  "id": "a"\n}');
    expect(example!.texts[2]!.text).toContain('\n      "title": "Un nouvel espoir"');
  });

  it.each([
    ['another', 'le premier', 'ui.graphql.answered.another le premier', false],
    ['nothing', null, 'ui.graphql.answered.nothing', false],
    ['untold', null, 'ui.graphql.answered.untold', true]
  ] as const)('says of a call that the mock answers %s, without a command it does not have', (answered, given, said, sure) => {
    const example = aGraphQlExample({ answered, given, curl: null, variables: null, reviewed: true });
    const [view] = graphQlMockView(label, { dispatch: 'first', examples: [example], leftOut: 0 }).examples;
    expect([view!.answer, view!.answered, view!.standing]).toEqual([said, sure, 'ui.channels.examples.reviewed']);
    expect(view!.texts.map(text => text.key)).toEqual(['example-query', 'example-response']);
  });

  it('keeps apart two examples of the same name, and counts those not shown', () => {
    const view = graphQlMockView(label, { dispatch: 'rule', examples: [aGraphQlExample(), aGraphQlExample()], leftOut: 1 });
    expect([view.examples.map(example => example.key), view.notes[0], view.leftOut]).toEqual([['0', '1'], 'ui.graphql.mock.rule', 'ui.channels.examples.leftOut.one']);
  });

  it('says that the mock has nothing to answer, but not of examples it does not show', () => {
    const notes = (leftOut: number) => graphQlMockView(label, { dispatch: 'first', examples: [], leftOut });
    expect(notes(0)).toEqual({ examples: [], notes: ['ui.graphql.examples.none'], leftOut: null });
    expect(notes(2)).toEqual({ examples: [], notes: ['ui.graphql.mock.first', 'ui.graphql.mock.fields'], leftOut: 'ui.channels.examples.leftOut.many 2' });
  });

  it('says that the next pass reads the examples of a catalogue kept before', () => {
    expect(graphQlMockView(label, null)).toEqual({ examples: [], notes: ['ui.graphql.examples.awaited'], leftOut: null });
  });
});

describe('callNoteKey', () => {
  it('sends the person to the values of the examples when the mock knows no other', () => {
    const examples = [aGraphQlExample()];
    expect(callNoteKey({ dispatch: 'arguments', examples, leftOut: 0 })).toBe('ui.graphql.call.ofExamples');
    expect([callNoteKey(null), callNoteKey({ dispatch: 'arguments', examples: [], leftOut: 0 }), callNoteKey({ dispatch: 'first', examples, leftOut: 0 })])
      .toEqual(Array(3).fill('ui.graphql.call.text'));
  });
});
