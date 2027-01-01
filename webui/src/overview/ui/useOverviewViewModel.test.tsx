import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { FoundryRefusal, type ContractChange, type ContractEvolution, type ProposalCoverage, type ProposedContractEntry } from '../../shared/kernel/foundry';
import { aContractEvolution, aProposedContract, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { NO_FINDINGS_READ } from '../application/waiting';
import { useOverviewViewModel, type OverviewViewModelInput } from './useOverviewViewModel';

// The Overview as the app opens it, before it counted a finding.
const useOverview = (input: Partial<OverviewViewModelInput> & Pick<OverviewViewModelInput, 'api' | 'labels' | 'language'>) =>
  useOverviewViewModel({ findings: NO_FINDINGS_READ, onQuality: () => {}, ...input });

const labels = {
  'ui.overview.log.teamRule': 'Team rule',
  'ui.overview.log.accepted': 'accepted {0}',
  'ui.overview.log.teamRuleSummary': 'auto-accepted {0} examples',
  'ui.overview.log.teamRuleOn': 'on',
  'ui.overview.log.teamRuleOff': 'off',
  'ui.overview.log.mergeRuleSummary': 'auto-merged {0} pull requests',
  'ui.overview.log.mergeRuleOff': 'merge off',
  'ui.overview.deliveries.kind.examples': 'examples',
  'ui.overview.deliveries.opened': 'Opened',
  'ui.overview.deliveries.merged': 'Merged automatically'
};
const address = 'https://github.com/o/r/pull/42';

describe('useOverviewViewModel', () => {
  it('shapes what the resources answer', async () => {
    const api = fakeFoundryApi({
      decisions: async () => ({
        automaticAcceptance: true,
        entries: [
          { decision: 'accepted', reviewer: 'Ada', itemName: 'getOrder', operation: 'GET /orders', decidedAt: '2026-12-04T10:00:00Z' },
          { decision: 'automatically_accepted', itemName: 'x', decidedAt: '2026-12-04T09:00:00Z' },
          { decision: 'pull_request_opened', reason: address, decidedAt: '2026-12-04T08:00:00Z' }
        ]
      })
    });
    const { result } = renderHook(() => useOverview({ api, labels, language: 'en' }));
    await waitFor(() => expect(result.current.log).toHaveLength(3));
    const vm = result.current;
    expect(vm.log.map(row => [row.who, row.what])).toEqual([['Ada', 'accepted getOrder'], ['Team rule', 'ui.overview.log.automatically_accepted'], ['', 'ui.overview.log.pull_request_opened']]);
    expect(vm.pullRequests).toEqual([{ address, forge: 'GitHub', number: '42', kind: 'examples', file: '', status: 'Opened' }]);
    expect(vm.teamRule).toEqual({ title: 'Team rule', summary: 'auto-accepted 1 examples', state: 'on' });
    expect(vm.mergeRule).toEqual({ title: 'Team rule', summary: 'auto-merged 0 pull requests', state: 'merge off' });
    expect(vm.noDelivery).toBe(false);
  });

  it("writes the openings, the closings and the masks of the team's APIs for the partner companies in its journal, by day (FR-601, FR-602)", async () => {
    const api = fakeFoundryApi({
      decisions: async () => ({
        entries: [{ decision: 'accepted', reviewer: 'Ada', itemName: 'getOrder', operation: 'GET /orders', decidedAt: '2026-12-11T10:00:00Z' }]
      }),
      partnerDecisions: async () => ({
        decisions: [
          { api: 'acme-payments', by: 'Inès', at: '2026-12-12T10:00:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'closing' },
          { api: 'acme-payments', by: 'Inès', at: '2026-12-10T10:00:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'opening' }
        ],
        masks: [{ api: 'acme-payments', by: 'Inès', at: '2026-12-14T10:05:00Z', kind: 'masking',
          mask: { operation: 'GET /payments/{id}', name: 'payments.get', field: { place: 'response', status: '200', path: 'internalRiskScore' }, example: null } }]
      })
    });
    const { result, unmount } = renderHook(() => useOverview({
      api, language: 'en',
      labels: { ...labels, 'ui.overview.log.partner_opening': 'opened {0} to {1}', 'ui.overview.log.partner_closing': 'closed {0} to {1}',
        'ui.overview.log.partner_masking': 'masked {0} from the partners ({1})', 'ui.partners.mask.response': '{0} of {1} (response {2})' }
    }));
    await waitFor(() => expect(result.current.log).toHaveLength(4));
    expect(result.current.log.map(row => `${row.who} ${row.what} · ${row.when}`)).toEqual([
      'Inès masked internalRiskScore of payments.get (response 200) from the partners (acme-payments) · 2026-12-14',
      'Inès closed acme-payments to Lumen Bank · 2026-12-12',
      `Ada accepted getOrder · GET /orders · ${new Date('2026-12-11T10:00:00Z').toLocaleTimeString('en', { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' })}`,
      'Inès opened acme-payments to Lumen Bank · 2026-12-10'
    ]);
    expect(result.current.log.map(row => row.day)).toEqual(['2026-12-14', '2026-12-12', undefined, '2026-12-10']);
    unmount();
  });

  it('writes the recette addresses declared and withdrawn in the journal of the team, by day and without the address (FR-502)', async () => {
    const api = fakeFoundryApi({
      partnerDecisions: async () => ({
        decisions: [], masks: [], recettes: [
          { api: 'acme-payments', by: 'Inès', at: '2026-12-15T10:05:00Z', kind: 'declaration' },
          { api: 'acme-payments', by: 'Inès', at: '2026-12-16T10:05:00Z', kind: 'withdrawal' }
        ]
      })
    });
    const { result, unmount } = renderHook(() => useOverview({
      api, language: 'en',
      labels: { ...labels, 'ui.overview.log.recette_declaration': 'declared the recette of {0}', 'ui.overview.log.recette_withdrawal': 'withdrew the recette of {0}' }
    }));
    await waitFor(() => expect(result.current.log).toHaveLength(2));
    expect(result.current.log.map(row => `${row.who} ${row.what} · ${row.when}`)).toEqual([
      'Inès withdrew the recette of acme-payments · 2026-12-16', 'Inès declared the recette of acme-payments · 2026-12-15'
    ]);
    unmount();
  });

  it('says what waits for the team space, and opens « Quality » on every finding or on one type (#1165 AC-01, AC-02)', async () => {
    const opened: (string | null)[] = [];
    const api = fakeFoundryApi({ openProposals: async () => ({ pendingItems: 5 }) });
    const { result } = renderHook(() => useOverview({
      api, language: 'en', teamSpace: 'payments-team', onQuality: type => opened.push(type),
      labels: { 'ui.overview.subtitle': 'What is waiting for {0}', 'ui.overview.findings.many': '{0} findings to handle', 'ui.overview.findings.see': 'See the findings',
        'ui.overview.examples.many': '{0} examples to review' },
      findings: { reading: 'complete', audited: true, total: 13, levels: '7 errors · 6 warnings',
        types: [{ type: 'security', name: 'Security', count: 9 }, { type: 'agents', name: 'Agents', count: 4 }] }
    }));
    await waitFor(() => expect(result.current.waiting.notes).toEqual(['5 examples to review']));
    const { waiting, subtitle } = result.current;
    expect([subtitle, waiting.title, waiting.levels, waiting.action?.text]).toEqual(
      ['What is waiting for payments-team', '13 findings to handle', '7 errors · 6 warnings', 'See the findings']);
    expect(waiting.types.map(type => [type.name, type.count])).toEqual([['Security', 9], ['Agents', 4]]);
    waiting.action?.run();
    waiting.types[1]?.open();
    expect(opened).toEqual([null, 'agents']);
  });

  it('says in one sentence that nothing waits (#1165 AC-03), but never when a proposed contract is still to decide', async () => {
    const findings = { ...NO_FINDINGS_READ, reading: 'complete' as const, audited: true };
    const entry: ProposedContractEntry = { id: 'a', flow: 'webhooks', proposedAt: '2026-12-09T10:00:00Z', operations: 3, state: 'pending', decidedBy: null, decidedAt: null };
    // One API for every render: a new one would read the resources again at each render, endlessly.
    const [nothing, one] = [fakeFoundryApi(), fakeFoundryApi({ proposedContracts: async () => ({ contracts: [entry] }) })];
    const said = { 'ui.overview.waiting.nothing': 'Nothing is waiting.', 'ui.overview.contracts.one': '1 to decide', 'ui.overview.subtitle.team': 'For your team' };
    const free = renderHook(() => useOverview({ api: nothing, labels: said, language: 'en', findings }));
    const busy = renderHook(() => useOverview({ api: one, labels: said, language: 'en', findings }));
    await waitFor(() => expect(free.result.current.waiting).toEqual({ title: 'Nothing is waiting.', levels: '', action: null, types: [], notes: [] }));
    expect(free.result.current.subtitle).toBe('For your team');
    await waitFor(() => expect(busy.result.current.waiting.notes).toContain('1 to decide'));
  });

  it('shows the changes of contracts agents propose, only when there are some or when they could not be read (#550)', async () => {
    const evolution = aContractEvolution();
    const said = { 'ui.overview.contractEvolutions': 'Changes agents propose', 'ui.overview.contractEvolutions.intro': 'Nothing changed yet.',
      'ui.overview.contractEvolutions.unavailable': 'Not read this time.', 'ui.overview.waiting.nothing': 'Nothing is waiting.', 'ui.overview.evolutions.one': '1 change to read' };
    const findings = { ...NO_FINDINGS_READ, reading: 'complete' as const, audited: true };
    const [some, none, down] = [fakeFoundryApi({ contractEvolutions: async () => ({ evolutions: [evolution] }) }), fakeFoundryApi(),
      fakeFoundryApi({ contractEvolutions: async () => { throw new Error('down'); } })];
    const [one, free, unread] = [some, none, down].map(api => renderHook(() => useOverview({ api, labels: said, language: 'en', findings })));
    // Nothing is said before the answer: neither a list nor a failure.
    expect(unread!.result.current.contractEvolutions).toBeNull();
    await waitFor(() => expect(one!.result.current.contractEvolutions?.waiting.map(row => row.reason)).toEqual(['double debits']));
    expect(one!.result.current.contractEvolutions).toMatchObject({ title: 'Changes agents propose', intro: 'Nothing changed yet.', unavailable: null });
    expect(one!.result.current.waiting.notes).toContain('1 change to read');
    await waitFor(() => expect(free!.result.current.contractEvolutions).toBeNull());
    await waitFor(() => expect(unread!.result.current.contractEvolutions).toMatchObject({ waiting: [], unavailable: 'Not read this time.' }));
    // A list that was not read may hold some: the page never says then that nothing waits.
    expect(free!.result.current.waiting.title).toBe('Nothing is waiting.');
    expect(unread!.result.current.waiting.title).not.toBe('Nothing is waiting.');
  });

  describe('a change of a contract an agent proposes (#551)', () => {
    const said = {
      'ui.overview.evolutions.one': '1 change to read', 'ui.overview.contractEvolutions.decided.one': 'One already decided',
      'ui.overview.contractEvolutions.decided.many': '{0} already decided', 'ui.overview.contractEvolutions.acceptedBy': 'Accepted by {0}',
      'ui.overview.contractEvolutions.rejectedBy': 'Rejected by {0}', 'ui.refusal.EvolutionOutdated': 'The contract changed.',
      'ui.overview.sentEvolutions': 'Asked', 'ui.overview.sentEvolutions.intro': 'What became of them.',
      'ui.overview.sentEvolutions.unavailable': 'Asked ones not read.', 'ui.overview.sentEvolutions.inReview': 'In review',
      'ui.overview.sentEvolutions.pullRequestOpened': 'Accepted'
    };
    const findings = { ...NO_FINDINGS_READ, reading: 'complete' as const, audited: true };
    const decided = { decidedBy: 'Inès', decidedByTeamSpace: 'payments-team', decidedAt: '2027-01-12T14:20:00Z' };
    const accepted: ContractEvolution = { ...aContractEvolution(), ...decided, state: 'pullRequestOpened', pullRequest: 'https://github.com/payments/apis/pull/42' };
    const rejected: ContractEvolution = { ...aContractEvolution(), ...decided, id: 'e2', state: 'rejected' };

    it('is accepted: nothing else is decided meanwhile, then the page says so, links its pull request and reads the deliveries again', async () => {
      let answer: (evolution: ContractEvolution) => void = () => undefined;
      let listed: ContractEvolution[] = [aContractEvolution(), { ...aContractEvolution(), id: 'e9' }];
      const asked: string[] = [];
      const api = fakeFoundryApi({
        contractEvolutions: async () => ({ evolutions: listed }),
        acceptContractEvolution: id => { asked.push(id); return new Promise(resolve => { answer = resolve; }); },
        contractChanges: async () => ({ changes: listed[0]!.state === 'inReview' ? [] : [
          { address: accepted.pullRequest!, file: 'apis/payments.yaml', change: 'evolution', openedAt: '2027-01-12T14:20:00Z' }] as ContractChange[] }),
        sentEvolutions: async () => ({ evolutions: [listed[0]!] })
      });
      const { result, unmount } = renderHook(() => useOverview({ api, labels: said, language: 'en', findings }));
      await waitFor(() => expect(result.current.contractEvolutions?.waiting).toHaveLength(2));
      expect(result.current.contractEvolutions).toMatchObject({ deciding: false, outcome: null, refusal: null, decided: null });
      expect(result.current.sentEvolutions?.rows[0]?.state).toBe('In review');
      act(() => result.current.contractEvolutions!.accept('e1'));
      expect(result.current.contractEvolutions?.deciding).toBe(true);
      listed = [accepted, listed[1]!];
      await act(async () => answer(accepted));
      await waitFor(() => expect(result.current.pullRequests.map(row => row.address)).toEqual(['https://github.com/payments/apis/pull/42']));
      expect(asked).toEqual(['e1']);
      expect(result.current.contractEvolutions).toMatchObject({
        deciding: false, refusal: null, outcome: { text: 'Accepted by Inès', rejection: null, pullRequest: 'https://github.com/payments/apis/pull/42' }
      });
      expect(result.current.contractEvolutions?.waiting.map(row => row.key)).toEqual(['e9']);
      expect(result.current.contractEvolutions?.decided).toMatchObject({ title: 'One already decided', rows: [{ key: 'e1' }] });
      expect(result.current.sentEvolutions?.rows[0]?.state).toBe('Accepted');
      expect(result.current.waiting.notes).toContain('1 change to read');
      unmount();
    });

    it('is rejected with the reason given, and keeps its new state when the lists do not answer again', async () => {
      const asked: string[][] = [];
      let down = false;
      const once = <T,>(answer: T) => async () => { if (down) { throw new Error('down'); } return answer; };
      const api = fakeFoundryApi({
        contractEvolutions: once({ evolutions: [{ ...aContractEvolution(), id: 'e2' }] }),
        sentEvolutions: once({ evolutions: [rejected] }),
        contractChanges: once({ changes: [{ address: 'https://github.com/payments/apis/pull/7', file: 'a.yaml', change: 'correction' }] as ContractChange[] }),
        rejectContractEvolution: async (...parameters) => { asked.push(parameters); down = true; return rejected; }
      });
      const { result, unmount } = renderHook(() => useOverview({ api, labels: said, language: 'en', findings }));
      await waitFor(() => expect(result.current.contractEvolutions?.waiting).toHaveLength(1));
      await act(async () => result.current.contractEvolutions!.reject('e2', 'another API does it'));
      await waitFor(() => expect(result.current.contractEvolutions?.deciding).toBe(false));
      expect(asked).toEqual([['e2', 'another API does it']]);
      expect(result.current.contractEvolutions).toMatchObject({ waiting: [], decided: { rows: [{ key: 'e2' }] }, outcome: { text: 'Rejected by Inès' } });
      expect(result.current.sentEvolutions?.rows).toHaveLength(1);
      expect(result.current.pullRequests).toHaveLength(1);
      unmount();
    });

    it('stays to decide when Foundry refuses, which the page says, until the next decision', async () => {
      let refuse = true;
      let reads = 0;
      const api = fakeFoundryApi({
        contractEvolutions: async () => { reads += 1;
          // Meanwhile, another agent proposed one.
          return { evolutions: [aContractEvolution(), rejected, { ...rejected, id: 'e3' }, ...(reads > 1 ? [{ ...aContractEvolution(), id: 'e9' }] : [])] };
        },
        acceptContractEvolution: async () => { if (refuse) { throw new FoundryRefusal('Le contrat a changé.', 'EvolutionOutdated', []); } return accepted; }
      });
      const { result, unmount } = renderHook(() => useOverview({ api, labels: said, language: 'en', findings }));
      await waitFor(() => expect(result.current.contractEvolutions?.decided?.title).toBe('2 already decided'));
      act(() => result.current.contractEvolutions!.accept('e1'));
      await waitFor(() => expect(result.current.contractEvolutions?.refusal).toBe('The contract changed.'));
      await waitFor(() => expect(result.current.contractEvolutions?.waiting.map(row => row.key)).toEqual(['e1', 'e9']));
      expect(result.current.contractEvolutions).toMatchObject({ outcome: null, deciding: false });
      refuse = false;
      act(() => result.current.contractEvolutions!.accept('e1'));
      expect(result.current.contractEvolutions?.refusal).toBeNull();
      await waitFor(() => expect(result.current.contractEvolutions?.outcome?.text).toBe('Accepted by Inès'));
      refuse = true;
      act(() => result.current.contractEvolutions!.accept('e1'));
      expect(result.current.contractEvolutions?.outcome).toBeNull();
      await waitFor(() => expect(result.current.contractEvolutions?.refusal).toBe('The contract changed.'));
      unmount();
    });

    it('is followed by the team whose agent asked for it, only when there are some or when they could not be read', async () => {
      const [some, none, down] = [fakeFoundryApi({ sentEvolutions: async () => ({ evolutions: [accepted] }) }), fakeFoundryApi(),
        fakeFoundryApi({ sentEvolutions: async () => { throw new Error('down'); } })];
      const [one, free, unread] = [some, none, down].map(api => renderHook(() => useOverview({ api, labels: said, language: 'en', findings })));
      expect(unread!.result.current.sentEvolutions).toBeNull();
      await waitFor(() => expect(one!.result.current.sentEvolutions).toMatchObject({ title: 'Asked', intro: 'What became of them.', rows: [{ key: 'e1' }], unavailable: null }));
      await waitFor(() => expect(unread!.result.current.sentEvolutions).toMatchObject({ rows: [], unavailable: 'Asked ones not read.' }));
      await waitFor(() => expect(free!.result.current.waiting.notes).toEqual([]));
      expect(free!.result.current.sentEvolutions).toBeNull();
    });
  });

  it('shows empty states, never an invented figure, when nothing answers', async () => {
    const down = async () => {
      throw new Error('down');
    };
    const api = fakeFoundryApi({ decisions: down, contractChanges: down, openProposals: down });
    const { result } = renderHook(() => useOverview({ api, labels, language: 'en' }));
    await waitFor(() => expect(result.current.waiting.notes).toEqual([]));
    expect(result.current).toMatchObject({ noDelivery: true, log: [], pullRequests: [], operationCoverage: null, techniqueCoverage: null });
  });

  describe('the delivered examples journal (FR-104)', () => {
    const journalLabels = {
      'ui.deliveredExamples.technique.boundary-values': 'valeurs limites',
      'ui.deliveredExamples.origin.traffic': 'trafic de recette',
      'ui.deliveredExamples.origin.ai': 'IA',
      'ui.deliveredExamples.provenance': 'provenance : {0}',
      'ui.deliveredExamples.reviewedBy': 'relu par {0}',
      'ui.deliveredExamples.notReviewed': 'non relu',
      'ui.deliveredExamples.pullRequest': 'PR {0}',
      'ui.deliveredExamples.state.opened': 'PR ouverte',
      'ui.deliveredExamples.state.merged': 'fusionnée',
      'ui.deliveredExamples.delivered': 'livré',
      'ui.deliveredExamples.empty': 'Aucun exemple livré.',
      'ui.deliveredExamples.microcks.imported': 'importé dans Microcks',
      'ui.deliveredExamples.microcks.notImported': 'pas encore importé dans Microcks',
      'ui.deliveredExamples.microcks.failed': 'dernier test échoué le {0} à {1}',
      'ui.deliveredExamples.microcks.readAt': 'lu dans Microcks le {0}',
      'ui.deliveredExamples.microcks.stale': 'ancienne'
    };
    const refund = {
      api: 'acme-payments', version: '2.3.0', operation: 'POST /refunds', example: 'remboursement-partiel-25-eur',
      technique: 'boundary-values', origins: ['traffic', 'ai'], reviewedBy: 'Claire', openedAt: '2026-12-10T09:00:00Z',
      pullRequest: { address: 'https://github.com/paiements/acme-payments/pull/482', number: '482' }, state: 'merged' as const, delivered: true
    };

    it('writes each entry in the order of the team space, delivered only once merged', async () => {
      const api = fakeFoundryApi({
        deliveredExamples: async () => ({ entries: [
          { ...refund, example: 'refus-devise-inconnue', reviewedBy: null, origins: [], technique: 'mystery', state: 'opened' as const,
            delivered: false, pullRequest: { address: 'https://github.com/paiements/acme-payments/pull/490', number: '490' },
            microcks: { import: 'not-imported' as const, lastTest: null, laterVersion: null } },
          { ...refund, microcks: { import: 'imported' as const, lastTest: { outcome: 'failed' as const, at: '2027-01-07T14:03:00Z' }, laterVersion: null } }
        ], microcksReadAt: '2027-01-07T14:30:00Z', stale: true })
      });
      const { result, unmount } = renderHook(() => useOverview({ api, labels: journalLabels, language: 'fr' }));
      await waitFor(() => expect(result.current.deliveredExamples.rows).toHaveLength(2));
      expect(result.current.deliveredExamples.empty).toBeNull();
      expect(result.current.deliveredExamples.rows).toEqual([
        { key: 'https://github.com/paiements/acme-payments/pull/490 POST /refunds refus-devise-inconnue',
          entry: 'acme-payments · 2.3.0 · POST /refunds · refus-devise-inconnue · mystery · provenance : — · non relu · 2026-12-10',
          pullRequest: { text: 'PR 490', href: 'https://github.com/paiements/acme-payments/pull/490' },
          state: 'PR ouverte', delivered: null, microcks: 'pas encore importé dans Microcks' },
        { key: 'https://github.com/paiements/acme-payments/pull/482 POST /refunds remboursement-partiel-25-eur',
          entry: 'acme-payments · 2.3.0 · POST /refunds · remboursement-partiel-25-eur · valeurs limites · provenance : trafic de recette, IA · relu par Claire · 2026-12-10',
          pullRequest: { text: 'PR 482', href: 'https://github.com/paiements/acme-payments/pull/482' },
          state: 'fusionnée', delivered: 'livré', microcks: 'importé dans Microcks · dernier test échoué le 2027-01-07 à 14:03' }
      ]);
      expect([result.current.deliveredExamples.reading, result.current.deliveredExamples.stale]).toEqual(['lu dans Microcks le 2027-01-07', 'ancienne']);
      unmount();
    });

    it('links no pull request outside https, and says so when nothing was delivered', async () => {
      // One API for every render: a new one would read the resources again at each render, endlessly.
      const unlinked = { ...refund, pullRequest: { address: 'javascript:alert(1)', number: '1' } };
      const linking = fakeFoundryApi({ deliveredExamples: async () => ({ entries: [unlinked] }) });
      const down = fakeFoundryApi({ deliveredExamples: async () => { throw new Error('down'); } });
      const linked = renderHook(() => useOverview({ api: linking, labels: journalLabels, language: 'fr' }));
      const empty = renderHook(() => useOverview({ api: down, labels: journalLabels, language: 'fr' }));

      await waitFor(() => expect(linked.result.current.deliveredExamples.rows).toHaveLength(1));
      expect(linked.result.current.deliveredExamples.rows[0]?.pullRequest.href).toBeNull();
      expect(empty.result.current.deliveredExamples).toEqual({ rows: [], empty: 'Aucun exemple livré.', reading: null, stale: null });
      linked.unmount();
      empty.unmount();
    });
  });

  describe('the coverage of the proposal open in the page', () => {
    const coverageLabels = {
      'ui.technique.nominal': 'Nominal',
      'ui.coverage.summary': '{0} of {1} operations, {2} with an error case',
      'ui.coverage.figure': '{0} / {1} ops',
      'ui.coverage.stateTransitions': 'State transitions',
      'ui.coverage.transitionFigure': '{0} / {1}',
      'ui.coverage.missingTransition': 'Not covered: {0} {1} → {2}',
      'ui.coverage.gherkin': 'Gherkin',
      'ui.coverage.scenarioFigure': '{0} / {1}'
    };
    const proposal: ProposalCoverage = {
      operationCount: 4, withNominal: 3, withError: 1,
      techniques: [{ technique: 'nominal', covered: 3 }, { technique: 'mystery', covered: 4 }],
      operations: [{ operation: 'GET /orders', techniques: ['nominal'], errorCase: true },
        { operation: 'POST /orders', techniques: [], errorCase: false }],
      scenarios: { traced: 2, total: 5 },
      transitions: { covered: 1, possible: 2, missing: [{ field: 'status', from: 'NEW', to: 'DONE' }] }
    };
    it('shapes the coverage of the proposal open in the page', async () => {
      const asked: string[] = [];
      const api = fakeFoundryApi({
        proposalCoverage: async id => { asked.push(id); return proposal; }
      });
      const { result } = renderHook(() =>
        useOverview({ api, labels: coverageLabels, language: 'en', proposalId: 'p 1' }));
      await waitFor(() => expect(result.current.operationCoverage).not.toBeNull());
      expect(asked).toEqual(['p 1']);
      const vm = result.current;
      expect(vm.operationCoverage).toEqual({
        summary: '3 of 4 operations, 1 with an error case',
        rows: [{ operation: 'GET /orders', techniques: ['Nominal'], errorCase: true },
          { operation: 'POST /orders', techniques: [], errorCase: false }]
      });
      expect(vm.techniqueCoverage?.bars).toEqual([
        { code: 'nominal', name: 'Nominal', figure: '3 / 4 ops', width: '75%' },
        { code: 'mystery', name: 'mystery', figure: '4 / 4 ops', width: '100%' }
      ]);
      expect(vm.techniqueCoverage?.transitions).toEqual({
        code: 'transitions', name: 'State transitions', figure: '1 / 2', width: '50%', missing: ['Not covered: status NEW → DONE']
      });
      expect(vm.techniqueCoverage?.gherkin).toEqual({ code: 'gherkin', name: 'Gherkin', figure: '2 / 5', width: '40%' });
    });

    it('asks no coverage and shows none without a proposal', async () => {
      const asked: string[] = [];
      const api = fakeFoundryApi({ proposalCoverage: async id => { asked.push(id); return proposal; } });
      const { result } = renderHook(() => useOverview({ api, labels: coverageLabels, language: 'en' }));
      await act(async () => {});
      expect([asked, result.current.operationCoverage, result.current.techniqueCoverage]).toEqual([[], null, null]);
    });

    it('drops a stale coverage answer: the last proposal asked is the one shown', async () => {
      const waiting = new Map<string, (coverage: ProposalCoverage) => void>();
      const api = fakeFoundryApi({
        proposalCoverage: id => new Promise<ProposalCoverage>(resolve => waiting.set(id, resolve))
      });
      const { result, rerender } = renderHook(
        ({ proposalId }) => useOverview({ api, labels: coverageLabels, language: 'en', proposalId }),
        { initialProps: { proposalId: 'a' } }
      );
      rerender({ proposalId: 'b' });
      await waitFor(() => expect(waiting.has('b')).toBe(true));
      waiting.get('b')?.({ ...proposal, operationCount: 8, withNominal: 7 });
      await waitFor(() => expect(result.current.operationCoverage?.summary).toContain('7 of 8'));
      waiting.get('a')?.(proposal);
      await Promise.resolve();
      expect(result.current.operationCoverage?.summary).toContain('7 of 8');
    });

    it('clears the refusal of the coverage when the proposal changes', async () => {
      const refusals: (unknown)[] = [];
      const api = fakeFoundryApi({
        proposalCoverage: async id => {
          if (id === 'p1') throw new FoundryRefusal('Unknown proposal', 'proposal.unknown', ['p1']);
          return proposal;
        }
      });
      const { rerender } = renderHook(
        ({ proposalId }) => useOverview({ api, labels: coverageLabels, language: 'en', proposalId, onRefusal: r => refusals.push(r) }),
        { initialProps: { proposalId: 'p1' } }
      );
      await waitFor(() => expect(refusals.at(-1)).toMatchObject({ reason: 'proposal.unknown' }));
      rerender({ proposalId: 'p2' });
      await waitFor(() => expect(refusals.at(-1)).toBeNull());
    });

    it('hands the refusal of the coverage to the page, and shows no coverage', async () => {
      const refusals: unknown[] = [];
      const api = fakeFoundryApi({
        proposalCoverage: async () => { throw new FoundryRefusal('Unknown proposal', 'proposal.unknown', ['p1']); }
      });
      const { result } = renderHook(() =>
        useOverview({ api, labels: coverageLabels, language: 'en', proposalId: 'p1', onRefusal: r => refusals.push(r) }));
      await waitFor(() => expect(refusals).toEqual([null, { message: 'Unknown proposal', reason: 'proposal.unknown', parameters: ['p1'] }]));
      expect(result.current.operationCoverage).toBeNull();
    });
  });

  describe('the notices to the consumers of the team space (FR-303)', () => {
    const noticeLabels = {
      'ui.overview.consumerNotices.intro': 'Before their merge.',
      'ui.overview.consumerNotices?.empty': 'No proposed version breaks what the team calls.',
      'ui.overview.consumerNotices.unavailable': 'Not read this time.',
      'ui.overview.consumerNotices.operation': '{0}, called by {1},',
      'ui.overview.consumerNotices.and': 'and',
      'ui.overview.consumerNotices.one': '{0} {1} → {2} proposed: {3} is affected · {4} {5}',
      'ui.overview.consumerNotices.changes': 'See the changes'
    };
    const notice = {
      api: 'acme-payments', currentVersion: '2.4.1', proposedVersion: '3.0.0', noticedAt: new Date(2026, 11, 9, 11, 5).toISOString(),
      operations: [{ operation: 'refunds.create', services: ['checkout-service'] }]
    };

    it('writes each notice dated, and opens the « Changements » page of its API (AC-02)', async () => {
      const opened: string[] = [];
      const api = fakeFoundryApi({ consumerNotices: async () => ({ notices: [notice] }) });
      const { result, unmount } = renderHook(() => useOverview({ api, labels: noticeLabels, language: 'en', onChanges: name => opened.push(name) }));
      await waitFor(() => expect(result.current.consumerNotices?.rows).toHaveLength(1));
      const zone = result.current.consumerNotices!;
      expect([zone.intro, zone.unavailable]).toEqual(['Before their merge.', null]);
      expect(zone.rows.map(row => [row.text, row.changes?.text])).toEqual([
        ['acme-payments v2.4.1 → v3.0.0 proposed: refunds.create, called by checkout-service, is affected · 2026-12-09 11:05', 'See the changes']]);
      act(() => zone.rows[0]?.changes?.run());
      expect(opened).toEqual(['acme-payments']);
      unmount();
    });

    it('offers no way to a page the page cannot open', async () => {
      const api = fakeFoundryApi({ consumerNotices: async () => ({ notices: [notice] }) });
      const { result, unmount } = renderHook(() => useOverview({ api, labels: noticeLabels, language: 'en' }));
      await waitFor(() => expect(result.current.consumerNotices?.rows).toHaveLength(1));
      expect(result.current.consumerNotices?.rows[0]?.changes).toBeNull();
      unmount();
    });

    it('shows no notice when no version breaks what the team calls, and says when they could not be read', async () => {
      const nothing = fakeFoundryApi();
      const empty = renderHook(() => useOverview({ api: nothing, labels: noticeLabels, language: 'en' }));
      const down = fakeFoundryApi({ consumerNotices: async () => { throw new Error('down'); } });
      const unread = renderHook(() => useOverview({ api: down, labels: noticeLabels, language: 'en' }));
      await waitFor(() => expect(unread.result.current.consumerNotices?.unavailable).toBe('Not read this time.'));
      expect(empty.result.current.consumerNotices).toBeNull();
      empty.unmount();
      unread.unmount();
    });
  });

  describe('the proposed contracts of the team space (FR-107)', () => {
    const proposedLabels = {
      'ui.overview.proposedContracts.intro': 'Structure only.',
      'ui.overview.proposedContracts?.empty': 'No contract proposed yet.',
      'ui.overview.proposedContracts.unavailable': 'Not read this time.',
      'ui.overview.proposedContracts.proposedOn': 'proposed on {0} at {1}',
      'ui.overview.proposedContracts.operations.one': '{0} operation',
      'ui.overview.proposedContracts.operations.many': '{0} operations',
      'ui.overview.proposedContracts.pending': 'pending review',
      'ui.overview.proposedContracts.acceptedBy': 'accepted by {0} on {1} at {2}',
      'ui.overview.proposedContracts.rejectedBy': 'rejected by {0} on {1} at {2}',
      'ui.overview.proposedContracts.read': 'Read',
      'ui.overview.proposedContracts.close': 'Close',
      'ui.overview.proposedContracts.accept': 'Accept',
      'ui.overview.proposedContracts.reject': 'Reject',
      'ui.overview.proposedContracts.required': 'required',
      'ui.overview.proposedContracts.noField': 'no field',
      'ui.overview.proposedContracts.document': 'OpenAPI document',
      'ui.trafficContract.calls.many': '{0} calls',
      'ui.refusal.ProposedContractAlreadyDecided': 'Already decided.'
    };
    const pending: ProposedContractEntry = {
      id: 'b6f1d1c0', flow: 'payment-webhooks', proposedAt: '2026-12-09T10:00:00Z', operations: 3, state: 'pending', decidedBy: null, decidedAt: null
    };
    const rejected: ProposedContractEntry = {
      ...pending, id: 'a0', flow: 'refunds', operations: 1, state: 'rejected', decidedBy: 'Inès', decidedAt: '2026-12-11T14:25:00Z'
    };

    it('writes each contract in the order of the team space, Accept and Reject only while pending', async () => {
      const api = fakeFoundryApi({ proposedContracts: async () => ({ contracts: [pending, rejected] }) });
      const { result, unmount } = renderHook(() => useOverview({ api, labels: proposedLabels, language: 'en' }));
      await waitFor(() => expect(result.current.proposedContracts?.rows).toHaveLength(2));
      const zone = result.current.proposedContracts!;
      expect([zone.intro, zone.unavailable, zone.refusal]).toEqual(['Structure only.', null, null]);
      expect(zone.rows.map(row => [row.key, row.flow, row.proposed, row.operations, row.state, row.decided])).toEqual([
        ['b6f1d1c0', 'payment-webhooks', 'proposed on 2026-12-09 at 10:00', '3 operations', 'pending review', false],
        ['a0', 'refunds', 'proposed on 2026-12-09 at 10:00', '1 operation', 'rejected by Inès on 2026-12-11 at 14:25', true]
      ]);
      expect(zone.rows.map(row => row.decisions.map(decision => decision.text))).toEqual([
        ['Accept', 'Reject'], []
      ]);
      expect(zone.rows.map(row => [row.read.text, row.read.expanded, row.reading])).toEqual([['Read', false, null], ['Read', false, null]]);
      unmount();
    });

    it('shows no zone when no contract was proposed, and says when the list could not be read', async () => {
      const nothing = fakeFoundryApi();
      const empty = renderHook(() => useOverview({ api: nothing, labels: proposedLabels, language: 'en' }));
      const down = fakeFoundryApi({ proposedContracts: async () => { throw new Error('down'); } });
      const unread = renderHook(() => useOverview({ api: down, labels: proposedLabels, language: 'en' }));
      await waitFor(() => expect(unread.result.current.proposedContracts?.unavailable).toBe('Not read this time.'));
      expect(empty.result.current.proposedContracts).toBeNull();
      expect(unread.result.current.proposedContracts?.rows).toEqual([]);
      empty.unmount();
      unread.unmount();
    });

    it('unfolds a contract whole on Read, and folds it again', async () => {
      const asked: string[] = [];
      const api = fakeFoundryApi({
        proposedContracts: async () => ({ contracts: [pending] }),
        proposedContract: async id => {
          asked.push(id);
          return aProposedContract({ id, operations: [
            { method: 'POST', path: '/webhooks/payments', calls: 12, fields: [{ place: 'body', path: 'amount', required: true, types: ['integer'] }] },
            { method: 'GET', path: '/health', calls: 2, fields: [] }
          ] });
        }
      });
      const { result, unmount } = renderHook(() => useOverview({ api, labels: proposedLabels, language: 'en' }));
      await waitFor(() => expect(result.current.proposedContracts?.rows).toHaveLength(1));
      act(() => result.current.proposedContracts!.rows[0]!.read.run());
      await waitFor(() => expect(result.current.proposedContracts!.rows[0]!.reading).not.toBeNull());
      const row = result.current.proposedContracts!.rows[0]!;
      expect([row.read.text, row.read.expanded, asked]).toEqual(['Close', true, ['b6f1d1c0']]);
      expect(row.reading).toEqual({
        operations: [
          { key: 'POST /webhooks/payments', title: 'POST /webhooks/payments · 12 calls', fields: ['body amount · required · integer'] },
          { key: 'GET /health', title: 'GET /health · 2 calls', fields: ['no field'] }
        ],
        documentTitle: 'OpenAPI document',
        document: aProposedContract().document
      });
      act(() => result.current.proposedContracts!.rows[0]!.read.run());
      expect([result.current.proposedContracts!.rows[0]!.read.expanded, result.current.proposedContracts!.rows[0]!.reading]).toEqual([false, null]);
      unmount();
    });

    it('accepts a pending contract: its row takes the answer, then the list and the journal are read again', async () => {
      let listed = [pending];
      let journalReads = 0;
      const decidedAt = '2026-12-11T14:20:00Z';
      const api = fakeFoundryApi({
        proposedContracts: async () => ({ contracts: listed }),
        decisions: async () => {
          journalReads += 1;
          return { entries: journalReads > 1 ? [{ decision: 'accepted', reviewer: 'Inès', itemName: 'payment-webhooks.openapi.yaml', operation: '*', decidedAt }] : [] };
        },
        acceptProposedContract: async id => {
          listed = [{ ...pending, state: 'accepted', decidedBy: 'Inès', decidedAt }];
          return aProposedContract({ id, state: 'accepted', decidedBy: 'Inès', decidedAt });
        }
      });
      const { result, unmount } = renderHook(() => useOverview({
        api, labels: { ...proposedLabels, 'ui.overview.log.accepted': 'accepted {0}' }, language: 'en'
      }));
      await waitFor(() => expect(result.current.proposedContracts?.rows).toHaveLength(1));
      act(() => result.current.proposedContracts!.rows[0]!.decisions[0]!.run());
      expect(result.current.proposedContracts!.rows[0]!.decisions.map(decision => decision.disabled)).toEqual([true, true]);
      await waitFor(() => expect(result.current.log).toHaveLength(1));
      const row = result.current.proposedContracts!.rows[0]!;
      expect([row.state, row.decided, row.decisions, row.operations]).toEqual(['accepted by Inès on 2026-12-11 at 14:20', true, [], '3 operations']);
      expect(result.current.log[0]?.what).toBe('accepted payment-webhooks.openapi.yaml');
      expect(result.current.proposedContracts?.refusal).toBeNull();
      unmount();
    });

    it('rejects a pending contract without a reason', async () => {
      const rejectedWith: unknown[][] = [];
      let listed = [pending];
      let journalReads = 0;
      const api = fakeFoundryApi({
        proposedContracts: async () => ({ contracts: listed }),
        decisions: async () => {
          journalReads += 1;
          return { entries: [] };
        },
        rejectProposedContract: async (...parameters) => {
          rejectedWith.push(parameters);
          listed = [{ ...pending, state: 'rejected', decidedBy: 'Inès', decidedAt: '2026-12-11T14:25:00Z' }];
          return aProposedContract({ id: pending.id, state: 'rejected', decidedBy: 'Inès', decidedAt: '2026-12-11T14:25:00Z' });
        }
      });
      const { result, unmount } = renderHook(() => useOverview({ api, labels: proposedLabels, language: 'en' }));
      await waitFor(() => expect(result.current.proposedContracts?.rows).toHaveLength(1));
      act(() => result.current.proposedContracts!.rows[0]!.decisions[1]!.run());
      await waitFor(() => expect(journalReads).toBe(2));
      await waitFor(() => expect(result.current.proposedContracts!.rows[0]!.state).toBe('rejected by Inès on 2026-12-11 at 14:25'));
      expect(rejectedWith).toEqual([['b6f1d1c0']]);
      unmount();
    });

    it('shows a refused decision in the language of the page, then reads the list again', async () => {
      let reads = 0;
      const api = fakeFoundryApi({
        proposedContracts: async () => {
          reads += 1;
          return { contracts: [reads > 1 ? { ...rejected, id: pending.id, flow: pending.flow } : pending] };
        },
        acceptProposedContract: async () => {
          throw new FoundryRefusal('Ce contrat proposé est déjà décidé.', 'ProposedContractAlreadyDecided', []);
        }
      });
      const { result, unmount } = renderHook(() => useOverview({ api, labels: proposedLabels, language: 'en' }));
      await waitFor(() => expect(result.current.proposedContracts?.rows).toHaveLength(1));
      act(() => result.current.proposedContracts!.rows[0]!.decisions[0]!.run());
      await waitFor(() => expect(result.current.proposedContracts!.rows[0]!.decided).toBe(true));
      expect(result.current.proposedContracts?.refusal).toBe('Already decided.');
      expect(result.current.proposedContracts!.rows[0]!.state).toBe('rejected by Inès on 2026-12-11 at 14:25');
      unmount();
    });
  });
});
