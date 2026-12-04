// What follows each divergence (PRD §19, divergence detail zone 5 « Who is
// right? », Contract vs traffic zone 3 and Settings zone 2; E2.6, E2.10,
// E2.13), read from the HTTP resources: the page sends the person's choice and
// shows what Foundry answers. The rules (treatment, alert, pull request) live
// in Foundry; Foundry never opens a pull request by itself and never runs a
// test (principles 1 and 7).

import { FIELD_DIVERGENCES } from './divergences.js';

export const FOLLOW_UPS = `${FIELD_DIVERGENCES}/follow-ups`;
export const DECISIONS = `${FIELD_DIVERGENCES}/decisions`;
export const CHOICES = ['contract-outdated', 'implementation-suspect'];
export const MODES = ['alert-pr-on-demand', 'alert-and-pr', 'pr-only'];

function apiQuery(operation) {
  return `api=${encodeURIComponent(operation.apiName)}&version=${encodeURIComponent(operation.apiVersion)}`;
}

export function testProposalPath(operation) {
  return `${FIELD_DIVERGENCES}/test-proposal?${apiQuery(operation)}&operation=${encodeURIComponent(
    operation.operation)}`;
}

export function contractUpdatePath(operation) {
  return `${FIELD_DIVERGENCES}/contract-update?${apiQuery(operation)}`;
}

// The pull request of the update the preview showed: its digest goes with it.
export function contractUpdatePullRequestPath(preview) {
  return `${FIELD_DIVERGENCES}/contract-update/pull-request?api=${encodeURIComponent(preview.apiName)}&version=${
    encodeURIComponent(preview.apiVersion)}&digest=${encodeURIComponent(preview.digest)}`;
}

// The divergence as Foundry lists it, the decision names it so.
export function reference(operation, divergence) {
  return { apiName: operation.apiName, apiVersion: operation.apiVersion, operation: operation.operation,
    part: divergence.part, location: divergence.location, field: divergence.field, rule: divergence.rule };
}

function same(left, right) {
  return ['apiName', 'apiVersion', 'operation', 'part', 'location', 'field', 'rule']
    .every(key => left[key] === right[key]);
}

// The follow-up of one divergence of an operation, none while unknown.
export function followUpOf(followUps, operation, divergence) {
  const wanted = reference(operation, divergence);
  return (followUps?.followUps ?? []).find(followUp => same(followUp.divergence, wanted)) ?? null;
}

// Zone 2 of the detail and zone 3 of the list: « Alert · decision required »,
// « Alert · PR on demand », « PR only », « Ignored ».
export function stateText(label, followUp) {
  if (!followUp) {
    return '';
  }
  if (followUp.treatment === 'ignore') {
    return label('ui.followUp.state.ignored');
  }
  if (followUp.awaitsDecision) {
    return label(followUp.alert ? 'ui.followUp.state.alertDecision' : 'ui.followUp.state.decision');
  }
  const pullRequest = label(`ui.followUp.pr.${followUp.pullRequest}`);
  return followUp.alert ? label('ui.followUp.state.alert', pullRequest) : pullRequest;
}

// « Implementation looks wrong · ines · 2026-12-04 10:02 ».
export function decidedText(label, followUp) {
  if (!followUp || followUp.choice === 'none') {
    return '';
  }
  const at = (followUp.decidedAt ?? '').replace('T', ' ').slice(0, 16);
  return label('ui.followUp.decided', label(`ui.followUp.choice.${followUp.choice}`), followUp.decider ?? '', at);
}

// The follow-ups with this one as Foundry now answers it.
export function replaced(followUps, answered) {
  if (!followUps) {
    return followUps;
  }
  const list = followUps.followUps.map(followUp => (same(followUp.divergence, answered.divergence) ? answered
    : followUp));
  return { ...followUps, followUps: list, alerts: list.filter(followUp => followUp.alert).length };
}
