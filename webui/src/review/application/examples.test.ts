import { describe, expect, it } from 'vitest';
import { editedSummary, exampleOf, exampleSummaries, exampleSummary, segments } from './examples';

const files = [{
  path: 'examples/api-pastry-2.0.examples.yaml',
  content: [
    'apiVersion: mocks.microcks.io/v1alpha1',
    'kind: APIExamples',
    'operations:',
    '  PATCH /pastry/{name}:',
    '    boundary.values price 0.01:',
    '      request:',
    '        body:',
    '          price: 0.10',
    '      response:',
    '        status: "200"'
  ].join('\n')
}];

describe('the preview of an example', () => {
  it('shows the request and response of the item from the file that holds it', () => {
    const example = JSON.parse(exampleOf(files, { operation: 'PATCH /pastry/{name}', itemName: 'boundary.values price 0.01' }) ?? '');
    expect(example).toEqual({ request: { body: { price: 0.1 } }, response: { status: '200' } });
  });

  it('finds the example of a GraphQL operation under the name of its field, one of a REST verb QUERY under its key', () => {
    const files = [{ content: [
      'operations:',
      '  film:',
      '    nominal:',
      '      request: {body: {query: "query film($id: ID!) { film(id: $id) { id } }", variables: {id: F-1}}}',
      '      response: {status: "200", mediaType: application/json, body: {data: {film: {id: F-1}}}}',
      '  QUERY /films:',
      '    nominal:',
      '      response: {status: "204"}'
    ].join('\n') }];
    const item = { operation: 'QUERY film', itemName: 'nominal' };
    expect(exampleSummary(files, item)).toMatchObject({ call: 'QUERY film', status: '200', responseBody: expect.stringContaining('"F-1"') });
    expect(exampleSummaries(files, [{ ...item, operation: 'QUERY /films' }]).get('QUERY /films nominal')?.status).toBe('204');
    expect(exampleOf(files, { ...item, operation: 'MUTATION film' })).toContain('"F-1"');
    expect(editedSummary(files, item, { 'request.body.variables.id': 'F-2' })?.requestBody).toContain('"id": "F-2"');
  });

  it('sums up a message of an events API: its headers, then its content, no call nor answer', () => {
    const message = [{ content: [
      'operations:',
      '  SUBSCRIBE orders/created:',
      '    OrderCreated nominal:',
      '      eventMessage:',
      '        headers:',
      '          correlationId: c-1',
      '          attempt: 2',
      '        payload:',
      '          amount: 0.10',
      '    without headers:',
      '      eventMessage:',
      '        payload: "42"',
      '    empty:',
      '      eventMessage:',
      '        headers: {}'
    ].join('\n') }];
    const item = { operation: 'SUBSCRIBE orders/created', itemName: 'OrderCreated nominal' };
    expect(exampleSummary(message, item)).toEqual({
      call: 'SUBSCRIBE orders/created', requestBody: 'correlationId: c-1\nattempt: 2', answer: null, status: '',
      responseBody: '{\n  "amount": 0.10\n}', full: expect.stringContaining('"eventMessage"')
    });
    expect(editedSummary(message, item, { 'eventMessage.payload.amount': '250' })?.responseBody).toBe('{\n  "amount": 250\n}');
    expect(exampleSummary(message, { ...item, itemName: 'without headers' })).toMatchObject({ requestBody: null, responseBody: '"42"' });
    expect(exampleSummary(message, { ...item, itemName: 'empty' })).toMatchObject({ requestBody: null, responseBody: null });
  });

  it('keeps the digits of a number as the file holds them', () => {
    const example = exampleOf(files, { operation: 'PATCH /pastry/{name}', itemName: 'boundary.values price 0.01' });
    expect(example).toContain('"price": 0.10');
    expect(example).toContain('"status": "200"');
  });

  it('writes lists, empty members and every kind of scalar as JSON', () => {
    const content = [
      'operations:',
      '  GET /pastry:',
      '    nominal:',
      '      response:',
      '        body:',
      '          - name: Eclair',
      '            available: true',
      '            size: ~',
      '            tags: []',
      '            extras: {}',
      '            price: 1e3'
    ].join('\n');
    const example = exampleOf([{ path: 'x', content }], { operation: 'GET /pastry', itemName: 'nominal' });
    expect(JSON.parse(example ?? '')).toEqual({
      response: { body: [{ name: 'Eclair', available: true, size: null, tags: [], extras: {}, price: 1000 }] }
    });
    expect(example).toContain('"price": 1e3');
  });

  it('shows nothing for an item no file holds, or a file that is not YAML', () => {
    expect(exampleOf(files, { operation: 'GET /pastry', itemName: 'nominal' })).toBeNull();
    expect(exampleOf([{ path: 'x', content: ': : [' }], { operation: 'GET /pastry', itemName: 'nominal' })).toBeNull();
  });
});

describe('the summary of an example', () => {
  const content = [
    'operations:',
    '  PATCH /pastry/{name}:',
    '    boundary.values price 0.01:',
    '      request:',
    '        parameters:',
    '          name: Paris Brest',
    '        body:',
    '          price: 0.10',
    '      response:',
    '        status: "200"',
    '        mediaType: application/json',
    '        body:',
    '          price: 0.01',
    '  GET /pastry/{name}:',
    '    unknown:',
    '      response:',
    '        status: "404"'
  ].join('\n');

  it('shows the call with its parameters in place, its body, then the answer and its body', () => {
    const summary = exampleSummary([{ path: 'x', content }],
      { operation: 'PATCH /pastry/{name}', itemName: 'boundary.values price 0.01' });
    expect(summary?.call).toBe('PATCH /pastry/Paris%20Brest');
    expect(summary?.requestBody).toContain('"price": 0.10');
    expect(summary?.answer).toBe('→ 200 application/json');
    expect(summary?.status).toBe('200');
    expect(summary?.responseBody).toContain('"price": 0.01');
    expect(JSON.parse(summary?.full ?? '').request.parameters.name).toBe('Paris Brest');
  });

  it('keeps a parameter it does not know and leaves out what the example lacks', () => {
    const summary = exampleSummary([{ path: 'x', content }], { operation: 'GET /pastry/{name}', itemName: 'unknown' });
    expect(summary?.call).toBe('GET /pastry/{name}');
    expect(summary?.requestBody).toBeNull();
    expect(summary?.answer).toBe('→ 404');
    expect(summary?.responseBody).toBeNull();
    expect(exampleSummary([{ path: 'x', content }], { operation: 'GET /pastry', itemName: 'nominal' })).toBeNull();
  });
});

describe('the summaries of a proposal', () => {
  it('sums up every item from the file that holds it, and none for an item no file holds', () => {
    const summaries = exampleSummaries(files, [
      { operation: 'PATCH /pastry/{name}', itemName: 'boundary.values price 0.01' },
      { operation: 'GET /pastry', itemName: 'nominal' }
    ]);
    expect(summaries.get('PATCH /pastry/{name} boundary.values price 0.01')?.status).toBe('200');
    expect(summaries.get('GET /pastry nominal')).toBeNull();
  });
});

describe('the preview of an example being edited', () => {
  const item = { operation: 'PATCH /pastry/{name}', itemName: 'boundary.values price 0.01' };

  it('shows the values typed in place of the ones the file holds, digits kept', () => {
    const edited = editedSummary(files, item, { 'request.body.price': '0.20', 'request.body.size': 'XL' });
    expect(edited?.requestBody).toContain('"price": 0.20');
    expect(edited?.requestBody).toContain('"size": "XL"');
    expect(edited?.answer).toBe('→ 200');
  });

  it('leaves out an emptied value and reads a JSON object as an object', () => {
    const edited = editedSummary(files, item, { 'request.body.price': '', 'request.body.customer': '{"email": "a@b.c"}' });
    expect(JSON.parse(edited?.requestBody ?? '')).toEqual({ customer: { email: 'a@b.c' } });
  });

  it('names the parts of a path, indexes as numbers', () => {
    expect(segments('response.body[0].tags[2]')).toEqual(['response', 'body', 0, 'tags', 2]);
  });

  it('shows nothing for an example no file holds', () => {
    expect(editedSummary(files, { operation: 'GET /x', itemName: 'y' }, {})).toBeNull();
  });
});
