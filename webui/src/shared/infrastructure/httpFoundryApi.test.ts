import { describe, expect, it } from 'vitest';
import { FoundryRefusal } from '../kernel/foundry';
import { httpFoundryApi } from './httpFoundryApi';
import { bearerToken } from './session';

type Call = { url: string; headers: Record<string, string> };

function fakeFetch(status: number, body: unknown, calls: Call[] = []): typeof fetch {
  return (async (url: string, init?: { headers: Record<string, string> }) => {
    calls.push({ url, headers: init?.headers ?? {} });
    return {
      ok: status >= 200 && status < 300,
      status,
      statusText: 'Conflict',
      json: async () => body
    };
  }) as unknown as typeof fetch;
}

// A refusal as Foundry answers it: an RFC 9457 problem with the reason and its parameters.
function aProblem(status: number, detail: string, reason: string, parameters: string[]) {
  return { title: 'Conflict', status, detail, reason, parameters };
}

describe('the HTTP adapter of Foundry', () => {
  it('asks each resource in the language of the person, with the bearer token of the session', async () => {
    const calls: Call[] = [];
    const api = httpFoundryApi({
      base: 'http://foundry', language: () => 'fr', token: async () => 'abc', fetch: fakeFetch(200, { entries: [] }, calls)
    });
    await api.messages();
    await api.decisions();
    await api.contractChanges();
    await api.consumerNotices();
    await api.microcksApis();
    await api.openProposals();
    await api.trafficCoverage();
    await api.trafficCounts();
    await api.proposalCoverage('a b/c');
    expect(calls.map(call => call.url)).toEqual(['http://foundry/api/messages', 'http://foundry/api/decisions',
      'http://foundry/api/contract-changes', 'http://foundry/api/consumer-notices', 'http://foundry/api/microcks/apis', 'http://foundry/api/proposals/open', 'http://foundry/api/traffic/coverage',
      'http://foundry/api/traffic/counts', 'http://foundry/api/proposals/a%20b%2Fc/coverage']);
    expect(calls[0]?.headers).toEqual({ Accept: 'application/json, application/problem+json', 'Accept-Language': 'fr', Authorization: 'Bearer abc' });
  });

  it('reads every page of a list that comes by pages, as one answer in the order of the pages', async () => {
    const asked: string[] = [];
    const tokensOf: Record<string, string[]> = { '': ['a', 'b'], '?page=2': ['c', 'd'], '?page=3': ['e'] };
    const paged = (async (url: string) => {
      asked.push(url);
      const query = url.slice('/api/my-tokens'.length);
      return { ok: true, status: 200, json: async () => ({ tokens: tokensOf[query], groupsReadAt: null, page: { number: 1, size: 2, total: 5 } }) };
    }) as unknown as typeof fetch;
    const tokens = await httpFoundryApi({ base: '', language: () => 'en', fetch: paged }).personalTokens();
    expect(tokens).toEqual({ tokens: ['a', 'b', 'c', 'd', 'e'], groupsReadAt: null });
    expect(asked).toEqual(['/api/my-tokens', '/api/my-tokens?page=2', '/api/my-tokens?page=3']);
  });

  it('keeps what the list is asked for on every page of it', async () => {
    const asked: string[] = [];
    const paged = (async (url: string) => {
      asked.push(url);
      return { ok: true, status: 200, json: async () => ({ entries: [url], page: { number: 1, size: 1, total: 2 } }) };
    }) as unknown as typeof fetch;
    const history = await httpFoundryApi({ base: '', language: () => 'en', fetch: paged }).decisions('p 1');
    expect(history).toEqual({ entries: ['/api/decisions?proposal=p%201', '/api/decisions?proposal=p%201&page=2'] });
    expect(asked).toEqual(['/api/decisions?proposal=p%201', '/api/decisions?proposal=p%201&page=2']);
  });

  it.each([0, 30])('asks one page alone when it holds the whole list (%i rows)', async total => {
    const calls: Call[] = [];
    await httpFoundryApi({ base: '', language: () => 'en', fetch: fakeFetch(200, { notices: [], page: { number: 1, size: 30, total } }, calls) }).consumerNotices();
    expect(calls).toHaveLength(1);
  });

  it("sends no bearer without a token, but X-CSRF, so that Foundry's session cookie signs the call in", async () => {
    const calls: Call[] = [];
    await httpFoundryApi({ base: '', language: () => 'en', fetch: fakeFetch(200, {}, calls) }).messages();
    expect(calls[0]?.headers).toEqual({ Accept: 'application/json, application/problem+json', 'Accept-Language': 'en', 'X-CSRF': '1' });
  });

  it('throws the refusal with the detail, reason and parameters of its problem', async () => {
    const api = httpFoundryApi({ base: '', language: () => 'en',
      fetch: fakeFetch(409, aProblem(409, 'Nope', 'proposal.closed', ['p1'])) });
    const refusal = await api.decisions().catch((error: unknown) => error);
    expect(refusal).toBeInstanceOf(FoundryRefusal);
    expect(refusal).toMatchObject({ message: 'Nope', reason: 'proposal.closed', parameters: ['p1'] });
  });

  it('falls back to the status text when the body is not JSON', async () => {
    const broken = (async () => ({ ok: false, statusText: 'Bad Gateway', json: async () => { throw new Error('html'); } })) as unknown as typeof fetch;
    const refusal = await httpFoundryApi({ base: '', language: () => 'en', fetch: broken }).decisions().catch((e: unknown) => e);
    expect(refusal).toMatchObject({ message: 'Bad Gateway', parameters: [] });
  });

  it('falls back to the status text for a problem without detail', async () => {
    const api = httpFoundryApi({ base: '', language: () => 'en', fetch: fakeFetch(409, { title: 'Conflict', status: 409 }) });
    const refusal = await api.decisions().catch((error: unknown) => error);
    expect(refusal).toMatchObject({ message: 'Conflict', reason: undefined, parameters: [] });
  });
});

type Sent = { url: string; method: string | undefined; body: FormData | undefined; headers: Record<string, string> };

function recordingFetch(body: unknown, sent: Sent[]): typeof fetch {
  return (async (url: string, init?: { method?: string; body?: FormData; headers: Record<string, string> }) => {
    sent.push({ url, method: init?.method, body: init?.body, headers: init?.headers ?? {} });
    return { ok: true, status: 200, statusText: 'OK', json: async () => body };
  }) as unknown as typeof fetch;
}

const entries = (form: FormData | undefined) =>
  [...(form?.entries() ?? [])].map(([name, value]) => [name, value instanceof File ? value.name : value]);
const feature = (name: string) => ({ file: new File(['Feature: x'], name), path: `features/${name}` });

describe('the paths and forms of the Generate screen', () => {
  const api = (sent: Sent[], body: unknown = {}) =>
    httpFoundryApi({ base: 'http://foundry', language: () => 'en', fetch: recordingFetch(body, sent) });

  it('reads the team space, the bindings of the flows and the consolidated contract of a flow', async () => {
    const sent: Sent[] = [];
    const foundry = api(sent);
    await foundry.teamSpace();
    await foundry.trafficBindings();
    await foundry.previewTrafficContract('orders svc');
    expect(sent.map(call => [call.method, call.url])).toEqual([
      [undefined, 'http://foundry/api/team-space'],
      [undefined, 'http://foundry/api/traffic/bindings'],
      [undefined, 'http://foundry/api/traffic/contracts?flow=orders%20svc']
    ]);
  });

  it('downloads the consolidated file only as previewed (its digest)', () => {
    expect(api([]).trafficContractFile('orders-svc', 'ab&c'))
      .toBe('http://foundry/api/traffic/contracts/file?flow=orders-svc&previewed=ab%26c');
  });

  it('reads the APIs of Microcks, those of events, of GraphQL and of gRPC too when asked', async () => {
    const sent: Sent[] = [];
    const foundry = api(sent);
    await foundry.microcksApis();
    await foundry.microcksApis(true);
    expect(sent.map(call => call.url)).toEqual(['http://foundry/api/microcks/apis', 'http://foundry/api/microcks/apis?events=true&graphql=true&grpc=true']);
  });

  it('reads the contract of an API of Microcks by its name and version, or of a file uploaded', async () => {
    const sent: Sent[] = [];
    const foundry = api(sent);
    await foundry.inspectImportedContract('Order API', '1.3/b');
    await foundry.inspectContractFile(new File(['openapi: 3.1.0'], 'claims-api-0.9.yaml'));
    expect(sent[0]?.url).toBe('http://foundry/api/microcks/apis/Order%20API/1.3%2Fb');
    expect([sent[1]?.method, sent[1]?.url]).toEqual(['POST', 'http://foundry/api/contracts']);
    expect(entries(sent[1]?.body)).toEqual([['contract', 'claims-api-0.9.yaml']]);
    // The browser writes the multipart boundary: no content type of its own.
    expect(sent[1]?.headers).not.toHaveProperty('Content-Type');
  });

  it('checks a feature file against the API chosen in Microcks, or against the file', async () => {
    const sent: Sent[] = [];
    const foundry = api(sent);
    await foundry.checkScenarioFile({ kind: 'imported', name: 'Order API', version: '1.3' }, feature('a.feature'));
    await foundry.checkScenarioFile({ kind: 'file', file: new File(['x'], 'claims-api-0.9.yaml') }, feature('c.feature'));
    expect([sent[0]?.method, sent[0]?.url]).toEqual(['POST', 'http://foundry/api/proposals/scenarios/check']);
    expect(entries(sent[0]?.body)).toEqual([['name', 'Order API'], ['version', '1.3'], ['feature', 'a.feature'],
      ['featurePath', 'features/a.feature']]);
    expect(entries(sent[1]?.body)).toEqual([['contract', 'claims-api-0.9.yaml'], ['feature', 'c.feature'],
      ['featurePath', 'features/c.feature']]);
  });

  it('sends the features with their paths, with the contract chosen in Microcks or the file', async () => {
    const sent: Sent[] = [];
    const foundry = api(sent);
    await foundry.generateFromScenarios({ kind: 'imported', name: 'Order API', version: '1.3' },
      [feature('a.feature'), feature('b.feature')]);
    await foundry.generateFromScenarios({ kind: 'file', file: new File(['x'], 'claims.yaml') }, [feature('a.feature')]);
    expect(sent[0]?.url).toBe('http://foundry/api/proposals/scenarios');
    expect(entries(sent[0]?.body)).toEqual([['name', 'Order API'], ['version', '1.3'], ['features', 'a.feature'],
      ['featurePaths', 'features/a.feature'], ['features', 'b.feature'], ['featurePaths', 'features/b.feature']]);
    expect(sent[0]?.body?.has('contract')).toBe(false);
    expect(entries(sent[1]?.body)).toEqual([['contract', 'claims.yaml'], ['features', 'a.feature'],
      ['featurePaths', 'features/a.feature']]);
    expect(sent[1]?.body?.has('name')).toBe(false);
  });

  it('generates from an API of Microcks at its own path, from a file at the other, with the techniques', async () => {
    const sent: Sent[] = [];
    const foundry = api(sent);
    await foundry.generate({ kind: 'imported', name: 'Claims API', version: '0.9' }, ['nominal', 'declared-error'], false);
    await foundry.generate({ kind: 'file', file: new File(['x'], 'claims.yaml') }, ['nominal'], false);
    expect(sent.map(call => [call.method, call.url])).toEqual([['POST', 'http://foundry/api/proposals/microcks'],
      ['POST', 'http://foundry/api/proposals']]);
    expect(entries(sent[0]?.body)).toEqual([['name', 'Claims API'], ['version', '0.9'], ['technique', 'nominal'],
      ['technique', 'declared-error']]);
    expect(entries(sent[1]?.body)).toEqual([['contract', 'claims.yaml'], ['technique', 'nominal']]);
  });

  it('asks the AI again with the same fields, once, at the same path', async () => {
    const sent: Sent[] = [];
    const contract = { kind: 'imported', name: 'Claims API', version: '0.9' } as const;
    await api(sent).generate(contract, ['nominal', 'declared-error'], true);
    expect(sent[0]?.url).toBe('http://foundry/api/proposals/microcks');
    expect(entries(sent[0]?.body)).toEqual([['name', 'Claims API'], ['version', '0.9'], ['technique', 'nominal'],
      ['technique', 'declared-error'], ['regenerateAi', 'true']]);
    expect(sent[0]?.body?.getAll('regenerateAi')).toEqual(['true']);
  });

  it('sends the bearer token with a form too', async () => {
    const sent: Sent[] = [];
    await httpFoundryApi({ base: '', language: () => 'fr', token: async () => 'abc', fetch: recordingFetch({}, sent) })
      .generate({ kind: 'imported', name: 'A', version: '1' }, [], false);
    expect(sent[0]?.headers).toEqual({ Accept: 'application/json, application/problem+json', 'Accept-Language': 'fr', Authorization: 'Bearer abc' });
  });

  it('throws the refusal of a form with its reason, to write it again in another language', async () => {
    const refusing = httpFoundryApi({ base: '', language: () => 'en',
      fetch: fakeFetch(403, aProblem(403, 'Not yours', 'ApiOwnedByAnotherTeam', ['Order API 1.3', 'shipping-team'])) });
    const refusal = await refusing.generate({ kind: 'imported', name: 'Order API', version: '1.3' }, [], false)
      .catch((error: unknown) => error);
    expect(refusal).toBeInstanceOf(FoundryRefusal);
    expect(refusal).toMatchObject({ reason: 'ApiOwnedByAnotherTeam', parameters: ['Order API 1.3', 'shipping-team'] });
  });
});

describe('the session of the person', () => {
  it('uses the token of the host function', async () => {
    expect(await bearerToken(() => 't', '')).toBe('t');
  });

  it('renews the token Microcks publishes, only inside Microcks', async () => {
    const renewed: number[] = [];
    const keycloak = { token: 'kc', updateToken: async (seconds: number) => { renewed.push(seconds); } };
    expect(await bearerToken(undefined, 'microcks', { keycloak })).toBe('kc');
    expect(renewed).toEqual([30]);
    expect(await bearerToken(undefined, '', { keycloak })).toBeNull();
  });

  it('keeps the token when Microcks cannot renew it', async () => {
    const keycloak = { token: 'old', updateToken: async () => { throw new Error('expired'); } };
    expect(await bearerToken(undefined, 'microcks', { keycloak })).toBe('old');
  });
});

describe('the Review resources of the HTTP adapter', () => {
  const item = { operation: 'POST /payments', itemName: '201 created' };
  const asked = async (call: (api: ReturnType<typeof httpFoundryApi>) => Promise<unknown>, body: unknown = {}) => {
    const sent: (Sent & { json: unknown })[] = [];
    const recording = (async (url: string, init?: { method?: string; body?: string; headers: Record<string, string> }) => {
      sent.push({ url, method: init?.method, body: undefined, headers: init?.headers ?? {}, json: init?.body ? JSON.parse(init.body) : undefined });
      return { ok: true, status: 200, statusText: 'OK', json: async () => body };
    }) as unknown as typeof fetch;
    await call(httpFoundryApi({ base: 'http://foundry', language: () => 'fr', token: async () => 'abc', fetch: recording }));
    return sent[0]!;
  };

  it('reads a proposal, the journal of one proposal and its automatic merge by their paths', async () => {
    expect((await asked(api => api.proposal('a b/c'))).url).toBe('http://foundry/api/proposals/a%20b%2Fc');
    expect((await asked(api => api.decisions('prop 1'))).url).toBe('http://foundry/api/decisions?proposal=prop%201');
    expect((await asked(api => api.automaticMerge('p1'))).url).toBe('http://foundry/api/proposals/p1/automatic-merge');
    expect((await asked(api => api.proposal('p1'))).method).toBeUndefined();
  });

  it('reads the delivered examples journal of the team space with a GET', async () => {
    const sent = await asked(api => api.deliveredExamples());
    expect(sent.url).toBe('http://foundry/api/delivered-examples');
    expect(sent.method).toBeUndefined();
  });

  it('lists the proposed contracts of the team space and reads one whole with a GET by its path', async () => {
    const listed = await asked(api => api.proposedContracts());
    expect([listed.url, listed.method]).toEqual(['http://foundry/api/proposed-contracts', undefined]);
    const read = await asked(api => api.proposedContract('a b/c'));
    expect([read.url, read.method]).toEqual(['http://foundry/api/proposed-contracts/a%20b%2Fc', undefined]);
  });

  it('lists the changes of contracts agents propose to the team space with a GET', async () => {
    const sent = await asked(api => api.contractEvolutions());
    expect([sent.url, sent.method]).toEqual(['http://foundry/api/contract-evolutions', undefined]);
  });

  it('accepts such a change with a bodiless POST, and rejects one with its reason, if any, as JSON (#551)', async () => {
    const accepted = await asked(api => api.acceptContractEvolution('a b/c'));
    expect(accepted).toMatchObject({ url: 'http://foundry/api/contract-evolutions/a%20b%2Fc/accept', method: 'POST', json: undefined });
    const rejected = await asked(api => api.rejectContractEvolution('e1', 'another API does it'));
    expect(rejected).toMatchObject({ url: 'http://foundry/api/contract-evolutions/e1/reject', method: 'POST', json: { reason: 'another API does it' } });
    expect((await asked(api => api.rejectContractEvolution('e1', ''))).json).toEqual({});
  });

  it('lists the changes the agents of the team space proposed with a GET (#551)', async () => {
    const sent = await asked(api => api.sentEvolutions());
    expect([sent.url, sent.method]).toEqual(['http://foundry/api/contract-evolutions/sent', undefined]);
  });

  it('accepts a proposed contract with a bodiless POST, and rejects one with its reason, if any, as JSON', async () => {
    const accepted = await asked(api => api.acceptProposedContract('c1'));
    expect(accepted).toMatchObject({ url: 'http://foundry/api/proposed-contracts/c1/accept', method: 'POST', json: undefined });
    const rejected = await asked(api => api.rejectProposedContract('c1', 'legacy'));
    expect(rejected).toMatchObject({ url: 'http://foundry/api/proposed-contracts/c1/reject', method: 'POST', json: { reason: 'legacy' } });
    expect((await asked(api => api.rejectProposedContract('c1'))).json).toEqual({});
  });

  it('accepts an item with a POST of its operation and name as JSON', async () => {
    const sent = await asked(api => api.acceptItem('p1', item));
    expect(sent.url).toBe('http://foundry/api/proposals/p1/items/accept');
    expect(sent.method).toBe('POST');
    expect(sent.json).toEqual(item);
    expect(sent.headers).toEqual({ Accept: 'application/json, application/problem+json', 'Accept-Language': 'fr', Authorization: 'Bearer abc', 'Content-Type': 'application/json' });
  });

  it('rejects an item with its reason', async () => {
    const sent = await asked(api => api.rejectItem('p1', item, 'amounts are not realistic'));
    expect(sent.url).toBe('http://foundry/api/proposals/p1/items/reject');
    expect(sent.json).toEqual({ ...item, reason: 'amounts are not realistic' });
  });

  it('corrects one value of an item, its path and its new value as JSON text', async () => {
    const sent = await asked(api => api.correctItem('p1', item, 'request.body.amount', '0.10'));
    expect(sent.url).toBe('http://foundry/api/proposals/p1/items/correct');
    expect(sent.json).toEqual({ ...item, path: 'request.body.amount', value: '0.10' });
  });

  it('asks what the contract says of a value typed, which changes nothing', async () => {
    const sent = await asked(api => api.validateValue('p1', item, 'request.body.amount', ''));
    expect(sent.url).toBe('http://foundry/api/proposals/p1/items/validation');
    expect(sent.json).toEqual({ ...item, path: 'request.body.amount', value: '' });
  });

  it('cancels the automatic acceptance of an item', async () => {
    const sent = await asked(api => api.cancelAcceptance('p1', item));
    expect(sent.url).toBe('http://foundry/api/proposals/p1/items/cancel-acceptance');
    expect(sent.json).toEqual(item);
  });

  it('approves a proposal with a POST without body, and tells where its archive is', async () => {
    const sent = await asked(api => api.approve('p1'));
    expect(sent).toMatchObject({ url: 'http://foundry/api/proposals/p1/approval', method: 'POST', json: undefined });
    expect(sent.headers['Content-Type']).toBeUndefined();
    expect(httpFoundryApi({ base: 'http://foundry', language: () => 'en' }).archiveUrl('p 1')).toBe('http://foundry/api/proposals/p%201/archive');
  });

  it('reads the preview and the description of the pull request of a proposal, and the repositories of the team space', async () => {
    expect((await asked(api => api.deliveryPreview('a b/c'))).url).toBe('http://foundry/api/proposals/a%20b%2Fc/preview');
    expect((await asked(api => api.pullRequestDescription('p1'))).url).toBe('http://foundry/api/proposals/p1/pull-request-description');
    expect((await asked(api => api.teamFolder())).url).toBe('http://foundry/api/team-folder');
    expect((await asked(api => api.teamFolder())).method).toBeUndefined();
  });

  it('rewrites the title and body of the pull request with a PUT of JSON', async () => {
    const sent = await asked(api => api.editPullRequestDescription('p1', { title: 'foundry: examples', body: 'Reviewed.' }));
    expect(sent).toMatchObject({ url: 'http://foundry/api/proposals/p1/pull-request-description', method: 'PUT' });
    expect(sent.json).toEqual({ title: 'foundry: examples', body: 'Reviewed.' });
    expect(sent.headers['Content-Type']).toBe('application/json');
  });

  it('opens the pull request with a POST of the forge, repository and base branch', async () => {
    const sent = await asked(api => api.openPullRequest('p1', { forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'main' }));
    expect(sent).toMatchObject({ url: 'http://foundry/api/proposals/p1/pull-request', method: 'POST' });
    expect(sent.json).toEqual({ forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'main' });
  });

  it('reads the zones of the Context screen from their resources, with a GET each', async () => {
    const urls = await Promise.all([
      asked(api => api.algorithms()), asked(api => api.auditRules()), asked(api => api.aiEngines()),
      asked(api => api.teamMemory()), asked(api => api.dictionaryProposals()), asked(api => api.teamSkills())
    ]);
    expect(urls.map(sent => sent.url)).toEqual(['http://foundry/api/algorithms', 'http://foundry/api/audits/rules',
      'http://foundry/api/ai-engines', 'http://foundry/api/team-memory', 'http://foundry/api/dictionary-proposals',
      'http://foundry/api/skills']);
    expect(urls.map(sent => sent.method)).toEqual([undefined, undefined, undefined, undefined, undefined, undefined]);
  });

  it('reads the AI providers and their usage of the Administration screen with a GET each, sending nothing but the session', async () => {
    const urls = await Promise.all([asked(api => api.aiProviders()), asked(api => api.aiUsage())]);
    expect(urls.map(sent => sent.url)).toEqual(['http://foundry/api/admin/ai-providers', 'http://foundry/api/admin/ai-usage']);
    expect(urls.map(sent => sent.method)).toEqual([undefined, undefined]);
    expect(urls.map(sent => sent.body)).toEqual([undefined, undefined]);
  });

  it('reads the SDK repositories with a GET and gives one with a PUT of its forge and its repository (EP-007)', async () => {
    const [all, ofApi, given] = await Promise.all([
      asked(api => api.sdkRepositories()), asked(api => api.apiSdkRepositories('acme payments')),
      asked(api => api.giveSdkRepository('acme payments', 'csharp', { forge: 'azure-devops', repository: 'contoso/Payments/acme-payments-sdk-dotnet' }))
    ]);
    expect([all.url, all.method]).toEqual(['http://foundry/api/admin/sdk-repositories', undefined]);
    expect([ofApi.url, ofApi.method]).toEqual(['http://foundry/api/portal/apis/acme%20payments/sdk-repositories', undefined]);
    expect(given).toMatchObject({ url: 'http://foundry/api/admin/sdk-repositories/acme%20payments/csharp', method: 'PUT' });
    expect(given.json).toEqual({ forge: 'azure-devops', repository: 'contoso/Payments/acme-payments-sdk-dotnet' });
  });

  it('reads the mocks of the partners and the sandbox repository with a GET, and declares one with a PUT (FR-604)', async () => {
    const [mocks, sandbox, declared] = await Promise.all([
      asked(api => api.partnerMocks('acme payments')), asked(api => api.sandboxRepository()), asked(api => api.declareSandboxRepository('acme-org/sandbox'))
    ]);
    expect([mocks.url, mocks.method]).toEqual(['http://foundry/api/portal/apis/acme%20payments/partner-mocks', undefined]);
    expect([sandbox.url, sandbox.method]).toEqual(['http://foundry/api/admin/sandbox-repository', undefined]);
    expect(declared).toMatchObject({ url: 'http://foundry/api/admin/sandbox-repository', method: 'PUT' });
    expect(declared.json).toEqual({ forge: 'github', repository: 'acme-org/sandbox' });
  });

  it('initialises the SDK repository of an API in a language with a POST without body (EP-007)', async () => {
    const sent = await asked(api => api.initialiseSdkRepository('acme payments', 'csharp'));
    expect(sent).toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/sdk-repositories/csharp/initialisation', method: 'POST', body: undefined });
  });

  it.each([
    [{ scope: 'all' as const, protocol: null }, 'http://foundry/api/portal/catalogue?scope=all'],
    [{ scope: 'mine' as const, protocol: null }, 'http://foundry/api/portal/catalogue?scope=mine'],
    [{ scope: 'common' as const, protocol: 'REST' }, 'http://foundry/api/portal/catalogue?scope=common&protocol=REST'],
    [{ scope: 'all' as const, protocol: null, state: 'without-contract' as const }, 'http://foundry/api/portal/catalogue?scope=all&state=without-contract'],
    [{ scope: 'mine' as const, protocol: 'REST', state: 'proposed' as const }, 'http://foundry/api/portal/catalogue?scope=mine&protocol=REST&state=proposed'],
    [{ scope: 'all' as const, protocol: null, state: 'divergences' as const }, 'http://foundry/api/portal/catalogue?scope=all&state=divergences'],
    [{ scope: 'all' as const, protocol: null, state: null }, 'http://foundry/api/portal/catalogue?scope=all'],
    [{ scope: 'mine' as const, protocol: 'REST', state: null, sort: 'verified' as const }, 'http://foundry/api/portal/catalogue?scope=mine&protocol=REST&sort=verified'],
    [{ scope: 'all' as const, protocol: null, state: 'divergences' as const, sort: 'name' as const }, 'http://foundry/api/portal/catalogue?scope=all&state=divergences&sort=name']
  ])('reads the catalogue of the portal under the filters %j with a GET, sending nothing but the session', async (filter, url) => {
    const sent = await asked(api => api.catalogue(filter));
    expect(sent).toMatchObject({ url, method: undefined, body: undefined });
  });

  it('reads the « Changements » page of an API by its name, escaped in the path, with a GET sending nothing but the session', async () => {
    const sent = await asked(api => api.apiChanges('acme payments/v2'));
    expect(sent).toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments%2Fv2/changes', method: undefined, body: undefined });
  });

  it('reads, declares and withdraws the subscriptions of the team to an API, its name and operation escaped', async () => {
    expect(await asked(api => api.apiSubscriptions('acme payments')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/subscriptions', method: undefined, body: undefined });
    expect(await asked(api => api.declareSubscription('acme payments', 'refunds.create')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/subscriptions', method: 'POST', json: { operation: 'refunds.create' } });
    expect(await asked(api => api.declareSubscription('acme payments', null)))
      .toMatchObject({ method: 'POST', json: { operation: null } });
    expect(await asked(api => api.withdrawSubscription('acme payments', 'POST /refunds')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/subscriptions?operation=POST%20%2Frefunds', method: 'DELETE', json: undefined });
    expect(await asked(api => api.withdrawSubscription('acme payments', null)))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/subscriptions', method: 'DELETE' });
  });

  it('reads the « Partenaires » tab of an API with a GET, opens it to a company with a PUT and closes it again with a DELETE', async () => {
    expect(await asked(api => api.partnerOpenings('acme payments')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/partners', method: undefined, body: undefined });
    expect(await asked(api => api.openToPartner('acme payments', 'lumen-bank')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/partners/lumen-bank', method: 'PUT' });
    expect(await asked(api => api.closeToPartner('acme payments', 'lumen-bank')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/partners/lumen-bank', method: 'DELETE', json: undefined });
    expect(await asked(api => api.confirmPartnerOpening('acme payments', 'lumen-bank')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/partners/lumen-bank/proposal', method: 'PUT' });
    expect(await asked(api => api.dismissPartnerOpening('acme payments', 'lumen-bank')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/partners/lumen-bank/proposal', method: 'DELETE', json: undefined });
  });

  it('masks a part of an API from the partners with a PUT, and searches the view of a partner with a GET (FR-602)', async () => {
    const move = { operation: 'POST /refunds', field: { place: 'body', status: null, path: 'note' }, masked: true };
    expect(await asked(api => api.maskFromPartners('acme payments', move)))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/partner-masks', method: 'PUT', json: move });
    expect(await asked(api => api.maskableParts('acme payments', 'POST /refunds')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments/partner-masks?operation=POST%20%2Frefunds', method: undefined });
    expect(await asked(api => api.searchPartnerCatalogue('GET /refunds')))
      .toMatchObject({ url: 'http://foundry/api/partner/search?q=GET%20%2Frefunds', method: undefined });
  });

  it("reads the openings of the team space's APIs to partner companies, for its journal, with a GET", async () => {
    expect(await asked(api => api.partnerDecisions())).toMatchObject({ url: 'http://foundry/api/partner-decisions', method: undefined, body: undefined });
  });

  it('reads the partner companies with a GET, declares, changes and withdraws one, and asks who may enter the portal at an address (FR-603)', async () => {
    const lumen = { name: 'Lumen Bank', issuer: 'https://login.lumenbank.example', administrator: 'marc.roy@lumenbank.example' };
    expect(await asked(api => api.partnerCompanies())).toMatchObject({ url: 'http://foundry/api/admin/partner-companies', method: undefined });
    const declared = await asked(api => api.declarePartnerCompany(lumen));
    expect(declared).toMatchObject({ url: 'http://foundry/api/admin/partner-companies', method: 'POST' });
    expect(declared.json).toEqual(lumen);
    const form = { ...lumen, address: 'lumen-group', revision: 'd1' };
    const changed = await asked(api => api.changePartnerCompany('lumen/bank', form));
    expect(changed).toMatchObject({ url: 'http://foundry/api/admin/partner-companies/lumen%2Fbank', method: 'PUT' });
    expect(changed.json).toEqual(form);
    expect(await asked(api => api.withdrawPartnerCompany('lumen-bank', 'd 1')))
      .toMatchObject({ url: 'http://foundry/api/admin/partner-companies/lumen-bank?revision=d%201', method: 'DELETE' });
    expect(await asked(api => api.partnerPortal('lumen/bank'))).toMatchObject({ url: 'http://foundry/api/partner/portals/lumen%2Fbank', method: undefined });
  });

  it('names the team space the person works in, when they belong to several, in every request', async () => {
    const named: (string | undefined)[] = [];
    const fetched = async (_: string, init: { headers: Record<string, string> }) => {
      named.push(init.headers['Foundry-Team-Space']);
      return { ok: true, status: 200, statusText: 'OK', headers: new Map(), json: async () => ({ spaces: [] }), text: async () => '' } as never;
    };
    for (const teamSpace of ['checkout-team', undefined]) {
      const api = httpFoundryApi({ base: '', language: () => 'en', teamSpace, fetch: fetched as never });
      await api.myTeamSpaces();
      await api.approve('prop-1');
    }
    expect(named).toEqual(['checkout-team', 'checkout-team', undefined, undefined]);
  });

  it('creates a team space with a POST and renames it with a PUT on its identifier (A2.2)', async () => {
    const created = await asked(api => api.createTeamSpace('paiements', 'Équipe Paiements'));
    expect(created).toMatchObject({ url: 'http://foundry/api/admin/team-spaces', method: 'POST' });
    expect(created.json).toEqual({ space: 'paiements', name: 'Équipe Paiements' });
    const renamed = await asked(api => api.renameTeamSpace('paiements', 'Paiements Europe'));
    expect(renamed).toMatchObject({ url: 'http://foundry/api/admin/team-spaces/paiements', method: 'PUT' });
    expect(renamed.json).toEqual({ name: 'Paiements Europe' });
  });

  it('reads the repositories of a team space with a GET, attaches one with a PUT and the spaces confirmed, detaches it with a DELETE and the losses confirmed (A2.8)', async () => {
    const repositories = 'http://foundry/api/admin/team-spaces/paiements/repositories';
    const [forge, repository] = ['azure-devops', 'contoso/Payments/order api'];
    expect(await asked(api => api.spaceRepositories('paiements'))).toMatchObject({ url: repositories, method: undefined });
    const attached = await asked(api => api.attachRepository('paiements', { forge, repository }, ['checkout']));
    expect(attached).toMatchObject({ url: repositories, method: 'PUT' });
    expect(attached.json).toEqual({ forge, repository, confirmed: ['checkout'] });
    const detached = await asked(api => api.detachRepository('paiements', { forge, repository }, ['lumen-bank:api-facture', 'nordia:api-facture']));
    expect(detached).toMatchObject({ url: `${repositories}?forge=azure-devops&repository=contoso%2FPayments%2Forder%20api`, method: 'DELETE' });
    expect(detached.json).toEqual({ confirmed: ['lumen-bank:api-facture', 'nordia:api-facture'] });
  });

  it('reads the assignments of the APIs with a GET, makes one with a PUT, withdraws it with a DELETE, each with the partners confirmed (A4.1)', async () => {
    const assignments = 'http://foundry/api/admin/api-assignments';
    expect(await asked(api => api.apiAssignments())).toMatchObject({ url: assignments, method: undefined });
    const assigned = await asked(api => api.assignApi('Payments & Refunds', 'paiements', ['lumen-bank']));
    expect(assigned).toMatchObject({ url: assignments, method: 'PUT' });
    expect(assigned.json).toEqual({ api: 'Payments & Refunds', space: 'paiements', confirmed: ['lumen-bank'] });
    const withdrawn = await asked(api => api.withdrawApiAssignment('Payments & Refunds', ['lumen-bank', 'nordia']));
    expect(withdrawn).toMatchObject({ url: `${assignments}?api=Payments%20%26%20Refunds`, method: 'DELETE' });
    expect(withdrawn.json).toEqual({ confirmed: ['lumen-bank', 'nordia'] });
  });

  it('reads the trusted forges with a GET, declares one with a POST, withdraws it with a DELETE (EP-007)', async () => {
    const forges = 'http://foundry/api/admin/trusted-forges';
    expect(await asked(api => api.trustedForges())).toMatchObject({ url: forges, method: undefined });
    const declared = await asked(api => api.declareForge('contoso', '7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913'));
    expect(declared).toMatchObject({ url: forges, method: 'POST' });
    expect(declared.json).toEqual({ name: 'contoso', organisation: '7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913' });
    expect(await asked(api => api.withdrawForge('7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913')))
      .toMatchObject({ url: `${forges}/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913`, method: 'DELETE', body: undefined });
  });

  it('reads the trusted pipelines with a GET, authorises one with a POST, revokes it with a DELETE (EP-007)', async () => {
    const pipelines = 'http://foundry/api/portal/apis/Payments%20%26%20Refunds/trusted-pipelines';
    expect(await asked(api => api.trustedPipelines())).toMatchObject({ url: 'http://foundry/api/admin/trusted-pipelines', method: undefined });
    expect(await asked(api => api.apiPipelines('Payments & Refunds'))).toMatchObject({ url: pipelines, method: undefined });
    const added = await asked(api => api.authorisePipeline('Payments & Refunds', 'payments-team/docs'));
    expect(added).toMatchObject({ url: pipelines, method: 'POST' });
    expect(added.json).toEqual({ repository: 'payments-team/docs' });
    expect(await asked(api => api.revokePipeline('Payments & Refunds', 'payments-team/docs')))
      .toMatchObject({ url: `${pipelines}/payments-team/docs`, method: 'DELETE', body: undefined });
    expect(await asked(api => api.revokePipeline('Payments & Refunds', 'contoso/Payments/sdk')))
      .toMatchObject({ url: `${pipelines}/contoso/Payments/sdk`, method: 'DELETE', body: undefined });
  });

  it('reads the personal tokens with a GET, creates one with a POST, nothing of it in the address (A6.1)', async () => {
    const tokens = 'http://foundry/api/my-tokens';
    expect(await asked(api => api.personalTokens())).toMatchObject({ url: tokens, method: undefined });
    const created = await asked(api => api.createPersonalToken({ name: 'poste de Karim', space: 'checkout', permission: 'reading', days: 30 }));
    expect(created).toMatchObject({ url: tokens, method: 'POST' });
    expect(created.json).toEqual({ name: 'poste de Karim', space: 'checkout', permission: 'reading', days: 30 });
  });

  it('reads the agents that wait with a GET, connects and refuses one with a POST, then asks where to sign in (A6.5)', async () => {
    const mine = 'http://foundry/api/my-agents';
    expect(await asked(api => api.waitingAgents())).toMatchObject({ url: `${mine}/waiting`, method: undefined });
    const connected = await asked(api => api.connectAgent({ client: 'claude-code', space: 'checkout', mayPropose: true }));
    expect(connected).toMatchObject({ url: `${mine}/connections`, method: 'POST' });
    expect(connected.json).toEqual({ client: 'claude-code', space: 'checkout', mayPropose: true });
    const refused = await asked(api => api.refuseAgent('claude-code'));
    expect(refused).toMatchObject({ url: `${mine}/refusals`, method: 'POST' });
    expect(refused.json).toEqual({ client: 'claude-code' });
    expect(await asked(api => api.agentSignIn('client_id=foundry-mcp&state=7')))
      .toMatchObject({ url: `${mine}/sign-in?request=client_id%3Dfoundry-mcp%26state%3D7`, method: undefined });
  });

  it('reads the spaces to join with a GET, asks with a POST, takes back with a DELETE, and answers a request with a POST (A2.10, A2.11)', async () => {
    const mine = 'http://foundry/api/my-join-requests';
    const waiting = 'http://foundry/api/admin/join-requests';
    expect(await asked(api => api.joinableSpaces())).toMatchObject({ url: mine, method: undefined });
    const request = await asked(api => api.askToJoin('paiements'));
    expect(request).toMatchObject({ url: mine, method: 'POST' });
    expect(request.json).toEqual({ space: 'paiements' });
    expect(await asked(api => api.withdrawJoinRequest('r/1'))).toMatchObject({ url: `${mine}/r%2F1`, method: 'DELETE', body: undefined });
    expect(await asked(api => api.joinRequests())).toMatchObject({ url: waiting, method: undefined });
    const accepted = await asked(api => api.acceptJoinRequest('r1', 'reader'));
    expect(accepted).toMatchObject({ url: `${waiting}/r1/acceptance`, method: 'POST' });
    expect(accepted.json).toEqual({ role: 'reader' });
    expect(await asked(api => api.refuseJoinRequest('r1'))).toMatchObject({ url: `${waiting}/r1/refusal`, method: 'POST' });
  });

  it('reads the claim of an API with a GET, claims with a POST, takes back with a DELETE, and answers a claim with a POST (A4.4, A4.5)', async () => {
    const mine = 'http://foundry/api/my-api-claims';
    const waiting = 'http://foundry/api/admin/api-claims';
    expect(await asked(api => api.apiClaim('Payments & Refunds'))).toMatchObject({ url: `${mine}?api=Payments%20%26%20Refunds`, method: undefined });
    const claimed = await asked(api => api.claimApi('Payments & Refunds'));
    expect(claimed).toMatchObject({ url: mine, method: 'POST' });
    expect(claimed.json).toEqual({ api: 'Payments & Refunds' });
    expect(await asked(api => api.withdrawApiClaim('c/1', 'Payments & Refunds'))).toMatchObject({ url: `${mine}/c%2F1?api=Payments%20%26%20Refunds`, method: 'DELETE', body: undefined });
    expect(await asked(api => api.apiClaims())).toMatchObject({ url: waiting, method: undefined });
    const validated = await asked(api => api.validateApiClaim('c/1', ['lumen-bank']));
    expect(validated).toMatchObject({ url: `${waiting}/c%2F1/validation`, method: 'POST' });
    expect(validated.json).toEqual({ confirmed: ['lumen-bank'] });
    expect(await asked(api => api.refuseApiClaim('c/1'))).toMatchObject({ url: `${waiting}/c%2F1/refusal`, method: 'POST' });
  });

  it('reads the claims of the other teams with a GET, validates one with a POST, and changes who validates with a PATCH (A4.6, A4.7)', async () => {
    const others = 'http://foundry/api/api-claims';
    const option = 'http://foundry/api/admin/api-claim-validation';
    expect(await asked(api => api.otherTeamClaims())).toMatchObject({ url: others, method: undefined });
    expect(await asked(api => api.validateOtherTeamClaim('c/1'))).toMatchObject({ url: `${others}/c%2F1/validation`, method: 'POST' });
    expect(await asked(api => api.otherTeamValidation())).toMatchObject({ url: option, method: undefined });
    const decided = await asked(api => api.decideOtherTeamValidation(false));
    expect(decided).toMatchObject({ url: option, method: 'PATCH' });
    expect(decided.json).toEqual({ active: false });
  });

  it('reads the deleted APIs with a GET, deletes one with a POST, restores it with a DELETE (A2.9)', async () => {
    const deleted = 'http://foundry/api/admin/deleted-apis';
    expect(await asked(api => api.apiDeletions())).toMatchObject({ url: deleted, method: undefined });
    const gone = await asked(api => api.deleteApi('Payments & Refunds', ['lumen-bank']));
    expect(gone).toMatchObject({ url: deleted, method: 'POST' });
    expect(gone.json).toEqual({ api: 'Payments & Refunds', confirmed: ['lumen-bank'] });
    const back = await asked(api => api.restoreApi('Payments & Refunds', ['lumen-bank']));
    expect(back).toMatchObject({ url: `${deleted}?api=Payments%20%26%20Refunds`, method: 'DELETE' });
    expect(back.json).toEqual({ confirmed: ['lumen-bank'] });
  });

  it('reads the archived team spaces with a GET, archives one with a POST, restores it with a DELETE, and reads the claims it closed (A2.2)', async () => {
    const archived = 'http://foundry/api/admin/archived-team-spaces';
    expect(await asked(api => api.spaceArchives())).toMatchObject({ url: archived, method: undefined });
    const closed = await asked(api => api.archiveSpace('livraison'));
    expect(closed).toMatchObject({ url: archived, method: 'POST' });
    expect(closed.json).toEqual({ space: 'livraison' });
    expect(await asked(api => api.restoreSpace('livraison'))).toMatchObject({ url: `${archived}?space=livraison`, method: 'DELETE', body: undefined });
    expect(await asked(api => api.closedApiClaims('Payments & Refunds'))).toMatchObject({ url: 'http://foundry/api/my-api-claims/closed?api=Payments%20%26%20Refunds', method: undefined });
  });

  it('reads the identity provider with a GET (A1.7)', async () => {
    expect(await asked(api => api.identityProvider())).toMatchObject({ url: 'http://foundry/api/admin/identity-provider', method: undefined });
  });

  it('reads what the instance allows its personal tokens with a GET, changes what is named alone with a PATCH (A6.2)', async () => {
    const policy = 'http://foundry/api/admin/personal-token-policy';
    expect(await asked(api => api.tokenPolicy())).toMatchObject({ url: policy, method: undefined });
    const changed = await asked(api => api.changeTokenPolicy({ longestDays: 30 }));
    expect(changed).toMatchObject({ url: policy, method: 'PATCH' });
    expect(changed.json).toEqual({ longestDays: 30 });
  });

  it('reads the tokens of a team space and of the instance with a GET, revokes one with a DELETE (A6.4)', async () => {
    expect(await asked(api => api.spaceTokens('payments-team'))).toMatchObject({ url: 'http://foundry/api/admin/team-spaces/payments-team/personal-tokens', method: undefined });
    expect(await asked(api => api.instanceTokens())).toMatchObject({ url: 'http://foundry/api/admin/personal-tokens', method: undefined });
    expect(await asked(api => api.revokePersonalToken('t1'))).toMatchObject({ url: 'http://foundry/api/personal-tokens/t1', method: 'DELETE', body: undefined });
  });

  it('reads the agents connected with a GET, changes one with a PATCH, disconnects it with a DELETE (A6.10)', async () => {
    expect(await asked(api => api.myAgents())).toMatchObject({ url: 'http://foundry/api/my-agents', method: undefined });
    expect(await asked(api => api.instanceAgents())).toMatchObject({ url: 'http://foundry/api/admin/agents', method: undefined });
    const changed = await asked(api => api.letAgentPropose('k.a1', false));
    expect(changed).toMatchObject({ url: 'http://foundry/api/agents/k.a1', method: 'PATCH' });
    expect(changed.json).toEqual({ mayPropose: false });
    expect(await asked(api => api.agentHistory('k.a1', 2))).toMatchObject({ url: 'http://foundry/api/agents/k.a1/calls?page=2', method: undefined });
    expect(await asked(api => api.disconnectAgent('k.a1'))).toMatchObject({ url: 'http://foundry/api/agents/k.a1', method: 'DELETE', body: undefined });
  });

  it('reads the team spaces and the roles of one with a GET, gives a role with a PUT, withdraws it with a DELETE (A2.2)', async () => {
    const roles = 'http://foundry/api/admin/team-spaces/payments-team/roles';
    expect(await asked(api => api.teamSpaces())).toMatchObject({ url: 'http://foundry/api/admin/team-spaces', method: undefined });
    expect(await asked(api => api.spaceRoles('payments-team'))).toMatchObject({ url: roles, method: undefined });
    const given = await asked(api => api.giveRole('payments-team', { kind: 'person', name: 'karim@acme.example' }, 'reader'));
    expect(given).toMatchObject({ url: roles, method: 'PUT' });
    expect(given.json).toEqual({ kind: 'person', name: 'karim@acme.example', role: 'reader' });
    expect(await asked(api => api.withdrawRole('payments-team', { kind: 'group', name: 'acme/audit' })))
      .toMatchObject({ url: `${roles}?kind=group&name=acme%2Faudit`, method: 'DELETE', body: undefined });
  });

  it('reads the rights on single APIs and why each one has theirs with a GET, gives one with a PUT, withdraws it with a DELETE (A2.2)', async () => {
    const rights = 'http://foundry/api/admin/team-spaces/payments-team/api-rights';
    const karim = { kind: 'person', name: 'karim@acme.example' } as const;
    expect(await asked(api => api.apiRights('payments-team'))).toMatchObject({ url: rights, method: undefined });
    expect(await asked(api => api.explainedApiRights('payments-team', 'Order API'))).toMatchObject({ url: `${rights}/explained?api=Order%20API`, method: undefined });
    const given = await asked(api => api.giveApiRight('payments-team', karim, 'Order API', 'modify'));
    expect(given).toMatchObject({ url: rights, method: 'PUT' });
    expect(given.json).toEqual({ ...karim, api: 'Order API', right: 'modify' });
    expect(await asked(api => api.withdrawApiRight('payments-team', karim, 'Order API')))
      .toMatchObject({ url: `${rights}?kind=person&name=karim%40acme.example&api=Order%20API`, method: 'DELETE', body: undefined });
  });

  it('reads the « Portail partenaires » of the company of the person, and one of its APIs, with a GET', async () => {
    expect(await asked(api => api.partnerCatalogue())).toMatchObject({ url: 'http://foundry/api/partner/catalogue', method: undefined, body: undefined });
    expect(await asked(api => api.partnerApi('acme payments'))).toMatchObject({ url: 'http://foundry/api/partner/apis/acme%20payments', method: undefined });
    expect(await asked(api => api.partnerChanges('acme payments')))
      .toMatchObject({ url: 'http://foundry/api/partner/apis/acme%20payments/changes', method: undefined });
    expect(await asked(api => api.partnerOperation('acme payments', 'refunds create')))
      .toMatchObject({ url: 'http://foundry/api/partner/apis/acme%20payments/operations/refunds%20create', method: undefined });
  });

  it('reads the page « Connecter un agent » with a GET sending nothing but the session, and gives the index of the catalogue for agents', async () => {
    const sent = await asked(api => api.agentConnection());
    expect(sent).toMatchObject({ url: 'http://foundry/api/portal/agents', method: undefined, body: undefined });
    expect(httpFoundryApi({ base: 'http://foundry', language: () => 'en' }).catalogueIndexUrl()).toBe('http://foundry/llms.txt');
  });

  it('reads the review and the published migration guides of an API, accepts a guide with its explanation and rejects one with a POST without body', async () => {
    const base = 'http://foundry/api/portal/apis/acme%20payments%2Fv2/migration-guides';
    expect(await asked(api => api.migrationGuideReview('acme payments/v2'))).toMatchObject({ url: `${base}/review`, method: undefined, body: undefined });
    expect(await asked(api => api.publishedMigrationGuides('acme payments/v2'))).toMatchObject({ url: base, method: undefined, body: undefined });
    expect(await asked(api => api.acceptMigrationGuide('acme payments/v2', 'a/b', '« reason » est obligatoire.')))
      .toMatchObject({ url: `${base}/a%2Fb/accept`, method: 'POST', json: { explanation: '« reason » est obligatoire.' } });
    expect(await asked(api => api.rejectMigrationGuide('acme payments/v2', '3f9c'))).toMatchObject({ url: `${base}/3f9c/reject`, method: 'POST', json: undefined });
  });

  it('reads the « Calendrier » panel of an API with a GET, and announces the day its old version stays served until with a POST of the version and the day', async () => {
    const base = 'http://foundry/api/portal/apis/acme%20payments%2Fv2/calendar';
    expect(await asked(api => api.apiCalendar('acme payments/v2'))).toMatchObject({ url: base, method: undefined, body: undefined });
    expect(await asked(api => api.announceServiceEnd('acme payments/v2', '2.4.1', '2027-07-31')))
      .toMatchObject({ url: `${base}/service-end`, method: 'POST', json: { version: '2.4.1', servedUntil: '2027-07-31' } });
    expect(await asked(api => api.teamMigrations('acme payments/v2'))).toMatchObject({ url: `${base}/migrations`, method: undefined, body: undefined });
  });

  it('reads the points of the contract of an API with a GET', async () => {
    expect(await asked(api => api.scoring('acme payments/v2')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments%2Fv2/scoring', method: undefined, body: undefined });
    expect(await asked(api => api.restartScoring('acme payments/v2')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments%2Fv2/scoring/restart', method: 'POST', body: undefined });
    expect(await asked(api => api.contractScore('acme payments/v2')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments%2Fv2/score', method: undefined, body: undefined });
  });

  it('reads what the contracts lack for an agent, page after page', async () => {
    const findings = [{ apiName: 'Payments', apiVersion: '1.0', criterion: 'permitted-values', count: 1, places: ['Payment › status'] }];
    expect(await asked(api => api.agentFindings())).toMatchObject({ url: 'http://foundry/api/agent-findings', method: undefined, body: undefined });
    expect(await httpFoundryApi({ base: 'http://foundry', language: () => 'en', fetch: async () => Response.json({ findings }) }).agentFindings()).toEqual(findings);
  });

  it('reads no points from an answer without content', async () => {
    const score = { version: '1.0', scoredAt: '2026-12-27T09:00:00Z', agents: { earned: 26, possible: 55, criteria: null }, humans: { earned: 25, possible: 60, criteria: null } };
    const reading = (answer: Response) => httpFoundryApi({ base: 'http://foundry', language: () => 'en', fetch: async () => answer }).contractScore('claims-api');
    expect(await reading(new Response(null, { status: 204 }))).toBeNull();
    expect(await reading(Response.json(score))).toEqual(score);
  });

  it('reads what Foundry and Microcks add to an API with a GET, zero included, and nothing from an answer without content', async () => {
    expect(await asked(api => api.contribution('acme payments/v2')))
      .toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments%2Fv2/contribution', method: undefined, body: undefined });
    const reading = (answer: Response) => httpFoundryApi({ base: 'http://foundry', language: () => 'en', fetch: async () => answer }).contribution('claims-api');
    expect(await reading(new Response(null, { status: 204 }))).toBeNull();
    expect(await reading(Response.json({ earned: 0, possible: 40, needs: null, trafficComparedAt: null }))).toEqual({ earned: 0, possible: 40, needs: null, trafficComparedAt: null });
  });

  it('reads the guides of an API and one of them with a GET, each name escaped in its address', async () => {
    const base = 'http://foundry/api/portal/apis/acme%20payments%2Fv2/guides';
    expect(await asked(api => api.apiGuides('acme payments/v2'))).toMatchObject({ url: base, method: undefined, body: undefined });
    expect(await asked(api => api.apiGuide('acme payments/v2', '01 début?.md'))).toMatchObject({ url: `${base}/01%20d%C3%A9but%3F.md/text`, method: undefined, body: undefined });
  });

  it('reads the card of the agent of an API with a GET', async () => {
    expect(await asked(api => api.apiAgentCard('acme payments/v2'))).toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments%2Fv2/agent-card', method: undefined, body: undefined });
  });

  it('reads who may read an API with a GET, and sends the choice of its owner team with a PUT of the visibility', async () => {
    const base = 'http://foundry/api/portal/apis/acme%20payments%2Fv2/visibility';
    expect(await asked(api => api.apiVisibility('acme payments/v2'))).toMatchObject({ url: base, method: undefined, body: undefined });
    expect(await asked(api => api.chooseVisibility('acme payments/v2', 'private'))).toMatchObject({ url: base, method: 'PUT', json: { visibility: 'private' } });
  });

  it('reads the recette address of an API with a GET, declares it with a PUT of the address and withdraws it with a DELETE', async () => {
    const base = 'http://foundry/api/portal/apis/acme%20payments%2Fv2/recette';
    expect(await asked(api => api.apiRecette('acme payments/v2'))).toMatchObject({ url: base, method: undefined, body: undefined });
    expect(await asked(api => api.declareRecette('acme payments/v2', 'https://recette.example')))
      .toMatchObject({ url: base, method: 'PUT', json: { address: 'https://recette.example' } });
    expect(await asked(api => api.withdrawRecette('acme payments/v2'))).toMatchObject({ url: base, method: 'DELETE', json: undefined });
  });

  it('reads the client generator the « SDK » panel names, with a GET sending nothing but the session', async () => {
    expect(await asked(api => api.clientGenerator())).toMatchObject({ url: 'http://foundry/api/portal/client-generator', method: undefined, body: undefined });
  });

  it('reads the page of an API and of one of its operations, each name escaped in the path, with a GET sending nothing but the session', async () => {
    const api = await asked(foundry => foundry.apiPage('acme payments/v2'));
    expect(api).toMatchObject({ url: 'http://foundry/api/portal/apis/acme%20payments%2Fv2/operations', method: undefined, body: undefined });
    const operation = await asked(foundry => foundry.operationPage('acme-payments', 'GET /health'));
    expect(operation).toMatchObject({ url: 'http://foundry/api/portal/apis/acme-payments/operations/GET%20%2Fhealth', method: undefined, body: undefined });
    const channel = await asked(foundry => foundry.eventChannel('orders events', 'SUBSCRIBE orders/created'));
    expect(channel).toMatchObject({ url: 'http://foundry/api/portal/apis/orders%20events/channels?operation=SUBSCRIBE%20orders%2Fcreated', method: undefined, body: undefined });
    const operations = await asked(foundry => foundry.graphQlOperations('films graph'));
    expect(operations).toMatchObject({ url: 'http://foundry/api/portal/apis/films%20graph/graphql', method: undefined, body: undefined });
    const query = await asked(foundry => foundry.graphQlOperation('films graph', 'QUERY film'));
    expect(query).toMatchObject({ url: 'http://foundry/api/portal/apis/films%20graph/graphql/operation?operation=QUERY%20film', method: undefined, body: undefined });
    const methods = await asked(foundry => foundry.grpcMethods('acme.v1/Refunds'));
    expect(methods).toMatchObject({ url: 'http://foundry/api/portal/apis/acme.v1%2FRefunds/grpc', method: undefined, body: undefined });
    const method = await asked(foundry => foundry.grpcMethod('acme.v1/Refunds', 'Create&Refund'));
    expect(method).toMatchObject({ url: 'http://foundry/api/portal/apis/acme.v1%2FRefunds/grpc/method?method=Create%26Refund', method: undefined, body: undefined });
  });

  it('searches the catalogue with the text typed, escaped in the query, with a GET sending nothing but the session', async () => {
    const sent = await asked(api => api.searchCatalogue('refund id/é&x'));
    expect(sent).toMatchObject({ url: 'http://foundry/api/portal/search?q=refund%20id%2F%C3%A9%26x', method: undefined, body: undefined });
  });

  it('reads the proposed contract of an API by its name, escaped in the path, with a GET sending nothing but the session', async () => {
    const sent = await asked(api => api.proposedApiContract('loyalty points/v1'));
    expect(sent).toMatchObject({ url: 'http://foundry/api/portal/apis/loyalty%20points%2Fv1/proposed-contract', method: undefined, body: undefined });
  });

  it('discards a learned value and a value seen in traffic with a POST of its field and value', async () => {
    const learned = await asked(api => api.discardLearnedValue('customer.id', 'CUS-20931'));
    expect(learned).toMatchObject({ url: 'http://foundry/api/team-memory/discard', method: 'POST' });
    expect(learned.json).toEqual({ field: 'customer.id', value: 'CUS-20931' });
    const observed = await asked(api => api.discardObservedValue('order.status', 'SHIPPED'));
    expect(observed).toMatchObject({ url: 'http://foundry/api/dictionary-proposals/discard', method: 'POST' });
    expect(observed.json).toEqual({ field: 'order.status', value: 'SHIPPED' });
  });

  it.each([
    ['a dictionary', { kind: 'dictionary', name: 'order status.csv', text: 'PENDING\nSHIPPED' } as const,
      '/api/team-folder/dictionaries/order%20status.csv', { text: 'PENDING\nSHIPPED' }],
    ['the confidence threshold', { kind: 'threshold', threshold: '0.90' } as const,
      '/api/team-folder/confidence-threshold', { threshold: '0.90' }],
    ['a learned value', { kind: 'memory', field: 'customer.id', value: 'CUS-20931' } as const,
      '/api/team-folder/memory', { field: 'customer.id', value: 'CUS-20931' }],
    ['a value seen in traffic', { kind: 'observed', field: 'order.status', value: 'SHIPPED' } as const,
      '/api/team-folder/dictionary-value', { field: 'order.status', value: 'SHIPPED' }]
  ])('previews %s as the pull request it would open, then opens it onto the repository and base branch', async (_name, edit, path, body) => {
    const previewed = await asked(api => api.previewTeamFolderChange(edit));
    expect(previewed).toMatchObject({ url: `http://foundry${path}/preview`, method: 'POST' });
    expect(previewed.json).toEqual(body);
    const opened = await asked(api => api.openTeamFolderChange(edit, { forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'develop' }));
    expect(opened).toMatchObject({ url: `http://foundry${path}/pull-request`, method: 'POST' });
    expect(opened.json).toEqual({ ...body, forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'develop' });
  });
});

describe('the resources of the Sources screen', () => {
  const asked = async (call: (api: ReturnType<typeof httpFoundryApi>) => Promise<unknown>) => {
    const sent: { url: string; method: string | undefined; body: unknown; headers: Record<string, string> }[] = [];
    const recording = (async (url: string, init?: { method?: string; body?: unknown; headers: Record<string, string> }) => {
      sent.push({ url, method: init?.method, body: init?.body, headers: init?.headers ?? {} });
      return { ok: true, status: 200, statusText: 'OK', json: async () => ({}) };
    }) as unknown as typeof fetch;
    await call(httpFoundryApi({ base: 'http://foundry', language: () => 'fr', token: async () => 'abc', fetch: recording }));
    return sent[0]!;
  };

  it('reads the listener, the candidates, the patterns and the contract sources with a GET each', async () => {
    const urls: string[] = [];
    const methods: (string | undefined)[] = [];
    const reading = (async (url: string, init?: { method?: string }) => {
      urls.push(url);
      methods.push(init?.method);
      return { ok: true, status: 200, statusText: 'OK', json: async () => ({}) };
    }) as unknown as typeof fetch;
    const api = httpFoundryApi({ base: 'http://foundry', language: () => 'en', fetch: reading });
    await api.trafficListener();
    await api.trafficCandidates();
    await api.pathPatterns();
    await api.contractSources();
    expect(urls).toEqual(['http://foundry/api/traffic', 'http://foundry/api/traffic/candidates',
      'http://foundry/api/traffic/path-patterns', 'http://foundry/api/contracts/sources']);
    expect(methods).toEqual([undefined, undefined, undefined, undefined]);
  });

  it('opens the candidates of an API with a POST of its name and version as JSON', async () => {
    const sent = await asked(api => api.openTrafficCandidates('Acme Payments API', '1.0.0'));
    expect(sent).toMatchObject({ url: 'http://foundry/api/traffic/candidates', method: 'POST' });
    expect(JSON.parse(sent.body as string)).toEqual({ apiName: 'Acme Payments API', apiVersion: '1.0.0' });
    expect(sent.headers['Content-Type']).toBe('application/json');
  });

  it('posts a HAR file as it is, as a stream of bytes with the session (E2.17)', async () => {
    const file = new Blob(['{"log":{"entries":[]}}']);
    const sent = await asked(api => api.importHar(file));
    expect(sent).toMatchObject({ url: 'http://foundry/api/traffic/har', method: 'POST', body: file });
    expect(sent.headers).toEqual({
      Accept: 'application/json, application/problem+json', 'Accept-Language': 'fr', Authorization: 'Bearer abc', 'Content-Type': 'application/octet-stream'
    });
  });

  it('sends the file of a partner company as it is, to import it (FR-601)', async () => {
    const file = new Blob(['{}']);
    const sent = await asked(api => api.importPartnerCompany(file));
    expect([sent.method, sent.url, sent.body]).toEqual(['POST', 'http://foundry/api/admin/partner-companies/import', file]);
  });

  it('confirms and corrects the pattern as listed with a POST of JSON', async () => {
    const confirmed = await asked(api => api.confirmPathPattern('/carts/{cartId}'));
    expect(confirmed).toMatchObject({ url: 'http://foundry/api/traffic/path-patterns/confirmation', method: 'POST' });
    expect(JSON.parse(confirmed.body as string)).toEqual({ pattern: '/carts/{cartId}' });
    const corrected = await asked(api => api.correctPathPattern('/orders/{orderId}', '/orders/history'));
    expect(corrected).toMatchObject({ url: 'http://foundry/api/traffic/path-patterns/correction', method: 'POST' });
    expect(JSON.parse(corrected.body as string)).toEqual({ pattern: '/orders/{orderId}', corrected: '/orders/history' });
  });
});

describe('the resources of the Settings screen', () => {
  const asked = async (call: (api: ReturnType<typeof httpFoundryApi>) => Promise<unknown>) => {
    const sent: { url: string; method: string | undefined; json: unknown }[] = [];
    const recording = (async (url: string, init?: { method?: string; body?: string }) => {
      sent.push({ url, method: init?.method, json: init?.body ? JSON.parse(init.body) : undefined });
      return { ok: true, status: 200, statusText: 'OK', json: async () => ({}) };
    }) as unknown as typeof fetch;
    await call(httpFoundryApi({ base: 'http://foundry', language: () => 'en', fetch: recording }));
    return sent[0]!;
  };

  it('reads the settings of the space, the follow-up of divergences, the Microcks connection and the storage with a GET each', async () => {
    const urls = await Promise.all([
      asked(api => api.spaceSettings()), asked(api => api.divergenceFollowUps()), asked(api => api.microcksConnection()), asked(api => api.storageConnection())
    ]);
    expect(urls.map(sent => sent.url)).toEqual(['http://foundry/api/team-folder/settings',
      'http://foundry/api/traffic/divergences/follow-ups', 'http://foundry/api/microcks/connection', 'http://foundry/api/storage/connection']);
    expect(urls.map(sent => sent.method)).toEqual([undefined, undefined, undefined, undefined]);
  });

  it('previews the changed settings with a POST of only what changed, then opens the pull request onto the repository and base branch', async () => {
    const previewed = await asked(api => api.previewSpaceSettings({ retentionDays: '14' }));
    expect(previewed).toMatchObject({ url: 'http://foundry/api/team-folder/settings/preview', method: 'POST' });
    expect(previewed.json).toEqual({ retentionDays: '14' });
    const opened = await asked(api =>
      api.openSpaceSettings({ language: 'fr', retentionDays: '14' }, { forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'develop' }));
    expect(opened).toMatchObject({ url: 'http://foundry/api/team-folder/settings/pull-request', method: 'POST' });
    expect(opened.json).toEqual({ language: 'fr', retentionDays: '14', forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'develop' });
  });
});

describe('the resources of the Quality screen', () => {
  const asked = async (call: (api: ReturnType<typeof httpFoundryApi>) => Promise<unknown>) => {
    const sent: { url: string; method: string | undefined; body: string | undefined }[] = [];
    const recording = (async (url: string, init?: { method?: string; body?: string }) => {
      sent.push({ url, method: init?.method, body: init?.body });
      return { ok: true, status: 200, statusText: 'OK', json: async () => ({}) };
    }) as unknown as typeof fetch;
    const api = httpFoundryApi({ base: 'http://foundry', language: () => 'en', fetch: recording });
    await call(api);
    return sent[0]!;
  };
  const key = 'microcks:Order API-1.3.yaml';

  it('reads the audits with a GET and runs them again with a POST without body', async () => {
    expect(await asked(api => api.auditOverview())).toEqual({ url: 'http://foundry/api/audits', method: undefined, body: undefined });
    expect(await asked(api => api.runAudit())).toEqual({ url: 'http://foundry/api/audits', method: 'POST', body: undefined });
  });

  it('asks the findings and the correction of one contract by its key, and tells where its SARIF report is', async () => {
    expect((await asked(api => api.contractAudit(key))).url).toBe('http://foundry/api/audits/findings?contract=microcks%3AOrder%20API-1.3.yaml');
    expect((await asked(api => api.contractCorrection('git:contracts/order-api.yaml'))).url)
      .toBe('http://foundry/api/audits/correction?contract=git%3Acontracts%2Forder-api.yaml');
    const api = httpFoundryApi({ base: 'http://foundry', language: () => 'en' });
    expect(api.contractUrl('acme rates')).toBe('http://foundry/api/portal/apis/acme%20rates/contract');
    expect(api.sarifUrl('git:contracts/order-api.yaml')).toBe('http://foundry/api/audits/sarif?contract=git%3Acontracts%2Forder-api.yaml');
  });

  it('opens the pull request of the patch the preview showed with a POST naming its contract and digest', async () => {
    expect(await asked(api => api.openContractCorrection('git:openapi.yaml', '3bf0')))
      .toEqual({ url: 'http://foundry/api/audits/correction/pull-request?contract=git%3Aopenapi.yaml&digest=3bf0', method: 'POST', body: undefined });
  });
});

describe('the resources of the Traffic screen', () => {
  const asked = async (call: (api: ReturnType<typeof httpFoundryApi>) => Promise<unknown>) => {
    const sent: { url: string; method: string | undefined; json: unknown }[] = [];
    const recording = (async (url: string, init?: { method?: string; body?: string }) => {
      sent.push({ url, method: init?.method, json: init?.body ? JSON.parse(init.body) : undefined });
      return { ok: true, status: 200, statusText: 'OK', json: async () => ({}) };
    }) as unknown as typeof fetch;
    await call(httpFoundryApi({ base: 'http://foundry', language: () => 'en', fetch: recording }));
    return sent[0]!;
  };
  const divergence = { apiName: 'Order API', apiVersion: '1.3', operation: 'POST /orders', part: 'request', location: 'body', field: 'customer.email', rule: 'required-field-absent' };

  it('reads the field-level divergences with a GET', async () => {
    expect(await asked(api => api.fieldDivergences())).toEqual({ url: 'http://foundry/api/traffic/divergences', method: undefined, json: undefined });
  });

  it('sends the choice about one divergence as a POST naming the divergence as Foundry listed it', async () => {
    expect(await asked(api => api.decideDivergence(divergence, 'implementation-suspect')))
      .toEqual({ url: 'http://foundry/api/traffic/divergences/decisions', method: 'POST', json: { ...divergence, choice: 'implementation-suspect' } });
  });

  it('asks the Microcks test of an operation and the update of a contract by the API and version, encoded', async () => {
    expect((await asked(api => api.divergenceTestProposal('Order API', '1.3', 'GET /orders/{id}'))).url)
      .toBe('http://foundry/api/traffic/divergences/test-proposal?api=Order%20API&version=1.3&operation=GET%20%2Forders%2F%7Bid%7D');
    expect((await asked(api => api.divergenceContractUpdate('Order API', '1.3'))).url)
      .toBe('http://foundry/api/traffic/divergences/contract-update?api=Order%20API&version=1.3');
  });

  it('opens the pull request of the update the preview showed with a POST naming its API, version and digest', async () => {
    expect(await asked(api => api.openDivergenceContractUpdate({ apiName: 'Order API', apiVersion: '1.3', digest: 'a/b' })))
      .toEqual({ url: 'http://foundry/api/traffic/divergences/contract-update/pull-request?api=Order%20API&version=1.3&digest=a%2Fb', method: 'POST', json: undefined });
  });
});

describe('the paths and forms of the Workflows screen', () => {
  const contract = new File(['openapi: 3.0.3'], 'order-api-1.3.yaml');
  const arazzo = new File(['arazzo: 1.0.1'], 'place-and-pay.arazzo.yaml');
  const gherkin = { contract, features: [feature('order-flow.feature')] };
  const traffic = { contract, correlation: { header: 'x-correlation-id', traceFallback: false } };
  const api = (sent: Sent[], body: unknown = {}) =>
    httpFoundryApi({ base: 'http://foundry', language: () => 'en', fetch: recordingFetch(body, sent) });

  it('previews the workflows of the contract and of each feature with its path, the features optional', async () => {
    const sent: Sent[] = [];
    const foundry = api(sent);
    await foundry.previewScenarioWorkflows(gherkin);
    await foundry.previewScenarioWorkflows({ contract, features: [] });
    expect([sent[0]?.method, sent[0]?.url]).toEqual(['POST', 'http://foundry/api/workflows/scenarios']);
    expect(entries(sent[0]?.body)).toEqual([['contract', 'order-api-1.3.yaml'], ['features', 'order-flow.feature'],
      ['featurePaths', 'features/order-flow.feature']]);
    expect(entries(sent[1]?.body)).toEqual([['contract', 'order-api-1.3.yaml']]);
    expect(sent[0]?.headers).not.toHaveProperty('Content-Type');
  });

  it('previews the workflows of the traffic with the header and whether trace_id stands in', async () => {
    const sent: Sent[] = [];
    const foundry = api(sent);
    await foundry.previewTrafficWorkflows(traffic);
    await foundry.previewTrafficWorkflows({ contract, correlation: { header: 'x-request-id', traceFallback: true } });
    expect([sent[0]?.method, sent[0]?.url]).toEqual(['POST', 'http://foundry/api/workflows/traffic']);
    expect(entries(sent[0]?.body)).toEqual([['contract', 'order-api-1.3.yaml'], ['header', 'x-correlation-id'], ['traceFallback', 'false']]);
    expect(entries(sent[1]?.body)).toEqual([['contract', 'order-api-1.3.yaml'], ['header', 'x-request-id'], ['traceFallback', 'true']]);
  });

  it('sends the contract with the Arazzo document whose steps get their examples', async () => {
    const sent: Sent[] = [];
    await api(sent).completeArazzo(contract, arazzo);
    expect([sent[0]?.method, sent[0]?.url]).toEqual(['POST', 'http://foundry/api/workflows/arazzo-examples']);
    expect(entries(sent[0]?.body)).toEqual([['contract', 'order-api-1.3.yaml'], ['arazzo', 'place-and-pay.arazzo.yaml']]);
  });

  describe('the files', () => {
    const fileFetch = (sent: Sent[], status = 200): typeof fetch => (async (url: string, init?: { method?: string; body?: FormData; headers: Record<string, string> }) => {
      sent.push({ url, method: init?.method, body: init?.body, headers: init?.headers ?? {} });
      return {
        ok: status === 200, status, statusText: 'Conflict',
        json: async () => aProblem(409, 'outdated', 'ScenarioWorkflowOutdated', ['payer']),
        text: async () => 'arazzo: 1.0.1',
        headers: { get: () => 'attachment; filename="payer-une-commande.arazzo.yaml"' }
      };
    }) as unknown as typeof fetch;
    const files = (sent: Sent[], status?: number) =>
      httpFoundryApi({ base: 'http://foundry', language: () => 'fr', token: async () => 'abc', fetch: fileFetch(sent, status) });

    it('posts the same uploads with the workflow id and the digest previewed, and keeps the name Foundry gives', async () => {
      const sent: Sent[] = [];
      const built = await files(sent).scenarioWorkflowFile(gherkin, 'payer-une-commande', 'abc');
      expect(built).toEqual({ name: 'payer-une-commande.arazzo.yaml', text: 'arazzo: 1.0.1' });
      expect([sent[0]?.method, sent[0]?.url]).toEqual(['POST', 'http://foundry/api/workflows/scenarios/file']);
      expect(entries(sent[0]?.body)).toEqual([['contract', 'order-api-1.3.yaml'], ['features', 'order-flow.feature'],
        ['featurePaths', 'features/order-flow.feature'], ['workflow', 'payer-une-commande'], ['previewed', 'abc']]);
      expect(sent[0]?.headers).toEqual({ 'Accept-Language': 'fr', Authorization: 'Bearer abc' });
    });

    it('posts the contract with the digest of the links previewed, and the correlation of a journey with its workflow', async () => {
      const sent: Sent[] = [];
      await files(sent).contractLinksFile(gherkin, 'f00');
      await files(sent).trafficWorkflowFile(traffic, 'traffic-createorder', 'abc');
      expect(sent[0]?.url).toBe('http://foundry/api/workflows/scenarios/contract');
      expect(entries(sent[0]?.body).slice(-1)).toEqual([['previewed', 'f00']]);
      expect(sent[1]?.url).toBe('http://foundry/api/workflows/traffic/file');
      expect(entries(sent[1]?.body)).toEqual([['contract', 'order-api-1.3.yaml'], ['header', 'x-correlation-id'],
        ['traceFallback', 'false'], ['workflow', 'traffic-createorder'], ['previewed', 'abc']]);
    });

    it('exports a partner company with a GET, under the name Foundry gives its file (FR-601)', async () => {
      const sent: Sent[] = [];
      expect(await files(sent).exportPartnerCompany('lumen/bank')).toEqual({ name: 'payer-une-commande.arazzo.yaml', text: 'arazzo: 1.0.1' });
      expect([sent[0]?.method, sent[0]?.url, sent[0]?.body]).toEqual([undefined, 'http://foundry/api/admin/partner-companies/lumen%2Fbank/export', undefined]);
    });

    it('reads the context of an operation as Markdown, its names escaped in the path, in the person\'s language', async () => {
      const sent: Sent[] = [];
      const context = await files(sent).operationContext('acme payments', 'GET /health');
      expect(context).toBe('arazzo: 1.0.1');
      expect([sent[0]?.method, sent[0]?.url]).toEqual([undefined, 'http://foundry/api/portal/apis/acme%20payments/operations/GET%20%2Fhealth/context.md']);
      expect(sent[0]?.headers).toEqual({ Accept: 'text/markdown, application/problem+json', 'Accept-Language': 'fr', Authorization: 'Bearer abc' });
    });

    it('reads the Markdown of an operation of the « Portail partenaires » with the session, an operation without operationId escaped in one segment', async () => {
      const sent: Sent[] = [];
      expect(await files(sent).partnerOperationContext('acme payments', 'GET /refunds')).toBe('arazzo: 1.0.1');
      expect([sent[0]?.method, sent[0]?.url]).toEqual([undefined, 'http://foundry/api/partner/apis/acme%20payments/operations/GET%20%2Frefunds.md']);
      expect(sent[0]?.headers).toEqual({ Accept: 'text/markdown, application/problem+json', 'Accept-Language': 'fr', Authorization: 'Bearer abc' });
      const signedInByCookie: Sent[] = [];
      await httpFoundryApi({ base: 'http://foundry', language: () => 'fr', fetch: fileFetch(signedInByCookie) }).partnerOperationContext('acme-payments', 'refunds.create');
      expect(signedInByCookie[0]?.headers).toEqual({ Accept: 'text/markdown, application/problem+json', 'Accept-Language': 'fr', 'X-CSRF': '1' });
    });

    it('throws the refusal of an operation the version in force no longer holds, instead of its context', async () => {
      const refusal = await files([], 404).operationContext('acme-payments', 'refunds.cancel').catch((error: unknown) => error);
      expect(refusal).toBeInstanceOf(FoundryRefusal);
    });

    it('throws the refusal of a document that changed since it was previewed', async () => {
      const refusal = await files([], 409).scenarioWorkflowFile(gherkin, 'payer', 'abc').catch((error: unknown) => error);
      expect(refusal).toBeInstanceOf(FoundryRefusal);
      expect(refusal).toMatchObject({ message: 'outdated', reason: 'ScenarioWorkflowOutdated', parameters: ['payer'] });
    });
  });
});

// The trial of a reviewed example on the mock (EP-001-S08): a POST without body, the names escaped in the path; the
// answer of the mock as Foundry relays it, « unreachable » on the bare 502, a refusal of Foundry otherwise.
describe('the trial of an example on the mock', () => {
  const trialFetch = (status: number, body: unknown, sent: Sent[]): typeof fetch =>
    (async (url: string, init?: { method?: string; body?: FormData; headers: Record<string, string> }) => {
      sent.push({ url, method: init?.method, body: init?.body, headers: init?.headers ?? {} });
      return { ok: status >= 200 && status < 300, status, statusText: 'Not Found', json: async () => body };
    }) as unknown as typeof fetch;
  const trying = (status: number, body: unknown, sent: Sent[] = []) =>
    httpFoundryApi({ base: 'http://foundry', language: () => 'fr', token: async () => 'abc', fetch: trialFetch(status, body, sent) });

  it('posts no body to the trial of the example, its names escaped, and gives the answer of the mock as it is', async () => {
    const sent: Sent[] = [];
    const answer = await trying(200, { status: 422, mediaType: 'application/json', body: '{"error":"unsupported_currency"}' }, sent)
      .tryExample('acme payments', 'POST /refunds', 'devise/inconnue');
    expect(answer).toEqual({ status: 422, mediaType: 'application/json', body: '{"error":"unsupported_currency"}' });
    expect([sent[0]?.method, sent[0]?.url, sent[0]?.body]).toEqual(['POST',
      'http://foundry/api/portal/apis/acme%20payments/operations/POST%20%2Frefunds/examples/devise%2Finconnue/try', undefined]);
    expect(sent[0]?.headers).toMatchObject({ 'Accept-Language': 'fr', Authorization: 'Bearer abc' });
  });

  it('posts the values the person changed, and only them', async () => {
    const sent: Sent[] = [];
    await trying(200, { status: 201, mediaType: '', body: '' }, sent).tryExample('acme-payments', 'refunds.create', 'remboursement-nominal', { path: { id: 'a' }, body: '{}' });
    expect(JSON.parse(String(sent[0]?.body))).toEqual({ path: { id: 'a' }, body: '{}' });
    expect(sent[0]?.headers).toMatchObject({ 'Content-Type': 'application/json' });
  });

  it('says the mock unreachable on the bare 502 of Foundry, with no answer', async () => {
    expect(await trying(502, undefined).tryExample('acme-payments', 'refunds.create', 'remboursement-nominal')).toBe('unreachable');
  });

  it('throws the refusal of an example the page does not offer for the trial', async () => {
    const refusal = await trying(404, aProblem(404, 'not tryable', 'ExampleNotTryable', ['acme-payments', 'refunds.create', 'remboursement-partiel']))
      .tryExample('acme-payments', 'refunds.create', 'remboursement-partiel').catch((error: unknown) => error);
    expect(refusal).toBeInstanceOf(FoundryRefusal);
    expect(refusal).toMatchObject({ reason: 'ExampleNotTryable', parameters: ['acme-payments', 'refunds.create', 'remboursement-partiel'] });
  });
});
