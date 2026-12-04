import { describe, expect, it } from 'vitest';
import { SCENARIO_WORKFLOWS, SCENARIO_WORKFLOW_CONTRACT, TRAFFIC_WORKFLOWS, TRAFFIC_WORKFLOW_FILE, buildForm, checkRows,
  contractForm, documentRows, fileForm, linksProposal, saveWorkflow, stepRows, trafficFileForm, trafficForm, trafficKey,
  trafficRows, trafficWorkflow, unreadRows, validated, variantRows } from './workflows.js';
import { labelOf } from './labels.js';

const labels = {
  'ui.workflows.builtFrom': 'Gherkin · {0}',
  'ui.workflows.builtFromTraffic': 'Traffic · {0} · {1} sessions',
  'ui.workflows.builtFromTrace': 'Traffic · trace_id only · {0} sessions',
  'ui.workflows.builtFromMixed': 'Traffic · {0} · {1} sessions, {2} by trace_id only',
  'ui.workflows.variantMixed': '{0} · {1} sessions, {2} by trace_id only',
  'ui.workflows.unread.call.one': '{0} older call not read: past the 10 000 most recent',
  'ui.workflows.status.review': '! Needs review',
  'ui.workflows.variant': '{0} · {1} sessions',
  'ui.workflows.unread.uncorrelated.many': '{0} calls correlated by neither the header nor trace_id',
  'ui.workflows.builtFromStates': 'State transitions · {0}',
  'ui.workflows.unread.path.one': '{0} lifecycle with paths left',
  'ui.workflows.status.valid': '✓ Valid',
  'ui.workflows.status.blocked': '✕ Checks failed',
  'ui.workflows.status.not-built': '! Not built',
  'ui.workflows.step.example': '{0} · example: {1}',
  'ui.workflows.step.input': 'uses {0} from {1}',
  'ui.workflows.step.criteria': 'Success criteria: {0}',
  'ui.workflows.step.via': '{0} · via {1}',
  'ui.workflows.origin.location': 'the Location header',
  'ui.workflows.origin.dictionary': 'links.yaml',
  'ui.workflows.links.link': '{0} → {1}: {2}, deduced from {3} Location headers',
  'ui.workflows.flag.NoOperation': 'No operation of the contract: {0}',
  'ui.workflows.unread.pattern.one': '{0} step pattern not read',
  'ui.workflows.unread.feature.many': '{0} feature files not read',
  'ui.trafficContract.check.arazzo-1.1': 'Arazzo workflows valid',
  'ui.trafficContract.check.operation-keys': 'Operation keys match the contract',
  'ui.preview.outcome.passed': 'Passed',
  'ui.correction.check.notApplicable': 'Not applicable'
};
const label = (key, ...parameters) => labelOf(labels, key, ...parameters);

const pay = {
  scenario: 'features/order-flow.feature#payer-une-commande', workflowId: 'payer-une-commande',
  name: 'Payer une commande', feature: 'features/order-flow.feature', built: true, file: 'arazzo/payer-une-commande.arazzo.yaml',
  steps: [
    { position: 1, text: 'Claire crée une commande', stepId: 'createOrder', operation: 'POST /orders',
      example: 'commande-creee', inputs: [], outputs: [{ name: 'orderId', expression: '$response.body#/id' }],
      criteria: ['$statusCode == 201'], flag: '', detail: '' },
    { position: 2, text: 'Claire relit la commande au statut PAID', stepId: 'getOrder',
      operation: 'GET /orders/{orderId}', example: 'commande-payee',
      inputs: [{ parameter: 'orderId', in: 'path', fromStep: 'createOrder', output: 'orderId' }], outputs: [],
      criteria: ['$statusCode == 200', "$response.body#/status == 'PAID'"], flag: '', detail: '' }
  ]
};
const cancel = {
  scenario: 'features/order-flow.feature#annuler', workflowId: 'annuler', name: 'Annuler',
  feature: 'features/order-flow.feature',
  built: false, file: '', document: '',
  steps: [{ position: 1, text: 'Claire annule la commande', stepId: '', operation: '', example: '', inputs: [],
    outputs: [], criteria: [], flag: 'NoOperation', detail: 'DELETE /orders/{orderId}' }]
};
const preview = {
  workflows: { workflows: [pay, cancel], unread: [{ kind: 'pattern', count: 1 }, { kind: 'feature', count: 2 }] },
  deliveries: [{ scenario: pay.scenario, workflowId: pay.workflowId, file: pay.file, digest: 'abc',
    checks: { deliverable: true, checks: [{ check: 'arazzo-1.1', outcome: 'passed', findings: [] }] } }]
};

describe('the Workflows screen', () => {
  it('says a path of a lifecycle is built from the state transitions of its field', () => {
    const lifecycle = { ...pay, scenario: 'state-transitions#status-pending-paid', workflowId: 'status-pending-paid',
      name: 'status: PENDING → PAID', feature: 'state-transitions', builtFrom: 'state-transitions' };
    const unnamed = { ...lifecycle, workflowId: 'lifecycle', name: 'PENDING' };
    expect(documentRows(label, { workflows: { workflows: [lifecycle, unnamed], unread: [] } })
      .map(row => row.builtFrom)).toEqual(['State transitions · status', 'State transitions · ']);
    expect(unreadRows(label, { workflows: { unread: [{ kind: 'path', count: 1 }] } }))
      .toEqual(['1 lifecycle with paths left']);
  });

  it('builds from the contract alone, the feature files optional', () => {
    const form = buildForm(new Blob(['openapi: 3.0.3']));
    expect(form.getAll('features')).toEqual([]);
    expect(form.getAll('contract')).toHaveLength(1);
  });

  it('lists each scenario with what it is built from, its steps and its status', () => {
    expect(documentRows(label, preview, pay.workflowId)).toEqual([
      { workflowId: pay.workflowId, selected: true, scenario: pay.scenario, name: 'Payer une commande', builtFrom: 'Gherkin · features/order-flow.feature',
        steps: 2, status: 'valid', statusText: '✓ Valid' },
      { workflowId: cancel.workflowId, selected: false, scenario: cancel.scenario, name: 'Annuler', builtFrom: 'Gherkin · features/order-flow.feature', steps: 1,
        status: 'not-built', statusText: '! Not built' }
    ]);
    expect(documentRows(label, { ...preview, deliveries: [{ ...preview.deliveries[0],
      checks: { deliverable: false, checks: [] } }] })[0].status).toBe('blocked');
    expect(documentRows(label, null)).toEqual([]);
  });

  it('says the structure is validated only when the Arazzo check passed', () => {
    expect(validated(preview, pay)).toBe(true);
    expect(validated(preview, cancel)).toBe(false);
  });

  it('tells apart two workflows of scenarios sharing a reference by their ids', () => {
    const twin = { ...pay, workflowId: 'payer-une-commande-2' };
    const both = { ...preview, workflows: { ...preview.workflows, workflows: [pay, twin] } };
    expect(validated(both, twin)).toBe(false);
    expect(documentRows(label, both, twin.workflowId).map(row => [row.workflowId, row.status, row.selected]))
      .toEqual([['payer-une-commande', 'valid', false], ['payer-une-commande-2', 'blocked', true]]);
  });

  it('shows each step with its operation, example, identifiers and criteria, or why it is flagged', () => {
    expect(stepRows(label, pay)).toEqual([
      { position: 1, text: 'Claire crée une commande', method: 'POST', path: '/orders',
        example: 'createOrder · example: commande-creee', outputs: ['$response.body#/id → orderId'], inputs: [],
        criteria: 'Success criteria: $statusCode == 201', flag: '' },
      { position: 2, text: 'Claire relit la commande au statut PAID', method: 'GET', path: '/orders/{orderId}',
        example: 'getOrder · example: commande-payee', outputs: [], inputs: ['uses orderId from createOrder'],
        criteria: "Success criteria: $statusCode == 200 && $response.body#/status == 'PAID'", flag: '' }
    ]);
    expect(stepRows(label, cancel)).toEqual([{ position: 1, text: 'Claire annule la commande', flag: 'NoOperation',
      flagText: 'No operation of the contract: DELETE /orders/{orderId}' }]);
  });

  it('says where a link the contract does not write comes from', () => {
    const located = { ...pay, steps: [
      { ...pay.steps[0], outputs: [{ name: 'orderId', expression: '$response.body#/id', origin: 'location' }] },
      { ...pay.steps[1], inputs: [{ ...pay.steps[1].inputs[0], origin: 'dictionary' }] }] };
    expect(stepRows(label, located).map(step => [step.outputs, step.inputs])).toEqual([
      [['$response.body#/id → orderId · via the Location header'], []],
      [[], ['uses orderId from createOrder · via links.yaml']]
    ]);
    const declared = { ...pay, steps: [{ ...pay.steps[1], inputs: [{ ...pay.steps[1].inputs[0], origin: 'contract' }] }] };
    expect(stepRows(label, declared)[0].inputs).toEqual(['uses orderId from createOrder']);
  });

  it('proposes the links deduced from traffic with their diff, or nothing', () => {
    const link = { operation: 'POST /orders', status: '201', target: 'GET /orders/{orderId}', targetId: 'getOrder',
      parameters: [{ name: 'orderId', expression: '$response.body#/id' }], calls: 18 };
    const links = { file: 'order-api-1.3.yaml', links: [link], refused: [{ ...link, targetId: '' }], addedLines: 1,
      removedLines: 0, digest: 'f00', diff: [{ kind: 'UNCHANGED', text: 'status: CREATED' },
        { kind: 'ADDED', text: 'links:' }] };
    expect(linksProposal(label, { ...preview, links })).toEqual({
      file: 'order-api-1.3.yaml', added: 1, removed: 0, digest: 'f00',
      links: ['POST /orders 201 → getOrder: orderId = $response.body#/id, deduced from 18 Location headers'],
      refused: ['POST /orders 201 → GET /orders/{orderId}: orderId = $response.body#/id, deduced from 18 Location headers'],
      hunks: [{ header: '@@ -1,1 +1,2 @@', lines: [{ kind: 'unchanged', text: '  status: CREATED' },
        { kind: 'added', text: '+ links:' }] }]
    });
    expect(linksProposal(label, { ...preview, links: { ...links, links: [], refused: [] } })).toBeNull();
    expect(linksProposal(label, preview)).toBeNull();
  });

  it('shows the Arazzo check and the checks of example files as not applicable', () => {
    expect(checkRows(label, { checks: [{ check: 'operation-keys', outcome: 'passed', findings: [] },
      { check: 'arazzo-1.1', outcome: 'passed', findings: [] }] })).toEqual([
      { check: 'operation-keys', name: 'Operation keys match the contract', outcome: 'not-applicable',
        result: 'Not applicable' },
      { check: 'arazzo-1.1', name: 'Arazzo workflows valid', outcome: 'passed', result: 'Passed' }
    ]);
    expect(checkRows(label, null)).toEqual([]);
  });

  it('counts what was not read', () => {
    expect(unreadRows(label, preview)).toEqual(['1 step pattern not read', '2 feature files not read']);
  });

  it('sends the contract, each feature with its path, then the workflow id and the digest previewed', () => {
    const contract = new File(['openapi: 3.0.3'], 'order-api-1.3.yaml');
    const feature = new File(['Feature: x'], 'order-flow.feature');
    const form = fileForm(contract, [feature], pay.workflowId, 'abc');
    expect(form.getAll('featurePaths')).toEqual(['order-flow.feature']);
    expect(form.get('workflow')).toBe('payer-une-commande');
    expect(form.get('previewed')).toBe('abc');
    expect(buildForm(contract, []).getAll('features')).toEqual([]);
    expect(SCENARIO_WORKFLOWS).toBe('/api/workflows/scenarios');
    expect(contractForm(contract, [feature], 'f00').get('previewed')).toBe('f00');
    expect(SCENARIO_WORKFLOW_CONTRACT).toBe('/api/workflows/scenarios/contract');
  });

  it('saves the file under the name Foundry gives, or throws its refusal', async () => {
    const clicked = [];
    const page = { createElement: () => ({ click() { clicked.push(this.download); } }) };
    const ok = async () => ({ ok: true, blob: async () => new Blob(['arazzo: 1.1.0']),
      headers: { get: () => 'attachment; filename="payer-une-commande.arazzo.yaml"' } });
    await saveWorkflow('/api/workflows/scenarios/file', 'token', new FormData(), 'fr', page, ok);
    expect(clicked).toEqual(['payer-une-commande.arazzo.yaml']);

    const refused = async () => ({ ok: false, statusText: 'Conflict', json: async () => ({ message: 'outdated' }) });
    await expect(saveWorkflow('/x', null, new FormData(), 'fr', page, refused)).rejects.toThrow('outdated');
  });
});

describe('the examples of an existing Arazzo (E3.8)', () => {
  const arazzoLabels = {
    'ui.workflows.builtFromArazzo': 'Arazzo · {0}',
    'ui.workflows.arazzo.status.complete': '✓ {0} new · {1} reused',
    'ui.workflows.arazzo.status.flagged': '! {0} flagged',
    'ui.workflows.arazzo.reused': 'Reused',
    'ui.workflows.arazzo.designed': 'New',
    'ui.workflows.arazzo.value': '{0} = {1} from {2}',
    'ui.workflows.arazzo.literal': '{0} = {1} as written',
    'ui.workflows.step.example': '{0} · example: {1}',
    'ui.workflows.flag.NoOperation': 'No operation of the contract for this step {0}',
    'ui.workflows.unread.workflow.one': '{0} workflow not read: past 20'
  };
  const say = (key, ...parameters) => labelOf(arazzoLabels, key, ...parameters);
  const create = { position: 1, stepId: 'createOrder', operation: 'POST /orders', example: 'commande-creee',
    reuse: 'reused', values: [], flag: '', detail: '' };
  const read = { position: 2, stepId: 'getOrder', operation: 'GET /orders/{orderId}',
    example: 'arazzo place getOrder', reuse: 'designed', flag: '', detail: '',
    values: [{ parameter: 'orderId', expression: '$steps.createOrder.outputs.orderId', value: 'ORD-104233' }] };
  const cancel = { position: 2, stepId: 'cancelOrder', operation: '', example: '', reuse: '', values: [],
    flag: 'NoOperation', detail: 'cancelOrder' };
  const completion = { examples: { file: 'place.arazzo.yaml', unreadWorkflows: 1, workflows: [
    { workflowId: 'place', steps: [create, read] }, { workflowId: 'cancel', steps: [create, cancel] }] } };

  it('lists each workflow of the document with its new and reused examples, or its flagged steps', async () => {
    const { completionRows } = await import('./workflows.js');
    expect(completionRows(say, completion, 'place')).toEqual([
      { workflowId: 'place', selected: true, scenario: 'place', name: 'place', builtFrom: 'Arazzo · place.arazzo.yaml',
        steps: 2, status: 'valid', statusText: '✓ 1 new · 1 reused' },
      { workflowId: 'cancel', selected: false, scenario: 'cancel', name: 'cancel',
        builtFrom: 'Arazzo · place.arazzo.yaml', steps: 2, status: 'not-built', statusText: '! 1 flagged' }]);
  });

  it('shows each step with its example, reused or new, and the values it takes from earlier steps', async () => {
    const { completionSteps } = await import('./workflows.js');
    const [first, second] = completionSteps(say, completion.examples.workflows[0]);
    expect(first).toMatchObject({ method: 'POST', path: '/orders', example: 'createOrder · example: commande-creee',
      reuse: 'reused', reuseText: 'Reused', values: [] });
    expect(second.values).toEqual(['orderId = ORD-104233 from createOrder']);
    expect(completionSteps(say, { steps: [{ ...read, values: [{ parameter: 'orderId', expression: 'ORD-7',
      value: 'ORD-7' }] }] })[0].values).toEqual(['orderId = ORD-7 as written']);
    expect(second.reuseText).toBe('New');
    expect(completionSteps(say, completion.examples.workflows[1])[1])
      .toMatchObject({ flag: 'NoOperation', flagText: 'No operation of the contract for this step cancelOrder' });
  });

  it('counts the workflows not read and sends the contract with the document', async () => {
    const { arazzoForm, completionUnread, ARAZZO_EXAMPLES } = await import('./workflows.js');
    expect(completionUnread(say, completion)).toEqual(['1 workflow not read: past 20']);
    expect(completionUnread(say, null)).toEqual([]);
    expect(ARAZZO_EXAMPLES).toBe('/api/workflows/arazzo-examples');
    const form = arazzoForm('contract', 'arazzo');
    expect([form.get('contract'), form.get('arazzo')]).toEqual(['contract', 'arazzo']);
  });
});

const journey = (workflowId, review, sessions, variants = []) => ({
  workflow: { ...pay, scenario: workflowId, workflowId, name: 'createOrder → getOrder', feature: '',
    file: `arazzo/${workflowId}.arazzo.yaml` },
  journey: { correlation: review ? 'trace_id' : 'x-correlation-id', review, sessions, variants }
});
const traffic = {
  workflows: {
    workflows: [journey('traffic-createorder', false, 14,
      [{ operations: ['POST /orders', 'GET /orders/{orderId}'], sessions: 4 }]), journey('traffic-refund', true, 2)],
    unread: [{ kind: 'uncorrelated', count: 3 }]
  },
  deliveries: ['traffic-createorder', 'traffic-refund'].map(workflowId => ({ scenario: workflowId, workflowId,
    file: `arazzo/${workflowId}.arazzo.yaml`, digest: `digest-${workflowId}`,
    checks: { deliverable: true, checks: [{ check: 'arazzo-1.1', outcome: 'passed', findings: [] }] } }))
};

describe('the workflows from traffic', () => {
  it('lists each journey with what correlates it, its sessions, and needs review when trace_id alone does', () => {
    expect(trafficRows(label, traffic, trafficKey('traffic-createorder'))
      .map(row => [row.key, row.selected, row.builtFrom, row.steps, row.status, row.statusText])).toEqual([
      ['traffic:traffic-createorder', true, 'Traffic · x-correlation-id · 14 sessions', 2, 'valid', '✓ Valid'],
      ['traffic:traffic-refund', false, 'Traffic · trace_id only · 2 sessions', 2, 'review', '! Needs review']
    ]);
    expect(trafficRows(label, null)).toEqual([]);
  });

  it('shows the sessions trace_id alone correlates beside those of the header', () => {
    const mixed = { journey: { correlation: 'x-correlation-id', review: false, sessions: 5, traceSessions: 2,
      variants: [{ operations: ['POST /orders', 'GET /orders/{orderId}'], sessions: 3, traceSessions: 1 }] } };
    const shown = { ...traffic, workflows: { ...traffic.workflows,
      workflows: [{ ...traffic.workflows.workflows[0], ...mixed }] } };
    expect(trafficRows(label, shown)[0].builtFrom).toBe('Traffic · x-correlation-id · 5 sessions, 2 by trace_id only');
    expect(variantRows(label, mixed.journey))
      .toEqual(['POST /orders → GET /orders/{orderId} · 3 sessions, 1 by trace_id only']);
  });

  it('keeps a workflow not built or blocked as such, whatever correlates it', () => {
    const blocked = { ...traffic, deliveries: [] };
    expect(trafficRows(label, blocked).map(row => row.status)).toEqual(['blocked', 'blocked']);
  });

  it('finds the workflow from traffic of a key, never one of a scenario', () => {
    expect(trafficWorkflow(traffic, 'traffic:traffic-refund').journey.sessions).toBe(2);
    expect(trafficWorkflow(traffic, 'traffic-refund')).toBeNull();
    expect(trafficWorkflow(null, 'traffic:traffic-refund')).toBeNull();
  });

  it('lists the other sequences of a journey with their sessions', () => {
    expect(variantRows(label, traffic.workflows.workflows[0].journey))
      .toEqual(['POST /orders → GET /orders/{orderId} · 4 sessions']);
    expect(variantRows(label, null)).toEqual([]);
  });

  it('counts the calls nothing correlates and the older calls not read', () => {
    expect(unreadRows(label, traffic)).toEqual(['3 calls correlated by neither the header nor trace_id']);
    expect(unreadRows(label, { workflows: { unread: [{ kind: 'call', count: 1 }] } }))
      .toEqual(['1 older call not read: past the 10 000 most recent']);
  });

  it('sends the contract and the correlation, then the workflow and the digest previewed', () => {
    const contract = new File(['openapi: 3.0.3'], 'order-api-1.3.yaml');
    const form = trafficFileForm(contract, { header: 'x-correlation-id', traceFallback: false }, 'traffic-createorder',
      'abc');
    expect([form.get('header'), form.get('traceFallback'), form.get('workflow'), form.get('previewed')])
      .toEqual(['x-correlation-id', 'false', 'traffic-createorder', 'abc']);
    expect(form.get('contract').name).toBe('order-api-1.3.yaml');
    expect(trafficForm(contract, { header: 'x-request-id', traceFallback: true }).get('traceFallback')).toBe('true');
    expect([TRAFFIC_WORKFLOWS, TRAFFIC_WORKFLOW_FILE]).toEqual(['/api/workflows/traffic', '/api/workflows/traffic/file']);
  });
});
