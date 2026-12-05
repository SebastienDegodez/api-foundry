// Ported from foundry-app/src/main/webui/src/lib/trafficContract.js by scripts/migration/svelte2react.mjs
import type { CheckVerdict, ConsolidatedContract, InferredField, TypeCount } from '../ports/FoundryApi';
import type { Label } from './labels';
// What the Generate screen shows of « Contract from traffic » (PRD §19, zone 1;
// E2.4): the unmatched flows a person may consolidate, then the OpenAPI
// Foundry consolidated from their traffic, read from the HTTP resources. The
// page writes what Foundry returns: it never infers a field, decides a type
// conflict nor writes the document itself.

// The flows without contract, as the binding of the flows lists them.
export function unmatchedFlows(bindings: { unmatched?: { service: string }[] } | null | undefined) {
  return (bindings?.unmatched ?? []).map(flow => flow.service);
}

function calls(label: Label, count: number) {
  return label(count === 1 ? 'ui.trafficContract.calls.one' : 'ui.trafficContract.calls.many', count);
}

// « integer 38 · string 2 ».
export function typesText(types: TypeCount[]) {
  return types.map(share => `${share.type} ${share.count}`).join(' · ');
}

// One row per field: « Required · 40/40 » or « Optional · 37/40 », its types,
// a conflict flagged with each type and its count, never decided.
function fieldRow(label: Label, field: InferredField) {
  return {
    key: `${field.place} ${field.path}`,
    place: field.place,
    path: field.path || label('ui.trafficContract.body'),
    presence: label(field.required ? 'ui.trafficContract.required' : 'ui.trafficContract.optional', field.present,
      field.of),
    types: typesText(field.types),
    conflict: field.conflict ? label('ui.trafficContract.conflict', typesText(field.types)) : ''
  };
}

// The operations of the document, in the order their first call arrived.
export function operationRows(label: Label, contract: Pick<ConsolidatedContract, 'operations'> | null | undefined) {
  return (contract?.operations ?? []).map(operation => ({
    key: `${operation.method} ${operation.path}`,
    method: operation.method,
    path: operation.path,
    calls: calls(label, operation.calls),
    fields: operation.fields.map(field => fieldRow(label, field))
  }));
}

// The patterns still proposed: left out of the document until confirmed.
export function toConfirmRows(label: Label, contract: Pick<ConsolidatedContract, 'toConfirm'> | null | undefined) {
  return (contract?.toConfirm ?? []).map(pattern => ({
    key: `${pattern.method} ${pattern.pattern}`,
    text: `${pattern.method} ${pattern.pattern}`,
    calls: calls(label, pattern.calls)
  }));
}

// The checks that read only APIExamples files: none leaves with the document,
// so they pass with nothing to read and are shown as not applicable.
const ON_EXAMPLE_FILES = ['api-examples-v1alpha1', 'operation-keys', 'arazzo-1.1', 'ai-file-flagged'];

// The checks of E1.10 on the document, as before any delivery.
export function checkRows(label: Label, checks: { checks: CheckVerdict[] } | null | undefined) {
  return (checks?.checks ?? []).map(check => {
    const applicable = !(ON_EXAMPLE_FILES.includes(check.check) && check.outcome === 'passed');
    return {
      check: check.check,
      name: label(`ui.trafficContract.check.${check.check}`),
      outcome: applicable ? check.outcome : 'not-applicable',
      result: applicable ? label(`ui.preview.outcome.${check.outcome}`) : label('ui.correction.check.notApplicable'),
      findings: check.findings.map(finding => [finding.path, finding.detail].filter(Boolean).join(' · '))
    };
  });
}

// The download is offered once the document has an operation and passes the
// checks.
export function downloadable(
  preview: { contract: Pick<ConsolidatedContract, 'operations'>; checks: { deliverable: boolean } } | null | undefined
) {
  return Boolean(preview && preview.contract.operations.length > 0 && preview.checks.deliverable);
}

// What the inference did not read or did not write, never silent: bodies past
// the limits, unreadable bodies, fields past the budget, statuses past the
// limit, names that read as values.
export function unreadRows(label: Label, contract: Pick<ConsolidatedContract, 'unread'> | null | undefined) {
  return (contract?.unread ?? []).map(omission => ({
    kind: omission.kind,
    text: label(`ui.trafficContract.unread.${omission.kind}.${omission.count === 1 ? 'one' : 'many'}`, omission.count)
  }));
}
