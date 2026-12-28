import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ApiCard } from './ApiCard';
import type { CatalogueRow } from '../../application/catalogue';

const payments: CatalogueRow = {
  key: 'acme-payments 2.3.0', name: 'acme-payments', protocol: 'REST', protocolKey: 'rest', owner: 'payments-team', kind: 'team', version: 'v2.3.0',
  description: null, breaking: null, opens: 'operations'
};

const card = (row: Partial<CatalogueRow> = {}) => {
  const onOpen = vi.fn();
  render(<ApiCard row={{ ...payments, ...row }} label={(key, ...parameters) => `[${key}] ${parameters.join()}`} onOpen={onOpen} />);
  return { onOpen, shown: screen.getByRole('article', { name: row.name ?? 'acme-payments' }) };
};

afterEach(cleanup);

describe('ApiCard', () => {
  it('says which API it is, its name, its protocol, its owner and its version, and nothing of its other facts', () => {
    const { shown } = card();
    expect(within(shown).getByRole('heading', { level: 3 }).textContent).toBe('acme-payments');
    expect(shown.textContent).toBe('acme-paymentsRESTpayments-team · v2.3.0');
    expect(within(shown).queryByRole('list')).toBeNull();
  });

  it.each([['REST', 'rest'], ['Événements', 'event'], ['GraphQL', 'graphql']])('shows the type %s in the colour of its protocol', (protocol, protocolKey) => {
    const { shown } = card({ protocol, protocolKey });
    expect(within(shown).getByText(protocol).className).toBe(`protocol ${protocolKey}`);
  });

  // EP-001-S18 (FR-102): the description under the name, as text; nothing, not even an empty line, when the contract writes none.
  it('shows the description of the API as plain text, and nothing without one', () => {
    const { shown } = card({ description: '<b>Paiements</b> et remboursements' });
    expect(within(shown).getByText('<b>Paiements</b> et remboursements')).toBeTruthy();
    expect(within(shown).getByRole('button', { name: 'acme-payments' }).title).toBe('<b>Paiements</b> et remboursements');
    cleanup();
    expect(card().shown.querySelector('.description')).toBeNull();
  });

  // EP-001-S21 (FR-301): the one alert of the card.
  it('alerts of a breaking change, which opens the « Changements » of the API, and of nothing otherwise', () => {
    const { onOpen, shown } = card({ breaking: 'changement cassant' });
    fireEvent.click(within(shown).getByRole('button', { name: 'changement cassant' }));
    expect(onOpen).toHaveBeenCalledWith('changes', 'acme-payments');
    cleanup();
    expect(within(card().shown).getAllByRole('button')).toHaveLength(1);
  });

  it.each([
    ['operations', '[ui.catalogue.page.of] acme-payments'], ['changes', '[ui.catalogue.page.of] acme-payments'], ['proposed', '[ui.catalogue.proposal.of] acme-payments']
  ] as const)('opens « %s » from its name, which says so', (opens, title) => {
    const { onOpen, shown } = card({ opens });
    const name = within(shown).getByRole('button', { name: 'acme-payments' });
    expect(name.title).toBe(title);
    fireEvent.click(name);
    expect(onOpen).toHaveBeenCalledWith(opens, 'acme-payments');
  });
});
