import { describe, expect, it } from 'vitest';
import { aliases, candidatesText, collectorConfiguration, harReport, lacksBody, receptionReport, receptionStatus, unreadCallsText } from './sources';
import { labelOf } from '../../shared/kernel/labels';

const labels = {
  'ui.sources.receiving': 'Receiving',
  'ui.sources.waiting': 'Waiting for traffic',
  'ui.sources.switchedOff': 'Reception switched off',
  'ui.sources.report.exchanges': '{0} exchanges',
  'ui.sources.report.ignored': '{0} spans ignored',
  'ui.sources.report.incomplete': '{0} incomplete',
  'ui.sources.report.retention': 'kept {0} days',
  'ui.sources.candidates.one': '{0} candidates on {1} operation',
  'ui.sources.candidates.none': 'No candidate',
  'ui.sources.unread.one': '{0} call {1}',
  'ui.sources.unread.many': '{0} calls {1}',
  'ui.sources.unread.reason.batch': 'in a batch',
  'ui.sources.candidates.many': '{0} candidates on {1} operations',
  'ui.sources.candidates.leftOut': '{0} calls left out: a contract keeps at most 100 classes',
  'ui.sources.candidates.sameArguments': '{0} calls left out: same arguments',
  'ui.sources.har.report': '{0} exchanges added · {1} requests ignored · {2} incomplete'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
const listener = {
  receiving: true, switchedOff: false, exchanges: 12, ignoredSpans: 30, incomplete: 1, retentionDays: 7,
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

  it('says how many calls have the arguments of another example (E2.3)', () => {
    expect(candidatesText(label, { candidates: 2, operations: 1, leftOut: 0, sameArguments: 3 }))
      .toBe('2 candidates on 1 operation · 3 calls left out: same arguments');
    expect(candidatesText(label, { candidates: 100, operations: 2, leftOut: 7, sameArguments: 3 }))
      .toBe('100 candidates on 2 operations · 7 calls left out: a contract keeps at most 100 classes · 3 calls left out: same arguments');
  });

  it('says that an API has no candidate, without counting its operations', () => {
    expect(candidatesText(label, { candidates: 0, operations: 0 })).toBe('No candidate');
  });

  it('says how many calls were not read and why', () => {
    expect(unreadCallsText(label, { reason: 'batch', calls: 200 })).toBe('200 calls in a batch');
    expect(unreadCallsText(label, { reason: 'batch', calls: 1 })).toBe('1 call in a batch');
  });

  it('tells a body the service left out from the other reasons', () => {
    expect(lacksBody([{ reason: 'batch', calls: 2 }, { reason: 'no-request-body', calls: 1 }])).toBe(true);
    expect(lacksBody([{ reason: 'no-response-body', calls: 1 }])).toBe(true);
    expect(lacksBody([{ reason: 'outside-schema', calls: 1 }])).toBe(false);
  });

  it('writes the report of a HAR import (E2.17)', () => {
    expect(harReport(label, { exchanges: 18, ignored: 6, incomplete: 0 }))
      .toBe('18 exchanges added · 6 requests ignored · 0 incomplete');
  });
});
