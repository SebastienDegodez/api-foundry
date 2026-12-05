import { describe, expect, it } from 'vitest';
import { HAR, aliases, candidatesText, collectorConfiguration, harReport, importHar, receptionReport, receptionStatus }
  from './sources.js';
import { labelOf } from './labels.js';

const labels = {
  'ui.sources.receiving': 'Receiving',
  'ui.sources.waiting': 'Waiting for traffic',
  'ui.sources.switchedOff': 'Reception switched off',
  'ui.sources.report.exchanges': '{0} exchanges',
  'ui.sources.report.ignored': '{0} spans ignored',
  'ui.sources.report.incomplete': '{0} incomplete',
  'ui.sources.report.retention': 'kept {0} days',
  'ui.sources.candidates.one': '{0} candidates on {1} operation',
  'ui.sources.candidates.many': '{0} candidates on {1} operations',
  'ui.sources.candidates.leftOut': '{0} calls left out: a contract keeps at most 100 classes',
  'ui.sources.har.report': '{0} exchanges added · {1} requests ignored · {2} incomplete'
};
const label = (key, ...parameters) => labelOf(labels, key, ...parameters);
const listener = {
  receiving: true, exchanges: 12, ignoredSpans: 30, incomplete: 1, retentionDays: 7,
  requestBodyAttributes: ['http.request.body.content'],
  responseBodyAttributes: ['http.response.body.content', 'response_body']
};

describe('the Sources screen', () => {
  it('says whether the listener received traffic', () => {
    expect(receptionStatus(label, listener)).toEqual({ kind: 'receiving', text: 'Receiving' });
    expect(receptionStatus(label, { ...listener, receiving: false }))
      .toEqual({ kind: 'waiting', text: 'Waiting for traffic' });
    expect(receptionStatus(label, null).kind).toBe('waiting');
  });

  it('says when the team switched its reception off, received traffic or not', () => {
    expect(receptionStatus(label, { ...listener, switchedOff: true }))
      .toEqual({ kind: 'off', text: 'Reception switched off' });
    expect(receptionStatus(label, { ...listener, receiving: false, switchedOff: true }).kind).toBe('off');
  });

  it('writes the reception report', () => {
    expect(receptionReport(label, listener)).toBe('12 exchanges · 30 spans ignored · 1 incomplete · kept 7 days');
  });

  it('lists the aliases after the OpenTelemetry body attributes', () => {
    expect(aliases(listener)).toEqual(['response_body']);
  });

  it('gives the Collector its export with the token read from its environment', () => {
    const configuration = collectorConfiguration('https://foundry.preprod.local:4318');
    expect(configuration).toContain('    endpoint: https://foundry.preprod.local:4318');
    expect(configuration).toContain('x-foundry-token: ${env:FOUNDRY_TOKEN}');
    expect(configuration).toContain('- key: http.request.header.authorization');
    expect(configuration).toContain('  batch:\n    send_batch_size: 2048\n    send_batch_max_size: 2048');
    expect(configuration).toContain('service:\n  pipelines:\n    traces:\n      receivers: [otlp]\n'
      + '      processors: [attributes/mask, batch]\n      exporters: [otlphttp/foundry]');
  });

  it('counts the candidates of an API', () => {
    expect(candidatesText(label, { candidates: 12, operations: 1 })).toBe('12 candidates on 1 operation');
    expect(candidatesText(label, { candidates: 3, operations: 2 })).toBe('3 candidates on 2 operations');
  });

  it('says how many calls the cap of classes left out (E2.16)', () => {
    expect(candidatesText(label, { candidates: 100, operations: 2, leftOut: 7 }))
      .toBe('100 candidates on 2 operations · 7 calls left out: a contract keeps at most 100 classes');
  });

  it('posts a HAR file as it is and writes its import report (E2.17)', async () => {
    const calls = [];
    const api = { ask: async (path, options) => { calls.push([path, options]); return { exchanges: 18 }; } };
    const file = new Blob(['{"log":{"entries":[]}}']);

    expect(await importHar(api, file)).toEqual({ exchanges: 18 });
    expect(calls).toEqual([[HAR, { method: 'POST', headers: { 'Content-Type': 'application/octet-stream' },
      body: file }]]);
    expect(HAR).toBe('/api/traffic/har');
    expect(harReport(label, { exchanges: 18, ignored: 6, incomplete: 0 }))
      .toBe('18 exchanges added · 6 requests ignored · 0 incomplete');
  });
});
