import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ExampleLine } from '../../application/operations';
import { ExampleTabs } from './ExampleTabs';

afterEach(cleanup);

const label = (key: string, ...parameters: unknown[]) => `[${[key, ...parameters].join(' ')}]`;
const line = (key: string, tab = key): ExampleLine => ({
  key, name: key, kind: 'nominal', technique: 'technique : Nominal', provenance: 'Valeurs vues dans le trafic de recette', standing: 'vérifié',
  by: 'relu par Inès le 2026-12-02', verified: true, badge: '✓ Rejoué dans Microcks', replayed: null, tab,
  exchange: { requestTitle: 'Requête', request: '{"amount":2500}', responseTitle: 'Réponse · 201', response: '{"refundId":"rf_7HK2Qa"}' }
});

describe('ExampleTabs', () => {
  it('names each tab, shows the request and the response of the one shown, then its facts in chips', () => {
    const [partial, tooHigh] = [line('remboursement-partiel'), line('montant-trop-eleve', 'montant-trop-eleve · 422')];
    render(<ExampleTabs label={label} operation="refunds.create" view={{ tabs: [partial, tooHigh], more: 0, shown: partial }} show={vi.fn()} showAll={vi.fn()} />);
    expect(screen.getAllByRole('tab').map(tab => tab.textContent)).toEqual(['remboursement-partiel', 'montant-trop-eleve · 422']);
    expect(screen.getByRole('tabpanel', { name: 'remboursement-partiel' }).querySelectorAll('pre')).toHaveLength(2);
    expect(screen.getByRole('list', { name: '[ui.operations.examples.facts remboursement-partiel]' }).textContent).toContain('Valeurs vues dans le trafic de recette');
    expect(screen.queryByRole('button', { name: /moreLabel/ })).toBeNull();
  });

  it('moves with the arrows, Home and End, and offers the others behind « +N »', () => {
    const show = vi.fn();
    const showAll = vi.fn();
    const tabs = ['a', 'b', 'c', 'd'].map(key => line(key));
    render(<ExampleTabs label={label} operation="refunds.create" view={{ tabs, more: 2, shown: tabs[0] ?? null }} show={show} showAll={showAll} />);
    fireEvent.keyDown(screen.getByRole('tab', { name: 'a' }), { key: 'ArrowLeft' });
    expect(show).toHaveBeenLastCalledWith('d');
    fireEvent.keyDown(screen.getByRole('tab', { name: 'a' }), { key: 'End' });
    expect(show).toHaveBeenLastCalledWith('d');
    fireEvent.keyDown(screen.getByRole('tab', { name: 'c' }), { key: 'Home' });
    expect(show).toHaveBeenLastCalledWith('a');
    fireEvent.keyDown(screen.getByRole('tab', { name: 'c' }), { key: 'Enter' });
    expect(show).toHaveBeenCalledTimes(3);
    fireEvent.click(screen.getByRole('button', { name: '[ui.operations.examples.moreLabel 2]' }));
    expect(showAll).toHaveBeenCalled();
    expect(screen.getByRole('button', { name: '[ui.operations.examples.moreLabel 2]' }).textContent).toBe('[ui.operations.examples.more 2]');
  });

  it('says the request and the response are not kept yet', () => {
    const kept = { ...line('a'), exchange: null };
    render(<ExampleTabs label={label} operation="refunds.create" view={{ tabs: [kept], more: 0, shown: kept }} show={vi.fn()} showAll={vi.fn()} />);
    expect(screen.getByText('[ui.operations.examples.noExchange]')).toBeTruthy();
  });
});
