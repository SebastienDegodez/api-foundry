import { describe, expect, it } from 'vitest';
import { aGraphQlExample, aGraphQlField, aGraphQlOperation, someGraphQlOperations } from '../../testing/fakeFoundryApi';
import { graphQlOperationsView, graphQlOperationView } from './graphQl';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const page = aGraphQlOperation();
const detail = page.detail!;

describe('graphQlOperationsView', () => {
  it('puts the queries and the modifications in two groups, each with its description, and names the subscriptions apart', () => {
    expect(graphQlOperationsView(label, someGraphQlOperations())).toEqual({
      note: null,
      groups: [
        { key: 'queries', title: 'ui.graphql.queries', lines: [{ operation: 'QUERY film', name: 'film', description: 'Un film, par son identifiant', deprecated: false }] },
        { key: 'mutations', title: 'ui.graphql.mutations', lines: [{ operation: 'MUTATION addReview', name: 'addReview', description: null, deprecated: true }] }
      ],
      subscriptions: ['reviewAdded']
    });
  });

  it('leaves out a group without operation, and says a schema Foundry could not read', () => {
    const view = graphQlOperationsView(label, someGraphQlOperations({ reading: 'unreadable', operations: [{ operation: 'QUERY film', description: null, deprecated: false }], subscriptions: [] }));
    expect([view.note, view.groups.map(group => group.key), view.subscriptions]).toEqual(['ui.graphql.reading.unreadable', ['queries'], []]);
  });
});

describe('graphQlOperationView', () => {
  it('shows what is sent, what is received and the three texts of the call', () => {
    const view = graphQlOperationView(label, page);
    expect(view).toMatchObject({ note: null, description: 'Un film, par son identifiant', deprecated: null, result: { type: 'Film', facts: ['ui.graphql.nullable'] }, callNote: 'ui.graphql.call.text' });
    expect(view.sent).toEqual({ rows: [{ name: 'id', type: 'String', rule: 'ui.graphql.nullable', meaning: { deprecated: null, description: null, values: [] } }], leftOut: null });
    expect(view.types.choices.map(type => [type.key, type.description, type.fields.rows.map(row => [row.name, row.rule])])).toEqual([['Film', 'Un film de cinéma', [['title', 'ui.graphql.required']]]]);
    expect(view.call.map(text => [text.key, text.title, text.copy])).toEqual([
      ['query', 'ui.graphql.call.query', 'ui.graphql.call.copy.query'], ['variables', 'ui.graphql.call.variables', 'ui.graphql.call.copy.variables'],
      ['curl', 'ui.graphql.call.curl', 'ui.graphql.call.copy.curl']
    ]);
  });

  it('says of a field its default value, the values it takes, the types it stands for, its arguments, and why it is deprecated', () => {
    const fields = [
      aGraphQlField('kind', 'Kind', { deprecation: 'lisez genre', values: [{ value: 'FILM', description: null, deprecated: false }, { value: 'SERIES', description: null, deprecated: true }] }),
      aGraphQlField('old', 'Int', { deprecation: '' }),
      aGraphQlField('reviews', '[Review!]!', { description: 'Les avis', arguments: ['first: Int = 5', 'after: ID'] }),
      aGraphQlField('node', 'Node', { default: '10', oneOf: ['Film', 'Director'] })
    ];
    const view = graphQlOperationView(label, { ...page, detail: { ...detail, arguments: { shown: fields, leftOut: 3 } } });
    expect(view.sent.leftOut).toBe('ui.graphql.leftOut 3');
    expect(view.sent.rows.map(row => row.meaning)).toEqual([
      { deprecated: 'ui.operations.meaning.deprecated', description: null, values: ['ui.graphql.deprecation.reason lisez genre', 'ui.graphql.values FILM, ui.graphql.value.deprecated SERIES'] },
      { deprecated: 'ui.operations.meaning.deprecated', description: null, values: [] },
      { deprecated: null, description: 'Les avis', values: ['ui.graphql.arguments first: Int = 5, after: ID'] },
      { deprecated: null, description: null, values: ['ui.operations.meaning.default 10', 'ui.graphql.oneOf Film, Director'] }
    ]);
  });

  it('says the meaning of a type of value, and of each value the schema describes, on its own line', () => {
    const values = [{ value: 'FILM', description: 'Un long métrage', deprecated: false }, { value: 'SERIES', description: null, deprecated: false }, { value: 'SHORT', description: 'Un court', deprecated: true }];
    const kinds = aGraphQlField('kinds', '[Kind!]!', { typeDescription: 'Le genre du film', values });
    const result = aGraphQlField('film', 'Date', { typeDescription: 'Une date' });
    const view = graphQlOperationView(label, { ...page, detail: { ...detail, result, arguments: { shown: [kinds], leftOut: 0 } } });
    expect(view.sent.rows[0]?.meaning.values).toEqual([
      'ui.graphql.meaning Kind Le genre du film', 'ui.graphql.values FILM, SERIES, ui.graphql.value.deprecated SHORT', 'ui.graphql.meaning FILM Un long métrage\nui.graphql.meaning SHORT Un court'
    ]);
    expect(view.result.facts).toEqual(['ui.graphql.nullable', 'ui.graphql.meaning Date Une date']);
  });

  it.each([['', 'ui.operations.meaning.deprecated'], ['lisez allFilms', 'ui.graphql.deprecation.reason lisez allFilms']])('says an operation deprecated for « %s »', (deprecation, said) => {
    const result = aGraphQlField('film', '[Film!]!', { deprecation, oneOf: ['Film'] });
    const view = graphQlOperationView(label, { ...page, detail: { ...detail, result } });
    expect([view.deprecated, view.result.facts]).toEqual([said, ['ui.graphql.required', 'ui.graphql.oneOf Film']]);
  });

  it('gives no command without the address of Microcks, and says why no call is given', () => {
    const texts = (call: typeof detail.call) => graphQlOperationView(label, { ...page, detail: { ...detail, call } });
    expect(texts({ query: 'q', variables: '{}', curl: null }).call.map(text => text.key)).toEqual(['query', 'variables']);
    expect([texts(null).call, texts(null).callNote]).toEqual([[], 'ui.graphql.call.none']);
  });

  it.each(['awaited', 'unreadable', 'undescribed', 'tooLarge'] as const)('says an operation %s, without any field', reading => {
    const view = graphQlOperationView(label, { ...page, reading, detail: null });
    expect([view.note, view.sent.rows, view.types.choices, view.call, view.mock]).toEqual([`ui.graphql.reading.${reading}`, [], [], [], null]);
  });

  it('gives the examples of the mock, with the schema or without it, and the note of the call follows them', () => {
    const mock = { dispatch: 'arguments' as const, examples: [aGraphQlExample()], leftOut: 0 };
    const read = graphQlOperationView(label, { ...page, mock });
    expect([read.mock?.examples.length, read.callNote]).toEqual([1, 'ui.graphql.call.ofExamples']);
    expect(graphQlOperationView(label, { ...page, reading: 'unreadable', detail: null, mock }).mock?.examples).toHaveLength(1);
    expect(graphQlOperationView(label, page).mock?.notes).toEqual(['ui.graphql.examples.awaited']);
  });
});
