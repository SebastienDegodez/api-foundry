import { describe, expect, it, vi } from 'vitest';
import type { ApiChange, PartnerChanges, PartnerGuide } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { partnerNotices, partnerVersionBlocks, readPartnerChanges } from './partnerChanges';

const labels = {
  'ui.partnerPortal.notice': 'Changement cassant sur {0} · {1} · {2}', 'ui.partnerPortal.changes.required': '{0} devient obligatoire dans {1}',
  'ui.partnerPortal.changes.removed': '{0} est retirée', 'ui.partnerPortal.changes.in': '{0} dans {1}', 'ui.changes.versions': '{0} → {1}',
  'ui.partnerPortal.changes.proposed': '{0} (proposée)', 'ui.partnerPortal.changes.noCall': 'aucun exemple d\'appel',
  'ui.calendar.servedUntil': '{0} servie jusqu\'au {1}', 'ui.migrationGuides.before': 'Avant ({0})', 'ui.migrationGuides.after': 'Après ({0})',
  'ui.migrationGuides.removed': 'cette opération n\'existe plus dans {0}', 'ui.partnerPortal.example.reviewed': 'relu par l\'équipe propriétaire le {0}',
  'ui.changes.change.property.response.removed': 'champ {0} retiré de la réponse', 'ui.compatibility.change.required.removed': '{1} n\'est plus requis',
  'ui.compatibility.change.required.added': '{1} devient requis',
  'ui.changes.change.enum-value.request.removed': '{1} retirée de l\'énumération {0} de la requête',
  'ui.partnerPortal.changes.unsaid.enum-value.request.removed': 'une valeur retirée de l\'énumération {0} de la requête',
  'ui.partnerPortal.changes.unsaid.enum-value.response.removed': 'une valeur retirée de l\'énumération {0} de la réponse',
  'ui.compatibility.change.type.removed': '{1} n\'est plus de type {0}',
  'ui.partnerPortal.changes.unsaid.type.request.removed': 'un type n\'est plus accepté pour {0} de la requête'
};
const required: ApiChange = { part: 'request', location: ['body', 'reason'], kind: 'required', value: '', sign: 'added', verdict: 'breaking' };
const guide: PartnerGuide = { reviewedOn: '2026-12-15', explanation: 'Envoyez reason.', before: 'Amount = 1250', after: 'Reason = RefundReason.CustomerRequest' };
const changes = (change: Partial<ApiChange> = {}, written: Partial<PartnerGuide> = {}, servedUntil: string | null = '2027-03-31'): PartnerChanges => ({
  api: 'acme-payments',
  versions: [{ currentVersion: '2.3.0', proposedVersion: '3.0.0', proposed: false, servedUntil, changes: [{ operation: 'refunds.create', change: { ...required, ...change }, guide: { ...guide, ...written } }] }]
});
const textOf = (change: Partial<ApiChange>) => partnerVersionBlocks(labels, changes(change))[0]?.changes[0]?.text;

describe('the breaking changes at the partner portal', () => {
  it('writes each notice with its API, its operation and its day, leading to the changes of the API', () => {
    const catalogue = { company: 'lumen-bank', name: 'Lumen Bank', apis: [], notices: [{ api: 'acme payments', operation: 'refunds.create', publishedOn: '2026-12-15' }] };
    expect(partnerNotices(labels, catalogue)).toEqual([
      { text: 'Changement cassant sur acme payments · refunds.create · 2026-12-15', href: '#partner-changes/acme%20payments' }
    ]);
    expect(partnerNotices(labels, { company: 'lumen-bank', name: 'Lumen Bank', apis: [] })).toEqual([]);
  });

  it('reads the changes of an API from its gateway', async () => {
    const answer = changes();
    const partnerChanges = vi.fn(async () => answer);
    expect(await readPartnerChanges(fakeFoundryApi({ partnerChanges }), 'acme-payments')).toBe(answer);
    expect(partnerChanges).toHaveBeenCalledWith('acme-payments');
  });

  it('writes a version, its end date once announced, and each change with its guide', () => {
    expect(partnerVersionBlocks(labels, changes())).toEqual([{
      key: '0 v2.3.0 → v3.0.0', title: 'v2.3.0 → v3.0.0', served: 'v2.3.0 servie jusqu\'au 2027-03-31',
      changes: [{
        key: '0 reason devient obligatoire dans refunds.create', text: 'reason devient obligatoire dans refunds.create', explanation: 'Envoyez reason.', noCall: null, removed: null, reviewed: 'relu par l\'équipe propriétaire le 2026-12-15',
        before: { title: 'Avant (v2.3.0)', code: 'Amount = 1250' }, after: { title: 'Après (v3.0.0)', code: 'Reason = RefundReason.CustomerRequest' }
      }]
    }]);
    expect(partnerVersionBlocks(labels, changes({}, {}, null))[0]?.served).toBeNull();
  });

  it('names once a version that a change keeps', () => {
    const kept = changes();
    const same = { ...kept, versions: [{ ...kept.versions[0]!, proposedVersion: '2.3.0' }] };
    expect(partnerVersionBlocks({ ...labels, 'ui.changes.versions.same': '{0}, même version' }, same)[0]?.title).toBe('v2.3.0, même version');
  });

  it('marks a version only proposed, until its pull request is merged', () => {
    const proposed = { ...changes(), versions: changes().versions.map(version => ({ ...version, proposed: true })) };
    expect(partnerVersionBlocks(labels, proposed)[0]).toMatchObject({ key: '0 v2.3.0 → v3.0.0 (proposée)', title: 'v2.3.0 → v3.0.0 (proposée)' });
  });

  it('names the field by its path in the body, and words any other change as the « Changements » page does', () => {
    expect(textOf({ location: ['body', 'customer', 'email'] })).toBe('customer.email devient obligatoire dans refunds.create');
    expect(textOf({ location: ['body', 'lines', '[]', 'sku'] })).toBe('lines[].sku devient obligatoire dans refunds.create');
    expect(textOf({ location: ['body', 'body'] })).toBe('body devient obligatoire dans refunds.create');
    expect(textOf({ location: ['query', 'body'] })).toBe('query.body devient obligatoire dans refunds.create');
    expect(textOf({ location: ['body'] })).toBe('body devient requis dans refunds.create');
    expect(textOf({ sign: 'removed' })).toBe('body.reason n\'est plus requis dans refunds.create');
    expect(textOf({ part: '201' })).toBe('body.reason devient requis dans refunds.create');
    expect(textOf({ part: '201', kind: 'property', sign: 'removed' })).toBe('champ reason retiré de la réponse dans refunds.create');
    expect(textOf({ location: [], kind: 'operation', sign: 'removed' })).toBe('refunds.create est retirée');
  });

  it('says what changed without the value, when Foundry left it out for the company', () => {
    const value = { location: ['body', 'reason'], kind: 'enum-value', sign: 'removed' };
    expect(textOf({ ...value, value: 'CUSTOMER' })).toBe('CUSTOMER retirée de l\'énumération reason de la requête dans refunds.create');
    expect(textOf({ ...value, value: '' })).toBe('une valeur retirée de l\'énumération reason de la requête dans refunds.create');
    expect(textOf({ ...value, value: '', part: '201' })).toBe('une valeur retirée de l\'énumération reason de la réponse dans refunds.create');
    expect(textOf({ location: ['body', 'customer', 'kind'], kind: 'type', sign: 'removed', value: '' })).toBe('un type n\'est plus accepté pour customer.kind de la requête dans refunds.create');
    expect(textOf({ location: ['body'], kind: 'type', sign: 'removed', value: '' })).toBe('un type n\'est plus accepté pour body de la requête dans refunds.create');
  });

  it('says that an operation is gone when its guide has no call after, and shows no call where none may be read', () => {
    const [gone, silent, added] = [{ after: null }, { explanation: null, before: null, after: null }, { before: null }].map(written => partnerVersionBlocks(labels, changes({}, written))[0]?.changes[0]);
    expect([gone?.before?.code, gone?.after, gone?.removed]).toEqual(['Amount = 1250', null, 'cette opération n\'existe plus dans v3.0.0']);
    expect([silent?.explanation, silent?.before, silent?.after, silent?.removed]).toEqual([null, null, null, null]);
    expect([silent, gone, added].map(change => change?.noCall)).toEqual(['aucun exemple d\'appel', null, null]);
  });
});
