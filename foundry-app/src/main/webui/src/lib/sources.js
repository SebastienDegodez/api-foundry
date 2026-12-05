// What the Sources screen shows of the traffic listener (PRD §19, Sources,
// zones 3 and 4; E2.1, E2.2, E2.3, E2.7), read from the HTTP resources: the
// page writes what Foundry returns, it never judges traffic itself.

export const TRAFFIC = '/api/traffic';
export const CANDIDATES = `${TRAFFIC}/candidates`;

// Zone 3: « Reception switched off » when the team switched it off (E2.5),
// else « Receiving » once an export arrived within the retention, else
// « Waiting for traffic ».
export function receptionStatus(label, listener) {
  if (listener?.switchedOff) {
    return { kind: 'off', text: label('ui.sources.switchedOff') };
  }
  return listener?.receiving
    ? { kind: 'receiving', text: label('ui.sources.receiving') }
    : { kind: 'waiting', text: label('ui.sources.waiting') };
}

// Zone 3: the reception report, « 12 exchanges · 30 spans ignored · 1
// incomplete · kept 7 days ».
export function receptionReport(label, listener) {
  return [label('ui.sources.report.exchanges', listener.exchanges),
    label('ui.sources.report.ignored', listener.ignoredSpans),
    label('ui.sources.report.incomplete', listener.incomplete),
    label('ui.sources.report.retention', listener.retentionDays)].join(' · ');
}

// Zone 3: the aliases a team configured, after OpenTelemetry's own body
// attributes (E2.2).
export function aliases(listener) {
  const standard = ['http.request.body.content', 'http.response.body.content'];
  return [...listener.requestBodyAttributes, ...listener.responseBodyAttributes]
    .filter(name => !standard.includes(name));
}

// Zone 4: the export a standard Collector needs, its token read from its
// environment, never written in the page (E2.1, E2.7), in batches of at most
// 2 048 spans, well within what one export may hold (§11); masking stays with
// the sender (E2.2), before batching, in the traces pipeline.
export function collectorConfiguration(endpoint) {
  return [
    'exporters:',
    '  otlphttp/foundry:',
    `    endpoint: ${endpoint}`,
    '    headers:',
    '      x-foundry-token: ${env:FOUNDRY_TOKEN}',
    '',
    'processors:',
    '  batch:',
    '    send_batch_size: 2048',
    '    send_batch_max_size: 2048',
    '  attributes/mask:',
    '    actions:',
    '      - key: http.request.header.authorization',
    '        action: delete',
    '',
    'service:',
    '  pipelines:',
    '    traces:',
    '      receivers: [otlp]',
    '      processors: [attributes/mask, batch]',
    '      exporters: [otlphttp/foundry]'
  ].join('\n');
}

// Zone 3: what traffic gave one API, « 12 candidates on 1 operation », and
// the calls left out once the contract had the most classes it keeps (E2.16):
// the cut is said, never silent.
export function candidatesText(label, api) {
  const text = label(api.operations === 1 ? 'ui.sources.candidates.one' : 'ui.sources.candidates.many',
    api.candidates, api.operations);
  return api.leftOut > 0 ? `${text} · ${label('ui.sources.candidates.leftOut', api.leftOut)}` : text;
}

// Zone 3: the HAR import (E2.17). The file is posted as it is, its bytes
// unread by the page; Foundry bounds it, keeps the calls to the hosts of the
// team's contracts and refuses a file carrying an unmasked credential.
export const HAR = `${TRAFFIC}/har`;

export function importHar(api, file) {
  return api.ask(HAR, { method: 'POST', headers: { 'Content-Type': 'application/octet-stream' }, body: file });
}

// Zone 3: « 18 exchanges added · 6 requests ignored · 0 incomplete ».
export function harReport(label, report) {
  return label('ui.sources.har.report', report.exchanges, report.ignored, report.incomplete);
}
