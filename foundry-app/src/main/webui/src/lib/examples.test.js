import { describe, expect, it } from 'vitest';
import { exampleOf, exampleSummaries, exampleSummary } from './examples.js';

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
    const example = JSON.parse(exampleOf(files, { operation: 'PATCH /pastry/{name}', itemName: 'boundary.values price 0.01' }));
    expect(example).toEqual({ request: { body: { price: 0.1 } }, response: { status: '200' } });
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
    expect(JSON.parse(example)).toEqual({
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
    expect(summary.call).toBe('PATCH /pastry/Paris%20Brest');
    expect(summary.requestBody).toContain('"price": 0.10');
    expect(summary.answer).toBe('→ 200 application/json');
    expect(summary.status).toBe('200');
    expect(summary.responseBody).toContain('"price": 0.01');
    expect(JSON.parse(summary.full).request.parameters.name).toBe('Paris Brest');
  });

  it('keeps a parameter it does not know and leaves out what the example lacks', () => {
    const summary = exampleSummary([{ path: 'x', content }], { operation: 'GET /pastry/{name}', itemName: 'unknown' });
    expect(summary.call).toBe('GET /pastry/{name}');
    expect(summary.requestBody).toBeNull();
    expect(summary.answer).toBe('→ 404');
    expect(summary.responseBody).toBeNull();
    expect(exampleSummary([{ path: 'x', content }], { operation: 'GET /pastry', itemName: 'nominal' })).toBeNull();
  });
});

describe('the summaries of a proposal', () => {
  it('sums up every item from the file that holds it, and none for an item no file holds', () => {
    const summaries = exampleSummaries(files, [
      { operation: 'PATCH /pastry/{name}', itemName: 'boundary.values price 0.01' },
      { operation: 'GET /pastry', itemName: 'nominal' }
    ]);
    expect(summaries.get('PATCH /pastry/{name} boundary.values price 0.01').status).toBe('200');
    expect(summaries.get('GET /pastry nominal')).toBeNull();
  });
});
