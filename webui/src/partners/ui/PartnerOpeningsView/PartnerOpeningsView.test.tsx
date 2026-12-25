import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { PartnerOpeningsViewModel } from '../usePartnerOpeningsViewModel/usePartnerOpeningsViewModel';
import { PartnerOpeningsView } from './PartnerOpeningsView';

const labels: Record<string, string> = {
  'ui.partners.title': 'Ouverture aux partenaires', 'ui.partners.intro': 'Interne par défaut.', 'ui.partners.company': 'Entreprise', 'ui.partners.state': 'État',
  'ui.partners.none': 'Aucune entreprise partenaire n\'est déclarée.', 'ui.partners.delay': 'Dans les 5 minutes.', 'ui.partners.journal': 'Journal des décisions',
  'ui.partners.confirm': 'Confirmer', 'ui.partners.dismiss': 'Écarter', 'ui.partners.awaiting': 'À confirmer : revenue par un import.',
  'ui.partners.journal.empty': 'Aucune décision : l\'API est interne.'
};

function viewModel(overrides: Partial<PartnerOpeningsViewModel> = {}): PartnerOpeningsViewModel {
  return {
    label: key => labels[key] ?? key,
    shown: true,
    rows: [
      { company: 'lumen-bank', name: 'Lumen Bank', open: true, awaiting: false, state: 'ouverte', action: 'Refermer à Lumen Bank' },
      { company: 'orion-credit', name: 'Orion Credit', open: false, awaiting: false, state: 'non ouverte', action: 'Ouvrir à Orion Credit' }
    ],
    changeable: true,
    missingRight: null,
    busy: false,
    decide: vi.fn(),
    answer: vi.fn(),
    answered: '',
    awaiting: false,
    titleNode: () => {},
    journal: [{ key: 'one', text: 'Inès · 2026-12-10 · Lumen Bank · ouverture' }],
    masks: [],
    lift: vi.fn(), withheld: null, guidesWithheld: null, status: '', headingNode: () => {},
    masking: { operations: [], operation: '', chooseOperation: vi.fn(), groups: [], part: 'operation', choosePart: vi.fn(), mask: vi.fn(), submitNode: () => {} },
    ...overrides
  };
}

afterEach(cleanup);

describe('PartnerOpeningsView', () => {
  it('shows nothing before the tab is read', () => {
    const { container } = render(<PartnerOpeningsView viewModel={viewModel({ shown: false })} />);
    expect(container.childElementCount).toBe(0);
  });

  it('shows each company, whether the API is open to it, the move of the owner team, the delay and the journal', () => {
    const vm = viewModel();
    render(<PartnerOpeningsView viewModel={vm} />);
    const section = screen.getByRole('region', { name: 'Ouverture aux partenaires' });
    const lumen = within(section).getByRole('row', { name: /Lumen Bank/ });
    expect(within(lumen).getByRole('cell', { name: 'ouverte' })).not.toBeNull();
    fireEvent.click(within(lumen).getByRole('button', { name: 'Refermer à Lumen Bank' }));
    expect(vm.decide).toHaveBeenCalledWith('lumen-bank', false);
    fireEvent.click(screen.getByRole('button', { name: 'Ouvrir à Orion Credit' }));
    expect(vm.decide).toHaveBeenCalledWith('orion-credit', true);
    expect(screen.getByText('Dans les 5 minutes.')).not.toBeNull();
    expect(within(screen.getByRole('list', { name: 'Journal des décisions' })).getByRole('listitem').textContent).toBe('Inès · 2026-12-10 · Lumen Bank · ouverture');
  });

  it('gives no move to a person outside the owner team, and waits while a move is sent', () => {
    const { rerender } = render(<PartnerOpeningsView viewModel={viewModel({ changeable: false })} />);
    expect(screen.queryAllByRole('button')).toEqual([]);
    expect(screen.queryByText('Dans les 5 minutes.')).toBeNull();
    rerender(<PartnerOpeningsView viewModel={viewModel({ busy: true })} />);
    expect(screen.getAllByRole('button').every(button => (button as HTMLButtonElement).disabled)).toBe(true);
  });

  it('A2.2: shows Lucas, Contributor of the owner team, the moves disabled with the right missing', () => {
    const reason = 'Il vous manque le droit « Partenaires : Gérer » dans payments-team.';
    render(<PartnerOpeningsView viewModel={viewModel({ changeable: false, missingRight: reason })} />);
    const moves = screen.getAllByRole('button');
    expect(moves.map(move => move.textContent)).toEqual(['Refermer à Lumen Bank', 'Ouvrir à Orion Credit']);
    expect(moves.map(move => [(move as HTMLButtonElement).disabled, move.getAttribute('aria-describedby')])).toEqual(moves.map(() => [true, screen.getByText(reason).id]));
    expect(screen.queryByText('Dans les 5 minutes.')).toBeNull();
  });

  it('#884: an opening an import proposed is confirmed or dismissed, each button named by its company, what it means said', () => {
    const awaiting = { company: 'lumen-bank', name: 'Lumen Bank', open: false, awaiting: true, state: 'à confirmer', action: 'Ouvrir à Lumen Bank' };
    const vm = viewModel({ rows: [awaiting], awaiting: true, answered: 'Orion Credit : ouverture confirmée' });
    const { rerender } = render(<PartnerOpeningsView viewModel={vm} />);
    expect(screen.getByRole('cell', { name: 'à confirmer' })).not.toBeNull();
    expect(screen.queryByRole('button', { name: 'Ouvrir à Lumen Bank' })).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Confirmer', description: 'Lumen Bank' }));
    fireEvent.click(screen.getByRole('button', { name: 'Écarter', description: 'Lumen Bank' }));
    expect(vi.mocked(vm.answer).mock.calls).toEqual([[awaiting, true], [awaiting, false]]);
    expect(screen.getByText('À confirmer : revenue par un import.')).not.toBeNull();
    expect(screen.getAllByRole('status')[0]!.textContent).toBe('Orion Credit : ouverture confirmée');
    rerender(<PartnerOpeningsView viewModel={{ ...vm, changeable: false, missingRight: 'Il vous manque le droit' }} />);
    const answers = screen.getAllByRole('button', { description: 'Lumen Bank Il vous manque le droit' });
    expect(answers.map(answer => [answer.textContent, (answer as HTMLButtonElement).disabled])).toEqual([['Confirmer', true], ['Écarter', true]]);
    rerender(<PartnerOpeningsView viewModel={{ ...vm, changeable: false, missingRight: null }} />);
    expect(screen.queryAllByRole('button')).toEqual([]);
  });

  it('says when no company is declared and when no decision was made', () => {
    render(<PartnerOpeningsView viewModel={viewModel({ rows: [], journal: [] })} />);
    expect(screen.queryByRole('table')).toBeNull();
    expect(screen.getByText('Aucune entreprise partenaire n\'est déclarée.')).not.toBeNull();
    expect(screen.getByText('Aucune décision : l\'API est interne.')).not.toBeNull();
    expect(screen.queryByText('Dans les 5 minutes.')).toBeNull();
  });
});
