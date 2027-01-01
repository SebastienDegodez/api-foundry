import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import {
  FoundryRefusal,
  type CandidateApi,
  type HarReport,
  type TeamFolder,
  type TrafficCandidates,
  type TrafficListener
} from '../../shared/kernel/foundry';
import { aListener, aProposal, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useSourcesViewModel } from './useSourcesViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.sources.receiving': 'Receiving',
  'ui.sources.waiting': 'Waiting for traffic',
  'ui.sources.switchedOff': 'Reception switched off',
  'ui.sources.noToken': 'No token',
  'ui.sources.protocol.grpc': 'OTLP gRPC',
  'ui.sources.protocol.http-protobuf': 'OTLP HTTP protobuf',
  'ui.sources.report.exchanges': '{0} exchanges',
  'ui.sources.report.ignored': '{0} spans ignored',
  'ui.sources.report.incomplete': '{0} incomplete',
  'ui.sources.report.retention': 'kept {0} days',
  'ui.sources.candidates.one': '{0} candidates on {1} operation',
  'ui.sources.candidates.many': '{0} candidates on {1} operations',
  'ui.sources.candidates.leftOut': '{0} calls left out',
  'ui.sources.unread': 'Calls of {0} not read',
  'ui.sources.unread.one': '{0} call {1}',
  'ui.sources.unread.many': '{0} calls {1}',
  'ui.sources.unread.reason.no-request-body': 'without a body',
  'ui.sources.unread.reason.batch': 'in a batch',
  'ui.sources.openCandidatesOf': 'Open the candidates of {0}',
  'ui.sources.noCandidate': 'No traffic yet',
  'ui.sources.har.none': 'No file chosen',
  'ui.sources.har.import': 'Import',
  'ui.sources.har.importing': 'Importing…',
  'ui.sources.har.report': '{0} exchanges added · {1} requests ignored · {2} incomplete',
  'ui.ownership.mine': 'My APIs',
  'ui.ownership.common': 'APIs without owner',
  'ui.ownership.all': 'All APIs',
  'ui.ownership.label': 'Label {0}',
  'ui.ownership.none': 'No API for this filter',
  'ui.ownership.belongsTo': 'belongs to {0}',
  'ui.ownership.belongsToOf': '{0} belongs to the team {1}',
  'ui.ownership.commonChip': 'no owner',
  'ui.ownership.commonWarning': '{0} has no owner',
  'ui.refusal.HarCarriesCredentials': 'Credentials in the file: {0}'
};

const candidate = (overrides: Partial<CandidateApi> = {}): CandidateApi => ({
  apiName: 'Acme Payments API', apiVersion: '1.0.0', source: 'microcks', owners: ['acme-payments'], common: false, changeable: true,
  candidates: 12, operations: 1, incomplete: 0, leftOut: 0, sameArguments: 0, unread: [], ...overrides
});
const candidates = (...apis: CandidateApi[]): TrafficCandidates => ({ apis, unreached: [] });
const folder = (): TeamFolder => ({
  dictionaries: [], confidenceThreshold: '0.80', confidenceThresholdValid: true,
  repositories: [{ forge: 'github', name: 'acme/payments' }, { forge: 'azure-devops', name: 'contoso/Payments/order-api' }]
});
const har = new File(['{"log":{"entries":[]}}'], 'checkout.har');

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const onOpened = vi.fn();
  const api = fakeFoundryApi({
    trafficListener: async () => aListener(), trafficCandidates: async () => candidates(candidate()), teamFolder: async () => folder(), ...overrides
  });
  const hook = renderHook((props: { api: typeof api }) => useSourcesViewModel({ api: props.api, labels, onOpened, onRefusal }), { initialProps: { api } });
  return { ...hook, api, onRefusal, onOpened };
}
const ready = (hook: ReturnType<typeof setup>) => waitFor(() => {
  expect(hook.result.current.candidates).not.toBeNull();
  expect(hook.result.current.repositories).not.toBeNull();
  expect(hook.result.current.listener.report).not.toBe('—');
});
const submit = () => ({ preventDefault: vi.fn() }) as never;
const settle = () => new Promise(done => setTimeout(done, 0));

describe('useSourcesViewModel', () => {
  it('writes the listener: status, protocols, masked token, aliases and the reception report', async () => {
    const hook = setup({
      trafficListener: async () => aListener({ responseBodyAttributes: ['http.response.body.content', 'response_body', 'payload'], requestBodyAttributes: ['body'] })
    });
    expect(hook.result.current.listener.status).toEqual({ kind: 'waiting', text: 'Waiting for traffic' });
    expect(hook.result.current.listener.report).toBe('—');
    expect(hook.result.current.listener.token).toBe('No token');
    await ready(hook);
    expect(hook.result.current.listener).toEqual({
      status: { kind: 'receiving', text: 'Receiving' },
      protocols: [
        { key: 'grpc', name: 'OTLP gRPC', address: ':4317', received: true },
        { key: 'http-protobuf', name: 'OTLP HTTP protobuf', address: ':4318 /v1/traces', received: true }
      ],
      token: 'fnd_••••3f9a',
      aliases: [{ key: 'body', name: 'body', separator: '' }, { key: 'response_body', name: 'response_body', separator: ', ' }, { key: 'payload', name: 'payload', separator: ', ' }],
      report: '12 exchanges · 30 spans ignored · 1 incomplete · kept 7 days'
    });
  });

  it('says the reception is switched off and offers the Collector the endpoint of the listener', async () => {
    const hook = setup({ trafficListener: async () => aListener({ switchedOff: true, receiving: false, maskedToken: null }) });
    await ready(hook);
    expect(hook.result.current.listener.status).toEqual({ kind: 'off', text: 'Reception switched off' });
    expect(hook.result.current.listener.token).toBe('No token');
    expect(hook.result.current.collector).toContain('    endpoint: https://foundry.acme.test:4318');
  });

  it('writes the repositories of the team space with the name of their forge', async () => {
    const hook = setup();
    expect(hook.result.current.repositories).toBeNull();
    await ready(hook);
    expect(hook.result.current.repositories).toEqual([
      { key: 'github:acme/payments', provider: 'GitHub', name: 'acme/payments' },
      { key: 'azure-devops:contoso/Payments/order-api', provider: 'Azure DevOps', name: 'contoso/Payments/order-api' }
    ]);
  });

  it('shows the refusal of the team folder in the shell and no repository table, the rest of the screen still read', async () => {
    const hook = setup({ teamFolder: async () => { throw new FoundryRefusal('Team folder unreadable', 'TeamFolderUnreadable'); } });
    await waitFor(() => expect(hook.result.current.candidates).not.toBeNull());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'TeamFolderUnreadable' })));
    expect(hook.result.current.repositories).toBeNull();
    expect(hook.result.current.listener.status.kind).toBe('receiving');
  });

  it('shows the refusal of the listener and keeps the screen with its waiting values', async () => {
    const hook = setup({ trafficListener: async () => { throw new FoundryRefusal('Listener down'); } });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ message: 'Listener down' })));
    expect(hook.result.current.listener.status.kind).toBe('waiting');
    expect(hook.result.current.listener.report).toBe('—');
  });

  describe('the candidates', () => {
    const mixed = candidates(
      candidate(),
      candidate({ apiName: 'Acme Refunds API', apiVersion: '2.0.0', owners: [], common: true, candidates: 3, operations: 2, leftOut: 4 }),
      candidate({ apiName: 'Other Team API', apiVersion: '1.1.0', owners: ['other-team'], changeable: false, candidates: 1 })
    );

    it('lists the APIs the team may change by default, with what traffic gave each and who owns it', async () => {
      const hook = setup({ trafficCandidates: async () => mixed });
      await ready(hook);
      const vm = hook.result.current.candidates!;
      expect(vm.filter).toBe('mine');
      expect(vm.options.map(option => option.value)).toEqual(['mine', 'common', 'all']);
      expect(vm.rows.map(row => [row.key, row.count, row.ownership, row.open?.disabled, row.open?.title, row.open?.ariaLabel])).toEqual([
        ['Acme Payments API 1.0.0', '12 candidates on 1 operation', null, false, '', 'Open the candidates of Acme Payments API 1.0.0'],
        ['Acme Refunds API 2.0.0', '3 candidates on 2 operations · 4 calls left out',
          { tone: 'common', title: 'Acme Refunds API 2.0.0 has no owner', chip: 'no owner' }, false, '', 'Open the candidates of Acme Refunds API 2.0.0']
      ]);
      expect(vm.empty).toBeNull();
    });

    it('shows every API with the chip of the team that owns it, its action disabled with the reason, under « All APIs »', async () => {
      const hook = setup({ trafficCandidates: async () => mixed });
      await ready(hook);
      act(() => hook.result.current.candidates?.setFilter('all'));
      const other = hook.result.current.candidates!.rows[2]!;
      expect(other.ownership).toEqual({ tone: 'other', title: 'Other Team API 1.1.0 belongs to the team other-team', chip: 'belongs to other-team' });
      expect(other.open?.disabled).toBe(true);
      expect(other.open?.title).toBe('Other Team API 1.1.0 belongs to the team other-team');
    });

    it('says there is no traffic yet, or that the filter keeps nothing', async () => {
      const none = setup({ trafficCandidates: async () => candidates() });
      await ready(none);
      expect(none.result.current.candidates?.empty).toBe('No traffic yet');
      const filtered = setup({ trafficCandidates: async () => candidates(candidate({ owners: ['other-team'], changeable: false })) });
      await ready(filtered);
      expect(filtered.result.current.candidates?.empty).toBe('No API for this filter');
    });

    it('tells the calls of an API that were not read, and opens none without a candidate', async () => {
      const unread = [{ reason: 'no-request-body', calls: 2 }, { reason: 'batch', calls: 1 }];
      const hook = setup({ trafficCandidates: async () => candidates(candidate({ candidates: 0, operations: 0, unread }), candidate({ apiName: 'Acme Refunds API', unread: [unread[1]!] })) });
      await ready(hook);
      const [silent, partly] = hook.result.current.candidates!.rows;
      expect(silent?.open).toBeNull();
      expect(silent?.unread).toEqual({
        title: 'Calls of Acme Payments API 1.0.0 not read',
        reasons: [{ key: 'no-request-body', text: '2 calls without a body' }, { key: 'batch', text: '1 call in a batch' }],
        correction: { text: 'ui.sources.unread.attributes', address: 'ui.sources.unread.help.address', help: 'ui.sources.unread.help', newWindow: 'ui.sources.unread.help.newWindow' }
      });
      expect(partly?.open).not.toBeNull();
      expect(partly?.unread?.correction).toBeNull();
    });

    it('falls back to « My APIs » when the filter chosen is not one the candidates offer', async () => {
      const hook = setup();
      await ready(hook);
      act(() => hook.result.current.candidates?.setFilter('label:gone'));
      expect(hook.result.current.candidates?.filter).toBe('mine');
    });
  });

  describe('opening the candidates of an API', () => {
    it('opens the API of the row clicked, hands the proposal over and clears the refusal', async () => {
      const proposal = aProposal({ proposalId: 'prop-7' });
      const openTrafficCandidates = vi.fn(async () => proposal);
      const hook = setup({ openTrafficCandidates });
      await ready(hook);
      await act(async () => hook.result.current.candidates?.rows[0]?.open?.run());
      expect(openTrafficCandidates).toHaveBeenCalledWith('Acme Payments API', '1.0.0');
      expect(hook.onOpened).toHaveBeenCalledWith(proposal);
      expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
      expect(hook.result.current.candidates?.rows[0]?.open?.disabled).toBe(false);
    });

    it('disables every button while one API is being opened, and opens one at a time', async () => {
      const answer = deferred<ReturnType<typeof aProposal>>();
      const openTrafficCandidates = vi.fn(() => answer.promise);
      const hook = setup({ openTrafficCandidates, trafficCandidates: async () => candidates(candidate(), candidate({ apiName: 'Acme Refunds API' })) });
      await ready(hook);
      const [first, second] = hook.result.current.candidates!.rows;
      act(() => { first!.open!.run(); second!.open!.run(); });
      expect(openTrafficCandidates).toHaveBeenCalledTimes(1);
      expect(hook.result.current.candidates?.rows.map(row => row.open?.disabled)).toEqual([true, true]);
      await act(async () => answer.resolve(aProposal()));
      expect(hook.result.current.candidates?.rows.map(row => row.open?.disabled)).toEqual([false, false]);
    });

    it('shows the refusal in the shell and stays on the screen', async () => {
      const hook = setup({ openTrafficCandidates: async () => { throw new FoundryRefusal('No candidates', 'TrafficCandidatesNotFound', ['Acme Payments API 1.0.0']); } });
      await ready(hook);
      await act(async () => hook.result.current.candidates?.rows[0]?.open?.run());
      expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'TrafficCandidatesNotFound' }));
      expect(hook.onOpened).not.toHaveBeenCalled();
      expect(hook.result.current.candidates?.rows[0]?.open?.disabled).toBe(false);
    });

    it('does not leave for the review of a proposal opened after the screen ended or the API changed', async () => {
      const answer = deferred<ReturnType<typeof aProposal>>();
      const hook = setup({ openTrafficCandidates: () => answer.promise });
      await ready(hook);
      act(() => hook.result.current.candidates?.rows[0]?.open?.run());
      hook.rerender({ api: fakeFoundryApi({ trafficListener: async () => aListener(), trafficCandidates: async () => candidates(candidate()), teamFolder: async () => folder() }) });
      answer.resolve(aProposal());
      await settle();
      expect(hook.onOpened).not.toHaveBeenCalled();
      expect(hook.onRefusal).not.toHaveBeenCalledWith(null);
      hook.unmount();
    });
  });

  describe('the HAR import', () => {
    it('imports the file chosen as it is, shows its report, then reads the listener and the candidates again', async () => {
      const importHar = vi.fn(async (): Promise<HarReport> => ({ exchanges: 18, ignored: 6, incomplete: 0 }));
      const trafficListener = vi.fn(async () => aListener());
      const hook = setup({ importHar, trafficListener });
      await ready(hook);
      expect(hook.result.current.har).toMatchObject({ fileName: 'No file chosen', submitText: 'Import', submitDisabled: true, report: null });
      act(() => hook.result.current.har.choose(har));
      expect(hook.result.current.har).toMatchObject({ fileName: 'checkout.har', submitDisabled: false });
      const event = { preventDefault: vi.fn() };
      await act(async () => hook.result.current.har.submit(event as never));
      expect(event.preventDefault).toHaveBeenCalled();
      expect(importHar).toHaveBeenCalledWith(har);
      expect(hook.result.current.har.report).toBe('18 exchanges added · 6 requests ignored · 0 incomplete');
      expect(trafficListener).toHaveBeenCalledTimes(2);
      expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
    });

    it('does nothing without a file, and imports once at a time', async () => {
      const answer = deferred<HarReport>();
      const importHar = vi.fn(() => answer.promise);
      const hook = setup({ importHar });
      await ready(hook);
      await act(async () => hook.result.current.har.submit(submit()));
      expect(importHar).not.toHaveBeenCalled();
      act(() => hook.result.current.har.choose(har));
      act(() => { hook.result.current.har.submit(submit()); hook.result.current.har.submit(submit()); });
      expect(importHar).toHaveBeenCalledTimes(1);
      expect(hook.result.current.har).toMatchObject({ submitText: 'Importing…', submitDisabled: true });
      await act(async () => answer.resolve({ exchanges: 1, ignored: 0, incomplete: 0 }));
      expect(hook.result.current.har).toMatchObject({ submitText: 'Import', submitDisabled: false });
    });

    it('shows the refusal of a file carrying credentials, and no report', async () => {
      const hook = setup({ importHar: async () => { throw new FoundryRefusal('Credentials', 'HarCarriesCredentials', ['authorization']); } });
      await ready(hook);
      act(() => hook.result.current.har.choose(har));
      await act(async () => hook.result.current.har.submit(submit()));
      expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'HarCarriesCredentials', parameters: ['authorization'] }));
      expect(hook.result.current.har.report).toBeNull();
      expect(hook.result.current.har.submitDisabled).toBe(false);
    });

    it('forgets the report of a file when another is chosen', async () => {
      const hook = setup({ importHar: async () => ({ exchanges: 2, ignored: 0, incomplete: 0 }) });
      await ready(hook);
      act(() => hook.result.current.har.choose(har));
      await act(async () => hook.result.current.har.submit(submit()));
      expect(hook.result.current.har.report).not.toBeNull();
      act(() => hook.result.current.har.choose(new File(['x'], 'other.har')));
      expect(hook.result.current.har.report).toBeNull();
      act(() => hook.result.current.har.choose(null));
      expect(hook.result.current.har).toMatchObject({ fileName: 'No file chosen', submitDisabled: true });
    });

    it('drops the report, and the refusal, of an import when another file was chosen meanwhile, still reading the traffic again', async () => {
      const answer = deferred<HarReport>();
      const trafficCandidates = vi.fn(async () => candidates(candidate()));
      const hook = setup({ importHar: () => answer.promise, trafficCandidates });
      await ready(hook);
      act(() => hook.result.current.har.choose(har));
      act(() => hook.result.current.har.submit(submit()));
      act(() => hook.result.current.har.choose(new File(['x'], 'other.har')));
      await act(async () => answer.resolve({ exchanges: 18, ignored: 6, incomplete: 0 }));
      expect(hook.result.current.har.report).toBeNull();
      expect(hook.result.current.har.fileName).toBe('other.har');
      expect(trafficCandidates).toHaveBeenCalledTimes(2);

      const failing = deferred<HarReport>();
      const second = setup({ importHar: () => failing.promise });
      await ready(second);
      act(() => second.result.current.har.choose(har));
      act(() => second.result.current.har.submit(submit()));
      act(() => second.result.current.har.choose(new File(['x'], 'other.har')));
      await act(async () => failing.reject(new FoundryRefusal('Credentials', 'HarCarriesCredentials')));
      expect(second.onRefusal).not.toHaveBeenCalled();
      expect(second.result.current.har.submitDisabled).toBe(false);
    });

    it('drops the answer of an import that ends after the screen did', async () => {
      const answer = deferred<HarReport>();
      const trafficListener = vi.fn(async () => aListener());
      const hook = setup({ importHar: () => answer.promise, trafficListener });
      await ready(hook);
      act(() => hook.result.current.har.choose(har));
      act(() => hook.result.current.har.submit(submit()));
      hook.unmount();
      answer.resolve({ exchanges: 1, ignored: 0, incomplete: 0 });
      await settle();
      expect(trafficListener).toHaveBeenCalledTimes(1);
      expect(hook.onRefusal).not.toHaveBeenCalledWith(null);
    });
  });

  describe('late answers', () => {
    it('shows only the latest reading of the listener: an older answer that comes last is dropped', async () => {
      const older = deferred<TrafficListener>();
      let read = 0;
      const hook = setup({
        trafficListener: () => (read++ === 0 ? older.promise : Promise.resolve(aListener({ exchanges: 99 }))),
        importHar: async () => ({ exchanges: 1, ignored: 0, incomplete: 0 })
      });
      await waitFor(() => expect(hook.result.current.candidates).not.toBeNull());
      act(() => hook.result.current.har.choose(har));
      await act(async () => hook.result.current.har.submit(submit()));
      await waitFor(() => expect(hook.result.current.listener.report).toContain('99 exchanges'));
      older.resolve(aListener({ exchanges: 1 }));
      await settle();
      expect(hook.result.current.listener.report).toContain('99 exchanges');
    });

    it('drops every answer of an API that is no longer the one shown, and starts the new one clean', async () => {
      const listener = deferred<TrafficListener>();
      const candidatesRead = deferred<TrafficCandidates>();
      const teamFolder = deferred<TeamFolder>();
      const hook = setup({ trafficListener: () => listener.promise, trafficCandidates: () => candidatesRead.promise, teamFolder: () => teamFolder.promise });
      act(() => hook.result.current.har.choose(har));
      hook.rerender({ api: fakeFoundryApi({ trafficListener: async () => aListener({ exchanges: 5 }), trafficCandidates: async () => candidates(), teamFolder: async () => folder() }) });
      await waitFor(() => expect(hook.result.current.listener.report).toContain('5 exchanges'));
      expect(hook.result.current.har.fileName).toBe('No file chosen');
      listener.resolve(aListener({ exchanges: 1 }));
      candidatesRead.resolve(candidates(candidate()));
      teamFolder.reject(new FoundryRefusal('late'));
      await settle();
      expect(hook.result.current.listener.report).toContain('5 exchanges');
      expect(hook.result.current.candidates?.rows).toEqual([]);
      expect(hook.onRefusal).not.toHaveBeenCalled();
    });
  });
});
