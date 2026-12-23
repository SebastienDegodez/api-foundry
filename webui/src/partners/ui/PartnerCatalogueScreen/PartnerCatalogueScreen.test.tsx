import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { PartnerSearch } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { PartnerCatalogueScreen } from './PartnerCatalogueScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.partnerPortal.search': 'Chercher', 'ui.partnerPortal.search.results': 'Résultats', 'ui.partnerPortal.search.failed': 'La recherche n\'a pas répondu.',
  'ui.search.noneFor': 'Aucun résultat pour « {0} »', 'ui.search.more': '{0} résultats sur {1}', 'ui.search.kind.operation': 'Opération', 'ui.partnerPortal.apis': 'API ouvertes à {0}'
};
const catalogue = { company: 'lumen-bank', name: 'Lumen Bank', apis: [{ name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z' }] };
const refunds = { kind: 'operation' as const, ...catalogue.apis[0]!, operation: 'refunds.create', field: null };

function open(searchPartnerCatalogue: (text: string) => Promise<PartnerSearch>) {
  render(<PartnerCatalogueScreen api={fakeFoundryApi({ searchPartnerCatalogue })} catalogue={catalogue} labels={labels} />);
  return (text: string) => fireEvent.change(screen.getByRole('searchbox', { name: 'Chercher' }), { target: { value: text } });
}

afterEach(cleanup);

describe('the search of the « Portail partenaires »', () => {
  it('finds nothing before a term is typed, then a link to the page of each name found, and nothing once the field is empty again', async () => {
    const searched = vi.fn(async () => ({ results: [refunds], total: 1 }));
    const type = open(searched);
    expect([screen.queryByRole('list', { name: 'Résultats' }), screen.getByRole('status').textContent, searched.mock.calls.length]).toEqual([null, '', 0]);
    type(' refunds ');
    const item = within(await screen.findByRole('list', { name: 'Résultats' })).getByRole('listitem');
    expect(searched).toHaveBeenCalledWith('refunds');
    expect(within(item).getByRole('link', { name: 'refunds.create' }).getAttribute('href')).toBe('#partners/acme-payments/refunds.create');
    expect(item.textContent).toBe('refunds.createOpérationacme-payments');
    expect(screen.getByRole('status').textContent).toBe('');
    expect(screen.getByRole('list', { name: 'API ouvertes à Lumen Bank' })).not.toBeNull();
    type('  ');
    expect(screen.queryByRole('list', { name: 'Résultats' })).toBeNull();
    expect(searched).toHaveBeenCalledTimes(1);
  });

  it('says that a name finds nothing, the same words for one masked and one that exists nowhere', async () => {
    const type = open(async () => ({ results: [], total: 0 }));
    type('methods.delete');
    await waitFor(() => expect(screen.getByRole('status').textContent).toBe('Aucun résultat pour « methods.delete »'));
    type('methods.purge');
    await waitFor(() => expect(screen.getByRole('status').textContent).toBe('Aucun résultat pour « methods.purge »'));
    expect(screen.queryByRole('list', { name: 'Résultats' })).toBeNull();
  });

  it('says how many it found when it shows fewer, and that Foundry did not answer', async () => {
    const type = open(text => text === 'a' ? Promise.resolve({ results: [refunds], total: 60 }) : Promise.reject(new Error('down')));
    type('a');
    await waitFor(() => expect(screen.getByRole('status').textContent).toBe('1 résultats sur 60'));
    type('b');
    await waitFor(() => expect(screen.getByRole('status').textContent).toBe('La recherche n\'a pas répondu.'));
    expect(screen.queryByRole('list', { name: 'Résultats' })).toBeNull();
  });

  it('drops an answer that comes after the text changed, and after the end of the screen', async () => {
    const answers: Record<string, (found: PartnerSearch) => void> = {};
    const fail: Record<string, (error: Error) => void> = {};
    const type = open(text => new Promise((resolve, reject) => { answers[text] = resolve; fail[text] = reject; }));
    type('a');
    type('b');
    await act(async () => answers.b!({ results: [], total: 0 }));
    await act(async () => answers.a!({ results: [refunds], total: 1 }));
    expect(screen.queryByRole('link', { name: 'refunds.create' })).toBeNull();
    expect(screen.getByRole('status').textContent).toBe('Aucun résultat pour « b »');
    type('c');
    cleanup();
    await act(async () => fail.c!(new Error('down')));
    expect(screen.queryByRole('status')).toBeNull();
  });
});
