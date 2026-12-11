import { describe, expect, it } from 'vitest';
import { checkRows, completionRows, completionSteps, completionUnread, documentRows, linksProposal, stepRows, trafficKey, trafficRows,
  trafficWorkflow, unreadRows, validated, variantRows } from './workflows';
import { labelOf } from '../../shared/kernel/labels';
import type { ArazzoCompletion, ArazzoStep, ContractLinksPreview, ScenarioWorkflow, ScenarioWorkflowsPreview, TrafficWorkflowsPreview } from '../../shared/kernel/foundry';

// The first of a list the test knows holds one.
const first = <T>(list: T[]): T => list[0] as T;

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
  'ui.trafficContract.check.bodies-conform': 'Bodies conform to the contract',
  'ui.preview.outcome.passed': 'Passed',
  'ui.correction.check.notApplicable': 'Not applicable'
};
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);

const pay: ScenarioWorkflow = {
  document: 'arazzo: 1.0.1',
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
const cancel: ScenarioWorkflow = {
  scenario: 'features/order-flow.feature#annuler', workflowId: 'annuler', name: 'Annuler',
  feature: 'features/order-flow.feature',
  built: false, file: '', document: '',
  steps: [{ position: 1, text: 'Claire annule la commande', stepId: '', operation: '', example: '', inputs: [],
    outputs: [], criteria: [], flag: 'NoOperation', detail: 'DELETE /orders/{orderId}' }]
};
const preview: ScenarioWorkflowsPreview = {
  workflows: { workflows: [pay, cancel], unread: [{ kind: 'pattern', count: 1 }, { kind: 'feature', count: 2 }] },
  deliveries: [{ scenario: pay.scenario, workflowId: pay.workflowId, file: pay.file, digest: 'abc',
    checks: { deliverable: true, checks: [{ check: 'arazzo-1.1', outcome: 'passed', findings: [] }] } }]
};

describe('the Workflows screen', () => {
  it('says a path of a lifecycle is built from the state transitions of its field', () => {
    const lifecycle: ScenarioWorkflow = { ...pay, scenario: 'state-transitions#status-pending-paid', workflowId: 'status-pending-paid',
      name: 'status: PENDING → PAID', feature: 'state-transitions', builtFrom: 'state-transitions' };
    const unnamed: ScenarioWorkflow = { ...lifecycle, workflowId: 'lifecycle', name: 'PENDING' };
    expect(documentRows(label, { workflows: { workflows: [lifecycle, unnamed], unread: [] }, deliveries: [] })
      .map((row: any) => row.builtFrom)).toEqual(['State transitions · status', 'State transitions · ']);
    expect(unreadRows(label, { workflows: { unread: [{ kind: 'path', count: 1 }] } }))
      .toEqual(['1 lifecycle with paths left']);
  });

  it('lists each scenario with what it is built from, its steps and its status', () => {
    expect(documentRows(label, preview, pay.workflowId)).toEqual([
      { workflowId: pay.workflowId, selected: true, scenario: pay.scenario, name: 'Payer une commande', builtFrom: 'Gherkin · features/order-flow.feature',
        steps: 2, status: 'valid', statusText: '✓ Valid' },
      { workflowId: cancel.workflowId, selected: false, scenario: cancel.scenario, name: 'Annuler', builtFrom: 'Gherkin · features/order-flow.feature', steps: 1,
        status: 'not-built', statusText: '! Not built' }
    ]);
    expect(documentRows(label, { ...preview, deliveries: [{ ...first(preview.deliveries),
      checks: { deliverable: false, checks: [] } }] })[0]?.status).toBe('blocked');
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
    expect(documentRows(label, both, twin.workflowId).map((row: any) => [row.workflowId, row.status, row.selected]))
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
    const [create, read] = pay.steps as [ScenarioWorkflow['steps'][number], ScenarioWorkflow['steps'][number]];
    const [parameter] = read.inputs as [ScenarioWorkflow['steps'][number]['inputs'][number]];
    const located: ScenarioWorkflow = { ...pay, steps: [
      { ...create, outputs: [{ name: 'orderId', expression: '$response.body#/id', origin: 'location' }] },
      { ...read, inputs: [{ ...parameter, origin: 'dictionary' }] }] };
    expect(stepRows(label, located).map((step: any) => [step.outputs, step.inputs])).toEqual([
      [['$response.body#/id → orderId · via the Location header'], []],
      [[], ['uses orderId from createOrder · via links.yaml']]
    ]);
    const declared: ScenarioWorkflow = { ...pay, steps: [{ ...read, inputs: [{ ...parameter, origin: 'contract' }] }] };
    expect(first(stepRows(label, declared)).inputs).toEqual(['uses orderId from createOrder']);
  });

  it('proposes the links deduced from traffic with their diff, or nothing', () => {
    const link: ContractLinksPreview['links'][number] = { operation: 'POST /orders', status: '201', target: 'GET /orders/{orderId}', targetId: 'getOrder',
      parameters: [{ name: 'orderId', expression: '$response.body#/id' }], calls: 18 };
    const links: ContractLinksPreview = { file: 'order-api-1.3.yaml', links: [link], refused: [{ ...link, targetId: '' }], addedLines: 1,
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
    expect(checkRows(label, { checks: [{ check: 'operation-keys', outcome: 'passed' },
      { check: 'bodies-conform', outcome: 'passed' }, { check: 'arazzo-1.1', outcome: 'passed' }] })).toEqual([
      { check: 'operation-keys', name: 'Operation keys match the contract', outcome: 'not-applicable',
        result: 'Not applicable' },
      { check: 'bodies-conform', name: 'Bodies conform to the contract', outcome: 'not-applicable', result: 'Not applicable' },
      { check: 'arazzo-1.1', name: 'Arazzo workflows valid', outcome: 'passed', result: 'Passed' }
    ]);
    expect(checkRows(label, null)).toEqual([]);
  });

  it('counts what was not read', () => {
    expect(unreadRows(label, preview)).toEqual(['1 step pattern not read', '2 feature files not read']);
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
  const say = (key: any, ...parameters: any[]) => labelOf(arazzoLabels, key, ...parameters);
  const create: ArazzoStep = { position: 1, stepId: 'createOrder', operation: 'POST /orders', example: 'commande-creee',
    reuse: 'reused', values: [], flag: '', detail: '' };
  const read: ArazzoStep = { position: 2, stepId: 'getOrder', operation: 'GET /orders/{orderId}',
    example: 'arazzo place getOrder', reuse: 'designed', flag: '', detail: '',
    values: [{ parameter: 'orderId', expression: '$steps.createOrder.outputs.orderId', value: 'ORD-104233' }] };
  const cancel: ArazzoStep = { position: 2, stepId: 'cancelOrder', operation: '', example: '', reuse: '', values: [],
    flag: 'NoOperation', detail: 'cancelOrder' };
  const completion: ArazzoCompletion = { proposal: null, examples: { submitted: true, file: 'place.arazzo.yaml', unreadWorkflows: 1, workflows: [
    { workflowId: 'place', steps: [create, read] }, { workflowId: 'cancel', steps: [create, cancel] }] } };

  it('lists each workflow of the document with its new and reused examples, or its flagged steps', () => {
    expect(completionRows(say, completion, 'place')).toEqual([
      { workflowId: 'place', selected: true, scenario: 'place', name: 'place', builtFrom: 'Arazzo · place.arazzo.yaml',
        steps: 2, status: 'valid', statusText: '✓ 1 new · 1 reused' },
      { workflowId: 'cancel', selected: false, scenario: 'cancel', name: 'cancel',
        builtFrom: 'Arazzo · place.arazzo.yaml', steps: 2, status: 'not-built', statusText: '! 1 flagged' }]);
  });

  it('shows each step with its example, reused or new, and the values it takes from earlier steps', () => {
    const [created, second] = completionSteps(say, first(completion.examples.workflows)) as [ReturnType<typeof completionSteps>[number], ReturnType<typeof completionSteps>[number]];
    expect(created).toMatchObject({ method: 'POST', path: '/orders', example: 'createOrder · example: commande-creee',
      reuse: 'reused', reuseText: 'Reused', values: [] });
    expect(second.values).toEqual(['orderId = ORD-104233 from createOrder']);
    expect(completionSteps(say, { steps: [{ ...read, values: [{ parameter: 'orderId', expression: 'ORD-7',
      value: 'ORD-7' }] }] })[0]?.values).toEqual(['orderId = ORD-7 as written']);
    expect(second.reuseText).toBe('New');
    expect(completionSteps(say, completion.examples.workflows[1])[1])
      .toMatchObject({ flag: 'NoOperation', flagText: 'No operation of the contract for this step cancelOrder' });
  });

  it('counts the workflows not read', () => {
    expect(completionUnread(say, completion)).toEqual(['1 workflow not read: past 20']);
    expect(completionUnread(say, null)).toEqual([]);
  });
});

const journey = (workflowId: string, review: boolean, sessions: number, variants: { operations: string[]; sessions: number }[] = []) => ({
  workflow: { ...pay, scenario: workflowId, workflowId, name: 'createOrder → getOrder', feature: '',
    file: `arazzo/${workflowId}.arazzo.yaml` },
  journey: { correlation: review ? 'trace_id' : 'x-correlation-id', review, sessions, variants }
});
const traffic: TrafficWorkflowsPreview = {
  workflows: {
    workflows: [journey('traffic-createorder', false, 14,
      [{ operations: ['POST /orders', 'GET /orders/{orderId}'], sessions: 4 }]), journey('traffic-refund', true, 2)],
    unread: [{ kind: 'uncorrelated', count: 3 }]
  },
  deliveries: ['traffic-createorder', 'traffic-refund'].map((workflowId: any) => ({ scenario: workflowId, workflowId,
    file: `arazzo/${workflowId}.arazzo.yaml`, digest: `digest-${workflowId}`,
    checks: { deliverable: true, checks: [{ check: 'arazzo-1.1', outcome: 'passed', findings: [] }] } }))
};

describe('the workflows from traffic', () => {
  it('lists each journey with what correlates it, its sessions, and needs review when trace_id alone does', () => {
    expect(trafficRows(label, traffic, trafficKey('traffic-createorder'))
      .map((row: any) => [row.key, row.selected, row.builtFrom, row.steps, row.status, row.statusText])).toEqual([
      ['traffic:traffic-createorder', true, 'Traffic · x-correlation-id · 14 sessions', 2, 'valid', '✓ Valid'],
      ['traffic:traffic-refund', false, 'Traffic · trace_id only · 2 sessions', 2, 'review', '! Needs review']
    ]);
    expect(trafficRows(label, null)).toEqual([]);
  });

  it('shows the sessions trace_id alone correlates beside those of the header', () => {
    const mixed = { journey: { correlation: 'x-correlation-id', review: false, sessions: 5, traceSessions: 2,
      variants: [{ operations: ['POST /orders', 'GET /orders/{orderId}'], sessions: 3, traceSessions: 1 }] } };
    const shown = { ...traffic, workflows: { ...traffic.workflows,
      workflows: [{ ...first(traffic.workflows.workflows), ...mixed }] } };
    expect(first(trafficRows(label, shown)).builtFrom).toBe('Traffic · x-correlation-id · 5 sessions, 2 by trace_id only');
    expect(variantRows(label, mixed.journey))
      .toEqual(['POST /orders → GET /orders/{orderId} · 3 sessions, 1 by trace_id only']);
  });

  it('keeps a workflow not built or blocked as such, whatever correlates it', () => {
    const blocked = { ...traffic, deliveries: [] };
    expect(trafficRows(label, blocked).map((row: any) => row.status)).toEqual(['blocked', 'blocked']);
  });

  it('finds the workflow from traffic of a key, never one of a scenario', () => {
    expect(trafficWorkflow(traffic, 'traffic:traffic-refund')?.journey.sessions).toBe(2);
    expect(trafficWorkflow(traffic, 'traffic-refund')).toBeNull();
    expect(trafficWorkflow(null, 'traffic:traffic-refund')).toBeNull();
  });

  it('lists the other sequences of a journey with their sessions', () => {
    expect(variantRows(label, first(traffic.workflows.workflows).journey))
      .toEqual(['POST /orders → GET /orders/{orderId} · 4 sessions']);
    expect(variantRows(label, null)).toEqual([]);
  });

  it('counts the calls nothing correlates and the older calls not read', () => {
    expect(unreadRows(label, traffic)).toEqual(['3 calls correlated by neither the header nor trace_id']);
    expect(unreadRows(label, { workflows: { unread: [{ kind: 'call', count: 1 }] } }))
      .toEqual(['1 older call not read: past the 10 000 most recent']);
  });
});
