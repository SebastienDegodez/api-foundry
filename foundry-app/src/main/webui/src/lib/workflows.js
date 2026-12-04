import { authorization } from './session.js';
import { fileName } from './download.js';
import { hunkLine, hunks } from './correction.js';

// What the Workflows screen shows (PRD §19, Workflows; E3.1 to E3.4): the
// Arazzo workflows Foundry builds from the uploaded Gherkin scenarios and
// contract, each with its steps grounded in the contract or flagged, read from
// the HTTP resources; the links deduced from traffic that they chain, proposed
// to the contract (E3.7). The page writes what Foundry returns: it never matches a
// step, chooses an example nor writes the document itself.

export const SCENARIO_WORKFLOWS = '/api/workflows/scenarios';
export const SCENARIO_WORKFLOW_FILE = `${SCENARIO_WORKFLOWS}/file`;
export const SCENARIO_WORKFLOW_CONTRACT = `${SCENARIO_WORKFLOWS}/contract`;
// The examples of the steps of an existing Arazzo document (E3.8).
export const ARAZZO_EXAMPLES = '/api/workflows/arazzo-examples';
// The workflows of the journeys the traffic correlates (E3.1, §14 H9).
export const TRAFFIC_WORKFLOWS = '/api/workflows/traffic';
export const TRAFFIC_WORKFLOW_FILE = `${TRAFFIC_WORKFLOWS}/file`;
// The header a team correlates its journeys by when it names none (§14 H9).
export const CORRELATION_HEADER = 'x-correlation-id';
const TRAFFIC_KEY = 'traffic:';
// The origins of a link the contract does not write (E3.4).
const ORIGINS = ['dictionary', 'location'];
const ARAZZO_CHECK = 'arazzo-1.1';

// The contract and the feature files, each with its repository path when the
// browser gives one (a folder picked), else its name.
export function buildForm(contract, features = []) {
  const form = new FormData();
  form.append('contract', contract);
  [...features].forEach(feature => {
    form.append('features', feature);
    form.append('featurePaths', feature.webkitRelativePath || feature.name);
  });
  return form;
}

// The same uploads, the workflow's id (two scenarios may share a reference,
// never an id) and the digest of the document previewed: Foundry builds again
// and gives the file only if it is still that document.
export function fileForm(contract, features, workflowId, digest) {
  const form = buildForm(contract, features);
  form.append('workflow', workflowId);
  form.append('previewed', digest);
  return form;
}

// The same uploads and the digest of the patched contract previewed: Foundry
// patches it again and gives it only if it is still that contract.
export function contractForm(contract, features, digest) {
  const form = buildForm(contract, features);
  form.append('previewed', digest);
  return form;
}

// The contract and the correlation of zone 4: the header and whether trace_id
// stands in when a call carries none.
export function trafficForm(contract, correlation) {
  const form = new FormData();
  form.append('contract', contract);
  form.append('header', correlation.header);
  form.append('traceFallback', String(correlation.traceFallback));
  return form;
}

// The same inputs, the workflow's id and the digest of the document previewed.
export function trafficFileForm(contract, correlation, workflowId, digest) {
  const form = trafficForm(contract, correlation);
  form.append('workflow', workflowId);
  form.append('previewed', digest);
  return form;
}

// The key of a workflow from traffic in zone 2: a scenario's workflow is keyed
// by its id, one from traffic by « traffic: » and its id, so that both lists
// share the table.
export function trafficKey(workflowId) {
  return TRAFFIC_KEY + workflowId;
}

// The workflow from traffic of that key, with how the traffic gives it; none
// for a key of a scenario's workflow.
export function trafficWorkflow(trafficPreview, key) {
  return (trafficPreview?.workflows?.workflows ?? [])
    .find(shown => trafficKey(shown.workflow.workflowId) === key) ?? null;
}

// Zone 2, the workflows from traffic: what correlates each, its sessions (and
// those trace_id alone correlates), its steps and its status, « Needs review »
// when no session of it carries the header.
export function trafficRows(label, trafficPreview, chosen = '') {
  return (trafficPreview?.workflows?.workflows ?? []).map(({ workflow, journey }) => {
    const state = status(trafficPreview, workflow);
    const shown = state === 'valid' && journey.review ? 'review' : state;
    return {
      key: trafficKey(workflow.workflowId),
      workflowId: workflow.workflowId,
      selected: trafficKey(workflow.workflowId) === chosen,
      scenario: workflow.scenario,
      name: workflow.name,
      builtFrom: journeyFrom(label, journey),
      steps: workflow.steps.length,
      status: shown,
      statusText: label(`ui.workflows.status.${shown}`)
    };
  });
}

function journeyFrom(label, journey) {
  if (journey.review) {
    return label('ui.workflows.builtFromTrace', journey.sessions);
  }
  return journey.traceSessions > 0
    ? label('ui.workflows.builtFromMixed', journey.correlation, journey.sessions, journey.traceSessions)
    : label('ui.workflows.builtFromTraffic', journey.correlation, journey.sessions);
}

// The other sequences of a journey: « POST /orders → GET /orders/{orderId} · 4
// sessions », and those trace_id alone correlates when there are.
export function variantRows(label, journey) {
  return (journey?.variants ?? []).map(variant => variant.traceSessions > 0
    ? label('ui.workflows.variantMixed', variant.operations.join(' → '), variant.sessions, variant.traceSessions)
    : label('ui.workflows.variant', variant.operations.join(' → '), variant.sessions));
}

export function delivery(preview, workflow) {
  return (preview?.deliveries ?? []).find(candidate => candidate.workflowId === workflow?.workflowId) ?? null;
}

// « Structure validated by Foundry » only when the check arazzo-1.1 passed.
export function validated(preview, workflow) {
  return (delivery(preview, workflow)?.checks?.checks ?? [])
    .some(check => check.check === ARAZZO_CHECK && check.outcome === 'passed');
}

function status(preview, workflow) {
  if (!workflow.built) {
    return 'not-built';
  }
  return delivery(preview, workflow)?.checks?.deliverable ? 'valid' : 'blocked';
}

// « Gherkin · features/order.feature » for a scenario, « State transitions ·
// status » for a path of a lifecycle (E3.5): its name starts with its field.
function builtFrom(label, workflow) {
  return workflow.builtFrom === 'state-transitions'
    ? label('ui.workflows.builtFromStates', workflow.name.slice(0, Math.max(workflow.name.indexOf(':'), 0)))
    : label('ui.workflows.builtFrom', workflow.feature);
}

// Zone 2, Documents: one row per scenario or path of a lifecycle, built or not, keyed by its
// workflow's id; the row of the workflow chosen is the one selected.
export function documentRows(label, preview, chosen = '') {
  return (preview?.workflows?.workflows ?? []).map(workflow => {
    const state = status(preview, workflow);
    return {
      workflowId: workflow.workflowId,
      selected: workflow.workflowId === chosen,
      scenario: workflow.scenario,
      name: workflow.name,
      builtFrom: builtFrom(label, workflow),
      steps: workflow.steps.length,
      status: state,
      statusText: label(`ui.workflows.status.${state}`)
    };
  });
}

// « POST /orders » split into its method and path.
function operation(step) {
  const space = step.operation.indexOf(' ');
  return { method: step.operation.slice(0, space), path: step.operation.slice(space + 1) };
}

// Zone 3: each step with its operation, its example, the identifiers it gives
// and takes, its success criteria; a flagged step with why.
export function stepRows(label, workflow) {
  return (workflow?.steps ?? []).map(step => {
    if (step.flag) {
      return {
        position: step.position,
        text: step.text,
        flag: step.flag,
        flagText: label(`ui.workflows.flag.${step.flag}`, step.detail)
      };
    }
    return {
      position: step.position,
      text: step.text,
      ...operation(step),
      example: label('ui.workflows.step.example', step.stepId, step.example),
      outputs: step.outputs.map(output => via(label, `${output.expression} → ${output.name}`, output.origin)),
      inputs: step.inputs.map(input => via(label, label('ui.workflows.step.input', input.parameter, input.fromStep),
        input.origin)),
      criteria: label('ui.workflows.step.criteria', step.criteria.join(' && ')),
      flag: ''
    };
  });
}

// A link the contract does not write says where it comes from: « via links.yaml »,
// « via the Location header ».
function via(label, text, origin) {
  return ORIGINS.includes(origin) ? label('ui.workflows.step.via', text, label(`ui.workflows.origin.${origin}`)) : text;
}

// The addition of links proposed to the contract (E3.7): its file, its line
// counts, each link « POST /orders 201 → getOrder: orderId = $response.body#/id,
// deduced from 18 Location headers », those refused, its diff and its digest;
// none when no link deduced from traffic is chained.
export function linksProposal(label, preview) {
  const links = preview?.links;
  if (!links || (links.links.length === 0 && links.refused.length === 0)) {
    return null;
  }
  const line = link => label('ui.workflows.links.link', `${link.operation} ${link.status}`, link.targetId || link.target,
    link.parameters.map(parameter => `${parameter.name} = ${parameter.expression}`).join(', '), link.calls);
  return {
    file: links.file,
    added: links.addedLines,
    removed: links.removedLines,
    links: links.links.map(line),
    refused: links.refused.map(line),
    hunks: hunks(links.diff).map(hunk => ({ header: hunk.header,
      lines: hunk.lines.map(entry => ({ kind: entry.kind.toLowerCase(), text: hunkLine(entry) })) })),
    digest: links.digest
  };
}

// The checks that read only APIExamples files: none leaves with a workflow,
// so they pass with nothing to read and are shown as not applicable.
const ON_EXAMPLE_FILES = ['api-examples-v1alpha1', 'operation-keys', 'ai-file-flagged'];

// The checks of E1.10 on the workflow's file, as before any delivery.
export function checkRows(label, checks) {
  return (checks?.checks ?? []).map(check => {
    const applicable = !(ON_EXAMPLE_FILES.includes(check.check) && check.outcome === 'passed');
    return {
      check: check.check,
      name: label(`ui.trafficContract.check.${check.check}`),
      outcome: applicable ? check.outcome : 'not-applicable',
      result: applicable ? label(`ui.preview.outcome.${check.outcome}`) : label('ui.correction.check.notApplicable')
    };
  });
}

// What Foundry did not read, by kind: « 1 step pattern not read ».
export function unreadRows(label, preview) {
  return (preview?.workflows?.unread ?? [])
    .map(unread => label(`ui.workflows.unread.${unread.kind}.${unread.count === 1 ? 'one' : 'many'}`, unread.count));
}

// The download is a POST of the same uploads: the file is fetched, then saved
// under the name Foundry gives it; a refusal is thrown with Foundry's message.
export async function saveWorkflow(url, token, form, language, page = document, fetchFile = fetch) {
  const response = await fetchFile(url, {
    method: 'POST', body: form, headers: { 'Accept-Language': language, ...authorization(token) }
  });
  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    throw new Error(body.message || response.statusText);
  }
  const href = URL.createObjectURL(await response.blob());
  const link = page.createElement('a');
  link.href = href;
  link.download = fileName(response.headers.get('Content-Disposition'), url);
  link.click();
  URL.revokeObjectURL(href);
}

// The contract and the existing Arazzo document whose steps get their examples.
export function arazzoForm(contract, arazzo) {
  const form = new FormData();
  form.append('contract', contract);
  form.append('arazzo', arazzo);
  return form;
}

// Zone 2 for an existing Arazzo (E3.8): one row per workflow of the document,
// « Arazzo · place-and-pay.arazzo.yaml », its steps, and how many examples are
// new and reused, or how many steps are flagged.
export function completionRows(label, completion, chosen = '') {
  return (completion?.examples?.workflows ?? []).map(workflow => {
    const flagged = workflow.steps.filter(step => step.flag).length;
    const count = reuse => workflow.steps.filter(step => step.reuse === reuse).length;
    return {
      workflowId: workflow.workflowId,
      selected: workflow.workflowId === chosen,
      scenario: workflow.workflowId,
      name: workflow.workflowId,
      builtFrom: label('ui.workflows.builtFromArazzo', completion.examples.file),
      steps: workflow.steps.length,
      status: flagged ? 'not-built' : 'valid',
      statusText: flagged ? label('ui.workflows.arazzo.status.flagged', flagged)
        : label('ui.workflows.arazzo.status.complete', count('designed'), count('reused'))
    };
  });
}

// « orderId = ORD-104233 from createOrder » for « $steps.createOrder.outputs.orderId »;
// « orderId = ORD-7 as written » for a value the step writes as such.
function propagated(label, value) {
  const match = /^\$steps\.([^.]+)\.outputs\./.exec(value.expression);
  return match
    ? label('ui.workflows.arazzo.value', value.parameter, value.value, match[1])
    : label('ui.workflows.arazzo.literal', value.parameter, value.value);
}

// Zone 3 for an existing Arazzo: each step with its operation, its example and
// whether it is reused or new, the values it takes from the earlier steps
// (« orderId = ORD-104233 from createOrder »); a flagged step with why.
export function completionSteps(label, workflow) {
  return (workflow?.steps ?? []).map(step => {
    if (step.flag) {
      return {
        position: step.position,
        text: step.stepId,
        flag: step.flag,
        flagText: label(`ui.workflows.flag.${step.flag}`, step.detail)
      };
    }
    return {
      position: step.position,
      text: step.stepId,
      ...operation(step),
      example: label('ui.workflows.step.example', step.stepId, step.example),
      reuse: step.reuse,
      reuseText: label(`ui.workflows.arazzo.${step.reuse}`),
      values: step.values.map(value => propagated(label, value)),
      flag: ''
    };
  });
}

// What Foundry did not read of the document: « 1 workflow not read: past 20 ».
export function completionUnread(label, completion) {
  const count = completion?.examples?.unreadWorkflows ?? 0;
  return count ? [label(`ui.workflows.unread.workflow.${count === 1 ? 'one' : 'many'}`, count)] : [];
}
