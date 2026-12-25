import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { PartnerOpenings } from '../../../shared/kernel/foundry';
import { FoundryRefusal } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { PartnerOpeningsScreen } from '../PartnerOpeningsScreen/PartnerOpeningsScreen';
import type { PartnerOpeningsViewModel } from '../usePartnerOpeningsViewModel/usePartnerOpeningsViewModel';
import { PartnerMasks } from './PartnerMasks';

const labels: Record<string, string> = {
  'ui.partners.masks': 'Masqué aux partenaires', 'ui.partners.masks.none': 'Rien n\'est masqué.', 'ui.partners.mask.operation': 'Opération', 'ui.partners.mask.part': 'Élément à masquer',
  'ui.partners.mask.part.operation': 'Toute l\'opération', 'ui.partners.mask.submit': 'Masquer aux partenaires', 'ui.partners.mask.nothing': 'Aucune opération à masquer.'
};
const masked = { key: 'one', text: 'methods.delete', note: null, action: 'Lever le masque de methods.delete', lift: {
  mask: { operation: 'DELETE /methods/{id}', name: 'methods.delete', field: null, example: null }, move: { operation: 'DELETE /methods/{id}', masked: false }
} };

function viewModel(overrides: Partial<PartnerOpeningsViewModel> = {}): PartnerOpeningsViewModel {
  return {
    label: key => labels[key] ?? key,
    shown: true, rows: [], changeable: true, missingRight: null, busy: false, decide: vi.fn(), answer: vi.fn(), answered: '', awaiting: false, titleNode: () => {}, journal: [],
    masks: [masked, { ...masked, key: 'two', text: 'gone.get', note: 'absent du contrat en vigueur', action: 'Lever le masque de gone.get' }],
    lift: vi.fn(), withheld: null, guidesWithheld: null, status: '', headingNode: () => {},
    masking: {
      operations: [{ value: 'POST /refunds', text: 'refunds.create · POST /refunds' }, { value: 'GET /methods', text: 'methods.list · GET /methods' }],
      operation: 'POST /refunds', chooseOperation: vi.fn(),
      groups: [{ name: 'Champs de la requête', parts: [{ value: 'field 0', text: 'amount, requis', disabled: true }, { value: 'field 1', text: 'note', disabled: false }] }],
      part: 'operation', choosePart: vi.fn(), mask: vi.fn(), submitNode: () => {}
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

  it('A2.2: shows a member of the owner team without the right the lifts disabled, described by the reason', () => {
    render(<><PartnerMasks viewModel={viewModel({ changeable: false, missingRight: 'Droit manquant', masking: { ...viewModel().masking, operations: [] } })} />
      <p id="api-partners-missing-right">Droit manquant</p></>);
    const lifts = screen.getAllByRole<HTMLButtonElement>('button', { description: 'Droit manquant' });
    expect(lifts.map(lift => lift.disabled)).toEqual([true, true]);
    expect(screen.queryByRole('form')).toBeNull();
  });

  it('says when nothing is masked and when nothing is left to mask, and waits while a move is sent', () => {
    const { rerender } = render(<PartnerMasks viewModel={viewModel({ masks: [], masking: { ...viewModel().masking, operations: [] } })} />);
    expect(screen.getByText('Rien n\'est masqué.')).not.toBeNull();
    expect(screen.getByText('Aucune opération à masquer.')).not.toBeNull();
    expect([screen.queryByRole('list'), screen.queryByRole('form')]).toEqual([null, null]);
    rerender(<PartnerMasks viewModel={viewModel({ busy: true })} />);
    // A button keeps the focus it would lose if it were disabled.
    const buttons = screen.getAllByRole('button') as HTMLButtonElement[];
    expect(buttons.map(button => [button.disabled, button.getAttribute('aria-disabled')])).toEqual([[false, 'true'], [false, 'true'], [false, 'true']]);
    expect((screen.getAllByRole('combobox') as HTMLSelectElement[]).map(list => list.disabled)).toEqual([true, true]);
  });

  it('tells how many texts are withheld, only when some are', () => {
    const { rerender } = render(<PartnerMasks viewModel={viewModel()} />);
    expect(screen.queryByText('Textes retirés : 3')).toBeNull();
    rerender(<PartnerMasks viewModel={viewModel({ withheld: 'Textes retirés : 3' })} />);
    expect(screen.getByText('Textes retirés : 3')).not.toBeNull();
  });

  it('tells how many published changes a company does not read whole, only when some are', () => {
    const { rerender } = render(<PartnerMasks viewModel={viewModel()} />);
    expect(screen.queryByText('Changements lus en partie : 2')).toBeNull();
    rerender(<PartnerMasks viewModel={viewModel({ guidesWithheld: 'Changements lus en partie : 2' })} />);
    expect(screen.getByText('Changements lus en partie : 2')).not.toBeNull();
  });
});

describe('the focus and the status once a mask is put or lifted', () => {
  const spoken = { ...labels, 'ui.partners.mask.done.masking': 'Masqué : {0}', 'ui.partners.mask.done.lifting': 'Levé : {0}', 'ui.partners.mask.lift': 'Lever le masque de {0}' };
  const [list, remove] = [{ operation: 'GET /methods', name: 'methods.list' }, { operation: 'DELETE /methods/{id}', name: 'methods.delete' }];
  const before: PartnerOpenings = { api: 'acme-payments', changeable: true, missingRightIn: null, companies: [], decisions: [], masks: [], maskDecisions: [], maskable: [remove, list], withheld: 0, guidesWithheld: 0 };
  const after: PartnerOpenings = { ...before, masks: [{ mask: { ...remove, field: null, example: null }, standing: 'hiding' }], maskable: [list] };
  const open = (kept: PartnerOpenings, answer: () => Promise<PartnerOpenings>) => render(
    <PartnerOpeningsScreen api={fakeFoundryApi({ partnerOpenings: async () => kept, maskFromPartners: answer })} name="acme-payments" labels={spoken} onRefusal={vi.fn()} />
  );
  const press = (button: HTMLElement) => {
    button.focus();
    fireEvent.click(button);
  };

  it('says what was masked and leaves the focus on the button that masks', async () => {
    open(before, async () => after);
    const button = await screen.findByRole('button', { name: 'Masquer aux partenaires' });
    const status = within(screen.getByRole('region', { name: 'Masqué aux partenaires' })).getByRole('status');
    expect(status.textContent).toBe('');
    press(button);
    expect(document.activeElement).toBe(button);
    await waitFor(() => expect(status.textContent).toBe('Masqué : methods.delete'));
    expect(document.activeElement).toBe(button);
  });

  it('puts the focus on the heading when nothing is left to mask', async () => {
    open({ ...before, maskable: [remove] }, async () => ({ ...after, maskable: [] }));
    press(await screen.findByRole('button', { name: 'Masquer aux partenaires' }));
    await waitFor(() => expect(document.activeElement).toBe(screen.getByRole('heading', { name: 'Masqué aux partenaires' })));
  });

  it('says what was shown again and puts the focus on the heading, the button being gone', async () => {
    open(after, async () => before);
    press(await screen.findByRole('button', { name: 'Lever le masque de methods.delete' }));
    await waitFor(() => expect(document.activeElement).toBe(screen.getByRole('heading', { name: 'Masqué aux partenaires' })));
    expect(within(screen.getByRole('region', { name: 'Masqué aux partenaires' })).getByRole('status').textContent).toBe('Levé : methods.delete');
  });

  it('leaves the focus on the button of a move Foundry refused, and says nothing done', async () => {
    let refuse: (error: Error) => void = () => {};
    open(after, () => new Promise((_, reject) => { refuse = reject; }));
    const button = await screen.findByRole('button', { name: 'Lever le masque de methods.delete' });
    press(button);
    expect(button.getAttribute('aria-disabled')).toBe('true');
    refuse(new FoundryRefusal('Réservé', 'PartnerOpeningReservedToOwnerTeam'));
    await waitFor(() => expect(button.getAttribute('aria-disabled')).toBe('false'));
    expect(document.activeElement).toBe(button);
    expect(within(screen.getByRole('region', { name: 'Masqué aux partenaires' })).getByRole('status').textContent).toBe('');
  });
});
