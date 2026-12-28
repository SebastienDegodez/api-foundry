import { describe, expect, it, vi } from 'vitest';
import type { CatalogueApi, ExampleRequest, OperationField, OperationPage } from '../../shared/kernel/foundry';
import { answerLine, benefits, callExample, exitCodes, origins, outputs, readApi, readCallableApis, schemaCommand } from './cli';
import { firstApi } from '../../shared/kernel/cliCommands';

const field = (name: string, place = 'body', type: Partial<OperationField['type']> = {}): OperationField =>
  ({ name, place, required: false, type: { kind: 'string', items: null, format: null, unit: null, ...type }, rules: {} as OperationField['rules'] });

const refund: ExampleRequest = {
  method: 'POST', path: '/payments/pay_31Fz9c/refunds', query: '', headers: { 'Content-Type': 'application/json' },
  body: '{"currency":"EUR","amount":2500,"reason":"CUSTOMER_REQUEST"}'
};

const page = (request: Partial<ExampleRequest> = {}, fields = [field('paymentId', 'path'), field('amount'), field('currency'), field('reason')]) => ({
  operation: 'refunds.create', key: 'POST /payments/{paymentId}/refunds', group: null, fields,
  examples: { reviewed: [{ example: 'remboursement', exchange: { request: '', status: '201', response: '{"refundId":"rf_7Hk2Qa","status":"ACCEPTED"}' } }], automatic: [], allVerified: true },
  trial: { target: 'https://microcks.test', examples: [
    { example: 'montant-trop-haut', kind: 'error', status: '422', request: refund },
    { example: 'remboursement', kind: 'nominal', status: '201', request: { ...refund, ...request } }
  ] }
}) as unknown as OperationPage;

const command = (request: Partial<ExampleRequest>, fields?: OperationField[]) => callExample('acme-payments', page(request, fields))?.command;

describe('the call shown on the page of the command line', () => {
  it('writes the command from the nominal reviewed example, the fields in the order of the contract, with the answer it prints (FR-501, AC-04)', () => {
    expect(callExample('acme-payments', page())).toEqual({
      command: 'foundry call acme-payments refunds.create pay_31Fz9c --amount 2500 --currency EUR --reason CUSTOMER_REQUEST',
      answer: '201 · refundId rf_7Hk2Qa · status ACCEPTED (mock)'
    });
  });

  it('writes the query, the headers but those of the client, a member by its path and an array once per item', () => {
    const fields = [field('page', 'query'), field('X-Trace', 'header'), field('Accept', 'header'), field('billing', 'body', { kind: 'object' }), field('billing.city'),
      field('tags', 'body', { kind: 'array', items: 'string' }), field('lines', 'body', { kind: 'array', items: 'object' }), field('lines[].sku')];
    expect(command({ query: 'page=2', headers: { 'x-trace': 't1', accept: '*/*' }, body: '{"billing":{"city":"Orléans"},"tags":["a","b"],"lines":[{"sku":"s1"}]}' }, fields))
      .toBe(`foundry call acme-payments refunds.create pay_31Fz9c --page 2 --X-Trace t1 --billing.city 'Orléans' --tags a --tags b --lines '[{"sku":"s1"}]'`);
  });

  it('quotes for the shell, keeps a value that starts as an option, and sets apart a field named as an option of Foundry', () => {
    const body = (value: unknown) => ({ body: JSON.stringify(value) });
    expect(command(body({ reason: "l'erreur; $(rm)" }))).toContain(`--reason 'l'\\''erreur; $(rm)'`);
    expect(command(body({ reason: '--x' }))).toContain('--reason=--x');
    expect(command(body({ version: '3' }), [field('version')])).toBe('foundry call acme-payments refunds.create pay_31Fz9c -- --version 3');
    expect(command(body({ json: 'x' }), [field('json')])).toBe('foundry call acme-payments refunds.create pay_31Fz9c -- --json x');
    expect(command(body({ target: 'x' }), [field('target')])).toBe('foundry call acme-payments refunds.create pay_31Fz9c -- --target x');
    expect(command(body({ 'allow-write': 'x' }), [field('allow-write')])).toBe('foundry call acme-payments refunds.create pay_31Fz9c -- --allow-write x');
  });

  it('sets apart a field named schema, an option of Foundry since --schema (AC-05)', () => {
    expect(command({ body: '{"schema":"v2"}' }, [field('paymentId', 'path'), field('schema')])).toBe('foundry call acme-payments refunds.create pay_31Fz9c -- --schema v2');
  });

  it('describes an operation by its command alone, quoted for the shell (AC-05)', () => {
    expect(schemaCommand('acme-payments', 'refunds.create')).toBe('foundry call acme-payments refunds.create --schema');
    expect(schemaCommand('Acme Payments', "l'avoir")).toMatch(/^foundry call 'Acme Payments' .*avoir.* --schema$/);
  });

  it('gives no command the command line could not read back, nor without a nominal example', () => {
    expect(command({ body: '{"reason":"a\\nb"}' })).toBeUndefined();
    expect(command({ body: 'not json' })).toBeUndefined();
    expect(command({ path: '/refunds' })).toBeUndefined();
    expect(command({ path: '/payments/%E0%A4%A/refunds' })).toBeUndefined();
    expect(command({ path: '/payments/-h/refunds' })).toBeUndefined();
    expect(callExample('acme-payments', { ...page(), trial: null })).toBeNull();
    expect(callExample('acme-payments', null)).toBeNull();
  });

  it.each<[string, Partial<ExampleRequest>, OperationField[]]>([
    ['a null', { body: '{"reason":null}' }, [field('reason')]],
    ['an empty list', { body: '{"tags":[]}' }, [field('tags', 'body', { kind: 'array', items: 'string' })]],
    ['a list with a null', { body: '{"tags":["a",null]}' }, [field('tags', 'body', { kind: 'array', items: 'string' })]],
    ['an empty object', { body: '{"billing":{}}' }, [field('billing', 'body', { kind: 'object' }), field('billing.city')]],
    ['a number with an exponent', { body: '{"rate":1e-7}' }, [field('rate', 'body', { kind: 'number' })]],
    ['a member the contract does not declare', { body: '{"other":1}' }, [field('reason')]],
    ['a member whose name holds a dot', { body: '{"a.b":1}' }, [field('a'), field('a.b')]],
    ['a query the contract does not declare', { query: 'page=2', body: '' }, []],
    ['a body that is a list', { body: '[1]' }, []],
    ['a cookie the contract requires', { body: '' }, [{ ...field('session', 'cookie'), required: true }]],
    ['one name in two places', { query: 'id=a', body: '{"id":"b"}' }, [field('id', 'query'), field('id')]],
    ['a required field left out', { body: '{}' }, [{ ...field('reason'), required: true }]]
  ])('gives no command for %s: it would not send the example', (_, request, fields) => {
    expect(command(request, fields)).toBeUndefined();
  });

  it('leaves out a member required by an object the example does not send', () => {
    const fields = [field('billing', 'body', { kind: 'object' }), { ...field('billing.city'), required: true }, field('reason')];
    expect(command({ body: '{"reason":"x"}' }, fields)).toBe('foundry call acme-payments refunds.create pay_31Fz9c --reason x');
    expect(command({ body: '{"billing":{"zip":"1"}}' }, [...fields, field('billing.zip')])).toBeUndefined();
  });

  it('quotes a value zsh would read as a command', () => {
    expect(command({ body: '{"reason":"=ls"}' })).toContain(`--reason '=ls'`);
  });

  it('gives the command without an answer when Foundry did not keep the one of the example', () => {
    expect(callExample('acme-payments', { ...page(), examples: null })?.answer).toBeNull();
  });
});

describe('the answer as the command line prints it', () => {
  it.each([
    ['200', '{"owner":{"name":"Ana"},"paid":true,"note":null,"items":[1,2]}', '200 · owner.name Ana · paid true · note null · items [2] (mock)'],
    ['204', '', '204 (mock)'],
    ['200', 'plain', '200 · plain (mock)'],
    ['200', '{"a":"\\u001b[2J\\u202e"}', '200 · a \\u001B[2J\\u202E (mock)'],
    ['200', '{"a":"\u{E0001}"}', '200 · a \\uDB40\\uDC01 (mock)']
  ])('%s %s', (status, body, line) => {
    expect(answerLine(status, body)).toBe(line);
  });
});

describe('how to read the answer of the command line (FR-503, AC-05)', () => {
  const label = (key: string) => `[${key}]`;

  it('gives the line by default and the document of --json, then what each exit code says', () => {
    expect(outputs(label)).toEqual([
      { name: '[ui.cli.output.line]', value: '[ui.cli.output.line.value]' }, { name: '[ui.cli.output.json]', value: '[ui.cli.output.json.value]' }]);
    expect(exitCodes(label)).toEqual(['0', '1', '2', '3'].map(code => ({ name: code, value: `[ui.cli.exit.${code}]` })));
    expect(benefits(label).map(fact => fact.name)).toEqual(['[ui.cli.brings.mock]', '[ui.cli.brings.one]', '[ui.cli.brings.discover]', '[ui.cli.brings.names]']);
  });
});

describe('the APIs the command line calls', () => {
  const api = (name: string, kind: 'team' | 'common' | 'unknown', protocol = 'REST', reviewed = 0, owners: string[] = []) =>
    ({ name, protocol, owner: { kind, teams: owners }, examples: { reviewed } }) as unknown as CatalogueApi;

  it('are the REST APIs a team owns; the page opens on the first with reviewed examples', async () => {
    const catalogue = vi.fn(async () => ({ apis: [api('common-api', 'common', 'REST', 5), api('events', 'team', 'EVENT', 5), api('a', 'team'), api('b', 'team', 'REST', 2)] }) as never);
    const { apis } = await readCallableApis({ catalogue });
    expect(apis.map(found => found.name)).toEqual(['a', 'b']);
    expect(firstApi(apis)).toBe('b');
    expect(firstApi(apis.slice(0, 1))).toBe('a');
    expect(firstApi([])).toBeNull();
  });

  it('count, for the person, those of their team spaces, an API of two of them once and none of another team or without owner', async () => {
    const catalogue = async () => ({ myTeams: ['checkout-team', 'loyalty-team'], apis: [
      api('a', 'team', 'REST', 0, ['checkout-team', 'loyalty-team']), api('b', 'team', 'REST', 0, ['orders-team', 'loyalty-team']),
      api('c', 'team', 'REST', 0, ['orders-team']), api('d', 'team', 'EVENT', 0, ['checkout-team']), api('e', 'common')
    ] }) as never;
    expect((await readCallableApis({ catalogue })).mine).toEqual({ count: 2, teams: ['checkout-team', 'loyalty-team'] });
    expect((await readCallableApis({ catalogue: async () => ({ apis: [api('a', 'team')] }) as never })).mine).toEqual({ count: 0, teams: [] });
  });

  it.each([
    [{ count: 9, teams: ['checkout-team', 'loyalty-team'] }, 'many(9, checkout-team and loyalty-team)'],
    [{ count: 1, teams: ['checkout-team'] }, 'one(1, checkout-team)'],
    [{ count: 0, teams: ['a', 'b', 'c'] }, 'many(0, a, b and c)'],
    [{ count: 0, teams: [] }, 'none()']
  ])('are told with each team space of the person: %o', (mine, value) => {
    const label = (key: string, ...given: unknown[]) => (key.endsWith('.and') ? 'and' : `${key.split('.').at(-1)}(${given.join(', ')})`);
    expect(origins(label, mine)[0]?.value).toBe(value);
    expect(origins(label, null)).toHaveLength(3);
  });

  it('open on the operation with the most reviewed examples', async () => {
    const found = { operations: [{ operation: 'x.get', key: 'GET /x', group: null }] } as never;
    await expect(readApi({ apiPage: async () => found }, 'a')).resolves.toEqual({ page: found, operation: 'x.get' });
  });
});
