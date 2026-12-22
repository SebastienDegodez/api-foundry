import { describe, expect, it, vi } from 'vitest';
import type { CatalogueApi, ExampleRequest, OperationField, OperationPage } from '../../shared/kernel/foundry';
import { answerLine, callExample, firstApi, readApi, readCallableApis } from './cli';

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
      answer: '201 refundId rf_7Hk2Qa · status ACCEPTED (mock)'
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

  it('gives the command without an answer when Foundry did not keep the one of the example', () => {
    expect(callExample('acme-payments', { ...page(), examples: null })?.answer).toBeNull();
  });
});

describe('the answer as the command line prints it', () => {
  it.each([
    ['200', '{"owner":{"name":"Ana"},"paid":true,"note":null,"items":[1,2]}', '200 owner.name Ana · paid true · note null · items [2] (mock)'],
    ['204', '', '204 (mock)'],
    ['200', 'plain', '200 plain (mock)'],
    ['200', '{"a":"\\u001b[2J\\u202e"}', '200 a \\u001B[2J\\u202E (mock)']
  ])('%s %s', (status, body, line) => {
    expect(answerLine(status, body)).toBe(line);
  });
});

describe('the APIs the command line calls', () => {
  const api = (name: string, kind: 'team' | 'common' | 'unknown', protocol = 'REST', reviewed = 0) =>
    ({ name, protocol, owner: { kind, teams: [] }, examples: { reviewed } }) as unknown as CatalogueApi;

  it('are the REST APIs a team owns; the page opens on the first with reviewed examples', async () => {
    const catalogue = vi.fn(async () => ({ apis: [api('common-api', 'common', 'REST', 5), api('events', 'team', 'EVENT', 5), api('a', 'team'), api('b', 'team', 'REST', 2)] }) as never);
    const apis = await readCallableApis({ catalogue });
    expect(apis.map(found => found.name)).toEqual(['a', 'b']);
    expect(firstApi(apis)).toBe('b');
    expect(firstApi(apis.slice(0, 1))).toBe('a');
    expect(firstApi([])).toBeNull();
  });

  it('open on the operation with the most reviewed examples', async () => {
    const found = { operations: [{ operation: 'x.get', key: 'GET /x', group: null }] } as never;
    await expect(readApi({ apiPage: async () => found }, 'a')).resolves.toEqual({ page: found, operation: 'x.get' });
  });
});
