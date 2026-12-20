import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { PartnerPortalScreen } from './PartnerPortalScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.partnerPortal.intro': 'Vous voyez seulement les API ouvertes à {0}.', 'ui.partnerPortal.apis': 'API ouvertes à {0}',
  'ui.partnerPortal.empty': 'Aucune API n\'est encore ouverte à {0}.', 'ui.partnerPortal.version': 'version {0}', 'ui.partnerPortal.verified': 'vérifiée le {0}',
  'ui.partnerPortal.notFound': 'Page introuvable', 'ui.partnerPortal.back': 'Retour au portail partenaires'
};
const payments = { name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z' };
const catalogue = { company: 'lumen-bank', name: 'Lumen Bank', apis: [payments] };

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
    render(<PartnerPortalScreen api={fakeFoundryApi({ partnerApi: async () => payments })} catalogue={catalogue} labels={labels} opened="acme-payments" onRefusal={vi.fn()} />);
    expect(await screen.findByRole('heading', { name: 'acme-payments' })).not.toBeNull();
    expect(screen.getByText('version 2.3.0')).not.toBeNull();
    expect(screen.getByRole('link', { name: 'Retour au portail partenaires' }).getAttribute('href')).toBe('#partners');
  });

  it('says « Page introuvable » for an API not open, and nothing before Foundry answers', async () => {
    const { container } = render(<PartnerPortalScreen api={fakeFoundryApi({ partnerApi: () => new Promise(() => {}) })} catalogue={catalogue} labels={labels} opened="acme-orders" onRefusal={vi.fn()} />);
    expect(container.childElementCount).toBe(0);
    cleanup();
    render(<PartnerPortalScreen api={fakeFoundryApi({ partnerApi: async () => { throw new FoundryRefusal('Page introuvable', 'PageNotFound'); } })}
      catalogue={catalogue} labels={labels} opened="acme-orders" onRefusal={vi.fn()} />);
    expect(await screen.findByRole('heading', { name: 'Page introuvable' })).not.toBeNull();
    expect(screen.queryByText('acme-orders')).toBeNull();
  });
});
