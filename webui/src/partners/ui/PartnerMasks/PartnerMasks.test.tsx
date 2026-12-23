import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { PartnerOpeningsViewModel } from '../usePartnerOpeningsViewModel/usePartnerOpeningsViewModel';
import { PartnerMasks } from './PartnerMasks';

const labels: Record<string, string> = {
  'ui.partners.masks': 'Masqué aux partenaires', 'ui.partners.masks.none': 'Rien n\'est masqué.', 'ui.partners.mask.operation': 'Opération', 'ui.partners.mask.part': 'Élément à masquer',
  'ui.partners.mask.part.operation': 'Toute l\'opération', 'ui.partners.mask.submit': 'Masquer aux partenaires', 'ui.partners.mask.nothing': 'Aucune opération à masquer.'
};
const masked = { key: 'one', text: 'methods.delete', note: null, action: 'Lever le masque de methods.delete', lift: { operation: 'DELETE /methods/{id}', masked: false } };

function viewModel(overrides: Partial<PartnerOpeningsViewModel> = {}): PartnerOpeningsViewModel {
  return {
    label: key => labels[key] ?? key,
    shown: true, rows: [], changeable: true, busy: false, decide: vi.fn(), journal: [],
    masks: [masked, { ...masked, key: 'two', text: 'gone.get', note: 'absent du contrat en vigueur', action: 'Lever le masque de gone.get' }],
    lift: vi.fn(),
    masking: {
      operations: [{ value: 'POST /refunds', text: 'refunds.create · POST /refunds' }, { value: 'GET /methods', text: 'methods.list · GET /methods' }],
      operation: 'POST /refunds', chooseOperation: vi.fn(),
      groups: [{ name: 'Champs de la requête', parts: [{ value: 'field 0', text: 'amount, requis', disabled: true }, { value: 'field 1', text: 'note', disabled: false }] }],
      part: 'operation', choosePart: vi.fn(), mask: vi.fn()
    },
    ...overrides
  };
}

afterEach(cleanup);

describe('PartnerMasks', () => {
  it('lists what is masked, what the owner team must know of it, and lifts a mask', () => {
    const vm = viewModel();
    render(<PartnerMasks viewModel={vm} />);
    const items = within(screen.getByRole('list', { name: 'Masqué aux partenaires' })).getAllByRole('listitem');
    expect(items).toHaveLength(2);
    expect(within(items[1]!).getByText('absent du contrat en vigueur')).not.toBeNull();
    expect(within(items[0]!).queryByText('absent du contrat en vigueur')).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Lever le masque de methods.delete' }));
    expect(vm.lift).toHaveBeenCalledWith(masked);
  });

  it('chooses an operation, then the whole of it or one of its parts, and masks it', () => {
    const vm = viewModel();
    render(<PartnerMasks viewModel={vm} />);
    const form = screen.getByRole('form', { name: 'Masqué aux partenaires' });
    fireEvent.change(within(form).getByRole('combobox', { name: 'Opération' }), { target: { value: 'GET /methods' } });
    expect(vm.masking.chooseOperation).toHaveBeenCalledWith('GET /methods');
    const part = within(form).getByRole('combobox', { name: 'Élément à masquer' });
    expect((part as HTMLSelectElement).value).toBe('operation');
    const group = within(part).getByRole('group', { name: 'Champs de la requête' });
    expect((within(group).getByRole('option', { name: 'amount, requis' }) as HTMLOptionElement).disabled).toBe(true);
    fireEvent.change(part, { target: { value: 'field 1' } });
    expect(vm.masking.choosePart).toHaveBeenCalledWith('field 1');
    fireEvent.click(within(form).getByRole('button', { name: 'Masquer aux partenaires' }));
    expect(vm.masking.mask).toHaveBeenCalledTimes(1);
  });

  it('shows what is masked to a person outside the owner team, without any move', () => {
    render(<PartnerMasks viewModel={viewModel({ changeable: false, masking: { ...viewModel().masking, operations: [] } })} />);
    expect(screen.getAllByRole('listitem')).toHaveLength(2);
    expect([screen.queryAllByRole('button'), screen.queryAllByRole('combobox')]).toEqual([[], []]);
    expect(screen.queryByText('Aucune opération à masquer.')).toBeNull();
  });

  it('says when nothing is masked and when nothing is left to mask, and waits while a move is sent', () => {
    const { rerender } = render(<PartnerMasks viewModel={viewModel({ masks: [], masking: { ...viewModel().masking, operations: [] } })} />);
    expect(screen.getByText('Rien n\'est masqué.')).not.toBeNull();
    expect(screen.getByText('Aucune opération à masquer.')).not.toBeNull();
    expect([screen.queryByRole('list'), screen.queryByRole('form')]).toEqual([null, null]);
    rerender(<PartnerMasks viewModel={viewModel({ busy: true })} />);
    const controls = [...screen.getAllByRole('button'), ...screen.getAllByRole('combobox')] as (HTMLButtonElement | HTMLSelectElement)[];
    expect([controls.length, controls.every(control => control.disabled)]).toEqual([5, true]);
  });
});
