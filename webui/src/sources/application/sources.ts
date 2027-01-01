import type { CandidateApi, HarReport, TrafficListener } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
// What the Sources screen shows of the traffic listener (PRD §19, Sources,
// zones 3 and 4; E2.1, E2.2, E2.3, E2.7), read from the HTTP resources: the
// page writes what Foundry returns, it never judges traffic itself.

// Zone 3: « Reception switched off » when the team switched it off (E2.5),
// else « Receiving » once an export arrived within the retention, else
// « Waiting for traffic ».
export function receptionStatus(label: Label, listener: Pick<TrafficListener, 'switchedOff' | 'receiving'> | null | undefined) {
  if (listener?.switchedOff) {
    return { kind: 'off', text: label('ui.sources.switchedOff') };
  }
  return listener?.receiving
    ? { kind: 'receiving', text: label('ui.sources.receiving') }
    : { kind: 'waiting', text: label('ui.sources.waiting') };
}

// Zone 3: the reception report, « 12 exchanges · 30 spans ignored · 1
// incomplete · kept 7 days ».
export function receptionReport(label: Label, listener: Pick<TrafficListener, 'exchanges' | 'ignoredSpans' | 'incomplete' | 'retentionDays'>) {
  return [label('ui.sources.report.exchanges', listener.exchanges),
    label('ui.sources.report.ignored', listener.ignoredSpans),
    label('ui.sources.report.incomplete', listener.incomplete),
    label('ui.sources.report.retention', listener.retentionDays)].join(' · ');
}

// Zone 3: the aliases a team configured, after OpenTelemetry's own body
// attributes (E2.2).
export function aliases(listener: Pick<TrafficListener, 'requestBodyAttributes' | 'responseBodyAttributes'>) {
  const standard = ['http.request.body.content', 'http.response.body.content'];
  return [...listener.requestBodyAttributes, ...listener.responseBodyAttributes]
    .filter(name => !standard.includes(name));
}

// Zone 4: the export a standard Collector needs, its token read from its
// environment, never written in the page (E2.1, E2.7), in batches of at most
// 2 048 spans, well within what one export may hold (§11); masking stays with
// the sender (E2.2), before batching, in the traces pipeline.
export function collectorConfiguration(endpoint: string) {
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
export function candidatesText(label: Label, api: Pick<CandidateApi, 'candidates' | 'operations'> & { leftOut?: number | undefined; sameArguments?: number | undefined }) {
  if (api.candidates === 0) return label('ui.sources.candidates.none');
  const text = label(api.operations === 1 ? 'ui.sources.candidates.one' : 'ui.sources.candidates.many',
    api.candidates, api.operations);
  return [
    text,
    ...((api.leftOut ?? 0) > 0 ? [label('ui.sources.candidates.leftOut', api.leftOut)] : []),
    ...((api.sameArguments ?? 0) > 0 ? [label('ui.sources.candidates.sameArguments', api.sameArguments)] : [])
  ].join(' · ');
}

// Zone 3: the calls of a GraphQL API that give no example, one line per reason: « 200 calls without the body of the request ».
export function unreadCallsText(label: Label, unread: CandidateApi['unread'][number]) {
  return label(unread.calls === 1 ? 'ui.sources.unread.one' : 'ui.sources.unread.many', unread.calls, label(`ui.sources.unread.reason.${unread.reason}`));
}

// Whether the service left a body out: the screen then says which attributes to send.
export function lacksBody(unread: CandidateApi['unread']) {
  return unread.some(({ reason }) => reason === 'no-request-body' || reason === 'no-response-body');
}

// Zone 3: the HAR import (E2.17). The file is posted as it is, its bytes
// unread by the page (HTTP adapter); Foundry bounds it, keeps the calls to the
// hosts of the team's contracts and refuses a file carrying an unmasked
// credential. « 18 exchanges added · 6 requests ignored · 0 incomplete ».
export function harReport(label: Label, report: HarReport) {
  return label('ui.sources.har.report', report.exchanges, report.ignored, report.incomplete);
}
