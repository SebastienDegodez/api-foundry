import { authorization } from './session.js';
import { fileName } from './download.js';

// What the Workflows screen shows (PRD §19, Workflows; E3.1 to E3.4): the
// Arazzo workflows Foundry builds from the uploaded Gherkin scenarios and
// contract, each with its steps grounded in the contract or flagged, read from
// the HTTP resources. The page writes what Foundry returns: it never matches a
// step, chooses an example nor writes the document itself.

export const SCENARIO_WORKFLOWS = '/api/workflows/scenarios';
export const SCENARIO_WORKFLOW_FILE = `${SCENARIO_WORKFLOWS}/file`;
const ARAZZO_CHECK = 'arazzo-1.1';

// The contract and the feature files, each with its repository path when the
// browser gives one (a folder picked), else its name.
export function buildForm(contract, features) {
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

// Zone 2, Documents: one row per scenario, built or not, keyed by its
// workflow's id; the row of the workflow chosen is the one selected.
export function documentRows(label, preview, chosen = '') {
  return (preview?.workflows?.workflows ?? []).map(workflow => {
    const state = status(preview, workflow);
    return {
      workflowId: workflow.workflowId,
      selected: workflow.workflowId === chosen,
      scenario: workflow.scenario,
      name: workflow.name,
      builtFrom: label('ui.workflows.builtFrom', workflow.feature),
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
      outputs: step.outputs.map(output => `${output.expression} → ${output.name}`),
      inputs: step.inputs.map(input => label('ui.workflows.step.input', input.parameter, input.fromStep)),
      criteria: label('ui.workflows.step.criteria', step.criteria.join(' && ')),
      flag: ''
    };
  });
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
