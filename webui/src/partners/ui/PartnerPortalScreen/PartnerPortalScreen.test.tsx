import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PartnerOperation } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { PartnerPortalScreen } from './PartnerPortalScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.partnerPortal.intro': 'Vous voyez seulement les API ouvertes à {0}.', 'ui.partnerPortal.apis': 'API ouvertes à {0}',
  'ui.partnerPortal.empty': 'Aucune API n\'est encore ouverte à {0}.', 'ui.partnerPortal.version': 'version {0}', 'ui.partnerPortal.verified': 'vérifiée le {0}',
  'ui.partnerPortal.notFound': 'Page introuvable', 'ui.partnerPortal.back': 'Retour au portail partenaires',
  'ui.partnerPortal.operations': 'Opérations', 'ui.partnerPortal.operations.none': 'Aucune opération ouverte pour cette version.',
  'ui.partnerPortal.fields': 'Champs de la requête', 'ui.partnerPortal.examples': 'Exemples vérifiés',
  'ui.partnerPortal.examples.none': 'Aucun exemple vérifié pour cette opération.', 'ui.partnerPortal.backToApi': 'Retour à {0}',
  'ui.partnerPortal.markdown': 'Markdown pour un agent', 'ui.partnerPortal.markdown.download': 'Télécharger {0}', 'ui.operations.separator': ' · ',
  'ui.partnerPortal.example.reviewed': 'relu par l\'équipe propriétaire le {0}',
  'ui.partnerPortal.technique.boundary-values': 'valeurs limites', 'ui.operations.examples.technique': 'technique : {0}',
  'ui.operations.examples.nominal': 'nominal', 'ui.operations.field': 'Champ', 'ui.operations.type': 'Type', 'ui.operations.rule': 'Règle',
  'ui.operations.type.integer': 'entier', 'ui.operations.type.unit': '{0} en {1}', 'ui.operations.required': 'requis',
  'ui.operations.noField': 'Cette opération n\'attend ni paramètre ni corps de requête.', 'ui.operations.place.query': 'requête'
};
const payments = { name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z' };
const paymentsPage = { ...payments, description: 'Les paiements et remboursements.', operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements' }] };
const catalogue = { company: 'lumen-bank', name: 'Lumen Bank', apis: [payments] };
const refunds: PartnerOperation = {
  api: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z', operation: 'refunds.create', key: 'POST /refunds',
  group: 'remboursements', description: 'Rembourse un paiement.',
  fields: [{ name: 'amount', place: 'body', type: { kind: 'integer', items: null, format: null, unit: 'centimes' }, required: true,
    rules: { values: [], minimum: null, maximum: null, minLength: null, maxLength: null, pattern: null, minItems: null, maxItems: null } }],
  examples: [{ example: 'remboursement-partiel-25-eur', kind: 'nominal', status: null, technique: 'boundary-values', reviewedAt: '2027-01-05T10:00:00Z' }]
};

afterEach(cleanup);

describe('PartnerPortalScreen', () => {
  it('lists the APIs open to the company, each a link to its page', () => {
    render(<PartnerPortalScreen api={fakeFoundryApi()} catalogue={catalogue} labels={labels} opened={null} onRefusal={vi.fn()} />);
    const list = screen.getByRole('list', { name: 'API ouvertes à Lumen Bank' });
    const item = within(list).getByRole('listitem');
    expect(within(item).getByRole('link', { name: 'acme-payments' }).getAttribute('href')).toBe('#partners/acme-payments');
    expect(item.textContent).toContain('version 2.3.0');
    expect(item.textContent).toContain('vérifiée le 2026-12-10');
    expect(screen.getByText('Vous voyez seulement les API ouvertes à Lumen Bank.')).not.toBeNull();
  });

  it('says when no API is open yet', () => {
    render(<PartnerPortalScreen api={fakeFoundryApi()} catalogue={{ ...catalogue, apis: [] }} labels={labels} opened={null} onRefusal={vi.fn()} />);
    expect(screen.queryByRole('list')).toBeNull();
    expect(screen.getByText('Aucune API n\'est encore ouverte à Lumen Bank.')).not.toBeNull();
  });

  it('opens the page of an API open to the company, with the way back to the portal', async () => {
    render(<PartnerPortalScreen api={fakeFoundryApi({ partnerApi: async () => paymentsPage })} catalogue={catalogue} labels={labels} opened={{ api: 'acme-payments', operation: null }} onRefusal={vi.fn()} />);
    expect(await screen.findByRole('heading', { name: 'acme-payments' })).not.toBeNull();
    expect(screen.getByText('version 2.3.0')).not.toBeNull();
    expect(screen.getByRole('link', { name: 'Retour au portail partenaires' }).getAttribute('href')).toBe('#partners');
  });

  it('lists the operations of the API, each a link to its page, with its key and its group', async () => {
    render(<PartnerPortalScreen api={fakeFoundryApi({ partnerApi: async () => paymentsPage })} catalogue={catalogue} labels={labels} opened={{ api: 'acme-payments', operation: null }} onRefusal={vi.fn()} />);
    const operations = await screen.findByRole('list', { name: 'Opérations' });
    const item = within(operations).getByRole('listitem');
    expect(within(item).getByRole('link', { name: 'refunds.create' }).getAttribute('href')).toBe('#partners/acme-payments/refunds.create');
    expect(item.textContent).toContain('POST /refunds');
    expect(item.textContent).toContain('remboursements');
    expect(screen.getByText('Les paiements et remboursements.')).not.toBeNull();
  });

  it('says when no operation of the API is open yet', async () => {
    render(<PartnerPortalScreen api={fakeFoundryApi({ partnerApi: async () => ({ ...paymentsPage, description: null, operations: [] }) })} catalogue={catalogue} labels={labels} opened={{ api: 'acme-payments', operation: null }} onRefusal={vi.fn()} />);
    expect(await screen.findByText('Aucune opération ouverte pour cette version.')).not.toBeNull();
    expect(screen.queryByRole('list')).toBeNull();
  });

  it('opens the page of an operation: its fields, its verified examples reviewed by the owner team, its Markdown, the way back to its API', async () => {
    const zone = process.env.TZ;
    process.env.TZ = 'UTC';
    try {
      const partnerOperation = vi.fn(async () => refunds);
      render(<PartnerPortalScreen api={fakeFoundryApi({ partnerOperation })} catalogue={catalogue} labels={labels} opened={{ api: 'acme-payments', operation: 'refunds.create' }} onRefusal={vi.fn()} />);
      expect(await screen.findByRole('heading', { level: 2, name: 'refunds.create' })).not.toBeNull();
      expect(partnerOperation).toHaveBeenCalledWith('acme-payments', 'refunds.create');
      expect(screen.getByRole('link', { name: 'Retour à acme-payments' }).getAttribute('href')).toBe('#partners/acme-payments');
      expect(screen.getByText('version 2.3.0')).not.toBeNull();
      expect(screen.getByText('vérifiée le 2026-12-10')).not.toBeNull();
      expect(screen.getByText('POST /refunds')).not.toBeNull();
      expect(screen.getByText('Rembourse un paiement.')).not.toBeNull();
      const fields = screen.getByRole('table', { name: 'Champs de la requête' });
      expect(within(fields).getAllByRole('columnheader').map(header => header.textContent)).toEqual(['Champ', 'Type', 'Règle']);
      const amount = within(fields).getByRole('row', { name: /amount/ });
      expect(within(amount).getAllByRole('cell').map(cell => cell.textContent)).toEqual(['entier en centimes', 'requis']);
      const examples = screen.getByRole('list', { name: 'Exemples vérifiés' });
      expect(within(examples).getByRole('listitem').textContent)
        .toBe('remboursement-partiel-25-eurnominal · technique : valeurs limites · relu par l\'équipe propriétaire le 2027-01-05');
    } finally {
      process.env.TZ = zone;
    }
  });

  it('shows the Markdown of the operation for an agent once asked, read with the session of the page, and gives it to download', async () => {
    const partnerOperationContext = vi.fn(async () => '# refunds.create\n\nrelu par l\'équipe propriétaire le 2027-01-05');
    render(<PartnerPortalScreen api={fakeFoundryApi({ partnerOperation: async () => refunds, partnerOperationContext })} catalogue={catalogue} labels={labels}
      opened={{ api: 'acme-payments', operation: 'refunds.create' }} onRefusal={vi.fn()} />);
    expect(screen.queryByRole('region', { name: 'Markdown pour un agent' })).toBeNull();
    fireEvent.click(await screen.findByRole('button', { name: 'Markdown pour un agent' }));
    const markdown = await screen.findByRole('region', { name: 'Markdown pour un agent' });
    expect(partnerOperationContext).toHaveBeenCalledWith('acme-payments', 'refunds.create');
    expect(within(markdown).getByText(/relu par l'équipe propriétaire le 2027-01-05/).textContent)
      .toBe('# refunds.create\n\nrelu par l\'équipe propriétaire le 2027-01-05');
    const download = within(markdown).getByRole('link', { name: 'Télécharger refunds.create.md' });
    expect(download.getAttribute('download')).toBe('refunds.create.md');
    expect(download.getAttribute('href')).toMatch(/^data:text\/markdown;charset=utf-8,%23%20refunds\.create/);
  });

  it('says when the operation has no field nor verified example', async () => {
    render(<PartnerPortalScreen api={fakeFoundryApi({ partnerOperation: async () => ({ ...refunds, group: null, description: null, fields: [], examples: [] }) })}
      catalogue={catalogue} labels={labels} opened={{ api: 'acme-payments', operation: 'refunds.create' }} onRefusal={vi.fn()} />);
    expect(await screen.findByText('Aucun exemple vérifié pour cette opération.')).not.toBeNull();
    expect(screen.getByText('Cette opération n\'attend ni paramètre ni corps de requête.')).not.toBeNull();
    expect(screen.queryByRole('table')).toBeNull();
    expect(screen.queryByText('remboursements')).toBeNull();
  });

  it('says « Page introuvable » for an operation unknown or of an API not open, without its name, the way back to the portal', async () => {
    const { container } = render(<PartnerPortalScreen api={fakeFoundryApi({ partnerOperation: () => new Promise(() => {}) })} catalogue={catalogue} labels={labels} opened={{ api: 'acme-ledger', operation: 'entries.list' }} onRefusal={vi.fn()} />);
    expect(container.childElementCount).toBe(0);
    cleanup();
    render(<PartnerPortalScreen api={fakeFoundryApi()} catalogue={catalogue} labels={labels} opened={{ api: 'acme-ledger', operation: 'entries.list' }} onRefusal={vi.fn()} />);
    expect(await screen.findByRole('heading', { name: 'Page introuvable' })).not.toBeNull();
    expect(screen.queryByText(/acme-ledger|entries\.list/)).toBeNull();
    expect(screen.getByRole('link', { name: 'Retour au portail partenaires' }).getAttribute('href')).toBe('#partners');
  });

  it('says « Page introuvable » for an API not open, and nothing before Foundry answers', async () => {
    const { container } = render(<PartnerPortalScreen api={fakeFoundryApi({ partnerApi: () => new Promise(() => {}) })} catalogue={catalogue} labels={labels} opened={{ api: 'acme-orders', operation: null }} onRefusal={vi.fn()} />);
    expect(container.childElementCount).toBe(0);
    cleanup();
    render(<PartnerPortalScreen api={fakeFoundryApi({ partnerApi: async () => { throw new FoundryRefusal('Page introuvable', 'PageNotFound'); } })}
      catalogue={catalogue} labels={labels} opened={{ api: 'acme-orders', operation: null }} onRefusal={vi.fn()} />);
    expect(await screen.findByRole('heading', { name: 'Page introuvable' })).not.toBeNull();
    expect(screen.queryByText('acme-orders')).toBeNull();
  });
});
