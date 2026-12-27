import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ApiCard, type ApiCardProps } from './ApiCard';
import type { CatalogueRow } from '../../application/catalogue';

const payments: CatalogueRow = {
  key: 'acme-payments 2.3.0', name: 'acme-payments', protocol: 'REST', protocolKey: 'rest', owner: 'payments-team', kind: 'team', version: 'v2.3.0', description: null,
  imported: 'importée le 2026-12-09 à 10:12', audit: 'audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20', auditFailed: false,
  proposal: null, divergences: '1 écart cassant · 3 non cassants, dont 1 accepté · vérifié il y a 40 min', operations: true,
  examples: '12 exemples relus et livrés au 2026-12-08', divergencesTone: 'warn', auditTone: 'warn', examplesTone: 'ok', breaking: null, scores: [], contribution: null
};
const events: CatalogueRow = {
  ...payments, key: 'orders-events 1.2.0', name: 'orders-events', protocol: 'Événements', protocolKey: 'event', owner: 'orders-team', kind: 'team',
  version: 'v1.2.0', audit: null, divergences: null, operations: false, examples: 'aucun exemple relu et livré',
  divergencesTone: null, auditTone: null, examplesTone: 'none'
};
const loyalty: CatalogueRow = {
  ...payments, key: 'loyalty-points 0.1.0', name: 'loyalty-points', owner: 'loyalty-team', version: 'v0.1.0', imported: 'sans contrat',
  audit: 'pas encore audité', proposal: 'contrat proposé : en revue depuis le 2026-12-04', divergences: 'pas de trafic observé', operations: false,
  examples: 'aucun exemple relu et livré', divergencesTone: 'none', auditTone: 'none', examplesTone: 'none'
};

const card = (row: CatalogueRow, overrides: Partial<ApiCardProps> = {}) =>
  render(<ApiCard row={row} label={key => `[${key}]`} onChanges={vi.fn()} onOperations={vi.fn()} onProposed={vi.fn()} {...overrides} />);

afterEach(cleanup);

describe('ApiCard', () => {
  // EP-001-S18 (FR-102): the description under the name, as text; nothing, not even an empty line, when the contract writes none.
  it('shows the description of the API under its name as plain text, and nothing without one', () => {
    const { container, rerender } = card({ ...payments, description: '<b>Paiements</b> et remboursements' });
    const description = container.querySelector('article > p.description');
    expect(description?.textContent).toBe('<b>Paiements</b> et remboursements');
    expect(description?.querySelector('b')).toBeNull();
    expect(description?.previousElementSibling?.tagName).toBe('HEADER');
    rerender(<ApiCard row={{ ...payments, description: null }} label={key => `[${key}]`} onChanges={vi.fn()} onOperations={vi.fn()} onProposed={vi.fn()} />);
    expect(container.querySelector('.description')).toBeNull();
  });

  // EP-001-S21 (FR-301): « changement cassant » in the header of the card while a version proposed breaks; nothing otherwise.
  it('carries « changement cassant » beside its protocol when a version proposed breaks, nothing otherwise', () => {
    const { container, rerender } = card({ ...payments, breaking: 'changement cassant' });
    expect(within(container.querySelector('header')!).getByText('changement cassant').className).toBe('breaking');
    rerender(<ApiCard row={payments} label={key => `[${key}]`} onChanges={vi.fn()} onOperations={vi.fn()} onProposed={vi.fn()} />);
    expect(within(container.querySelector('header')!).queryByText('changement cassant')).toBeNull();
  });

  it('titles the card with the name of the API and its protocol, then its owner and version, as the mock-up does', () => {
    const { container } = card(payments);
    const article = container.querySelector('article.api-card');
    const title = article?.querySelector('header h3');
    expect(article?.getAttribute('aria-labelledby')).toBe(title?.id);
    expect(title?.textContent).toBe('acme-payments');
    expect(article?.querySelector('header .protocol.rest')?.textContent).toBe('REST');
    expect([...container.querySelectorAll('.meta > *')].map(chip => [chip.className, chip.textContent]))
      .toEqual([['owner team', 'payments-team'], ['version', 'v2.3.0']]);
    expect(container.querySelector('a')).toBeNull();
  });

  it('lists the status of its contract for the agents and for the humans, then what Foundry and Microcks add, and nothing without points', () => {
    const scores: CatalogueRow['scores'] = [
      { audience: 'agents', name: 'Agents', status: 'Agentic native · 93 %' }, { audience: 'humans', name: 'Humains', status: 'Prête · 84 %' }];
    const { unmount } = card({ ...payments, scores, contribution: '+10 avec Foundry et Microcks' });
    expect(within(screen.getByRole('list', { name: '[ui.catalogue.scores.of]' })).getAllByRole('listitem').map(item => item.textContent))
      .toEqual(['Agents Agentic native · 93 %', 'Humains Prête · 84 %', '+10 avec Foundry et Microcks']);
    unmount();
    card(payments);
    expect(screen.queryByRole('list', { name: '[ui.catalogue.scores.of]' })).toBeNull();
  });

  it('writes its divergences, examples and audit, each with its tone, then its import date', () => {
    const { container } = card(payments);
    expect([...container.querySelectorAll('ul.facts li')].map(fact => [fact.className, fact.textContent])).toEqual([
      ['divergences warn', '1 écart cassant · 3 non cassants, dont 1 accepté · vérifié il y a 40 min'],
      ['examples ok', '12 exemples relus et livrés au 2026-12-08'],
      ['audit warn', 'audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20'],
      ['imported', 'importée le 2026-12-09 à 10:12']]);
    // AC-04 of EP-001-S07: the examples of a card are « relus et livrés », never « vérifiés ».
    expect(container.querySelector('.examples')?.textContent).not.toMatch(/vérifié/);
  });

  it('marks a failed audit', () => {
    const { container } = card({ ...payments, auditFailed: true });
    expect(container.querySelector('li.audit')?.className).toBe('audit warn failed');
  });

  it('writes neither divergences nor audit nor operations for an Events API, and its colour by its protocol', () => {
    const { container } = card(events);
    expect([...container.querySelectorAll('ul.facts li')].map(fact => fact.className)).toEqual(['examples none', 'imported']);
    expect(container.querySelector('.protocol.event')?.textContent).toBe('Événements');
    expect(container.querySelector('.owner.team')?.textContent).toBe('orders-team');
    expect(container.querySelector('button.operations')).toBeNull();
  });

  // A4.2 (AC-01, AC-02): an API no team owns has no « Changements » to read: its name opens its page.
  it('writes only when an API without owner was imported, and opens its page from its name', () => {
    const onChanges = vi.fn();
    const onOperations = vi.fn();
    render(<ApiCard row={{ ...payments, name: 'api-stock', owner: 'Sans propriétaire', kind: 'common', divergences: null, examples: null, audit: null, operations: false }}
      label={(key, ...parameters) => `[${key}] ${parameters.join()}`} onChanges={onChanges} onOperations={onOperations} onProposed={vi.fn()} />);
    const shown = screen.getByRole('article', { name: 'api-stock' });
    expect(within(shown).getAllByRole('listitem').map(fact => fact.textContent)).toEqual(['importée le 2026-12-09 à 10:12']);
    expect(within(shown).getByText('Sans propriétaire').className).toBe('owner common');
    const name = within(shown).getByRole('button');
    expect([name.textContent, name.title]).toEqual(['api-stock', '[ui.catalogue.page.of] api-stock']);
    fireEvent.click(name);
    expect(onOperations).toHaveBeenCalledWith('api-stock');
    expect(onChanges).not.toHaveBeenCalled();
  });

  it('opens the « Changements » page of the API from its name', () => {
    const onChanges = vi.fn();
    const { container } = card(payments, { onChanges });
    const name = container.querySelector<HTMLButtonElement>('h3 button')!;
    expect(name.title).toBe('[ui.catalogue.changes.of]');
    fireEvent.click(name);
    expect(onChanges).toHaveBeenCalledWith('acme-payments');
  });

  it('opens the page of the operations of the API from its « Opérations » button', () => {
    const onOperations = vi.fn();
    const { container } = card(payments, { onOperations });
    const button = container.querySelector<HTMLButtonElement>('button.operations')!;
    expect([button.textContent, button.title, button.className]).toEqual(['[ui.catalogue.operations]', '[ui.catalogue.operations.of]', 'secondary small operations']);
    fireEvent.click(button);
    expect(onOperations).toHaveBeenCalledWith('acme-payments');
  });

  it('writes an API without contract « sans contrat » with the dated review of its proposed contract, which opens it, and no import date', () => {
    const onProposed = vi.fn();
    const onChanges = vi.fn();
    const { container } = card(loyalty, { onProposed, onChanges });
    expect(container.querySelector('.meta .without-contract')?.textContent).toBe('sans contrat');
    const proposal = container.querySelector<HTMLButtonElement>('.meta button.proposal')!;
    expect([proposal.textContent, proposal.title]).toEqual(['contrat proposé : en revue depuis le 2026-12-04', '[ui.catalogue.proposal.of]']);
    fireEvent.click(proposal);
    expect(onProposed).toHaveBeenCalledWith('loyalty-points');
    expect(onChanges).not.toHaveBeenCalled();
    expect(container.querySelector('li.imported')).toBeNull();
    expect(container.querySelector('button.operations')).toBeNull();
  });
});
