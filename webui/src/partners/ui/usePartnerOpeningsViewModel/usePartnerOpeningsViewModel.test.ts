import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type MaskableParts, type PartnerMask, type PartnerOpenings } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { usePartnerOpeningsViewModel, type PartnerOpeningsViewModelInput } from './usePartnerOpeningsViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.partners.missing': 'Il manque « Partenaires : Gérer » dans {0}',
  'ui.partners.state.open': 'ouverte', 'ui.partners.state.awaiting': 'à confirmer', 'ui.partners.decision.dismissal': 'ouverture écartée',
  'ui.partners.answered.confirmed': '{0} : confirmée', 'ui.partners.answered.dismissed': '{0} : écartée', 'ui.partners.state.internal': 'non ouverte', 'ui.partners.open': 'Ouvrir à {0}', 'ui.partners.close': 'Refermer à {0}',
  'ui.partners.decision': '{0} · {1} · {2} · {3}', 'ui.partners.decision.opening': 'ouverture', 'ui.partners.decision.closing': 'fermeture',
  'ui.partners.mask.done.masking': 'Masqué : {0}', 'ui.partners.mask.done.lifting': 'Levé : {0}', 'ui.partners.masks.withheld': 'Textes retirés : {0}', 'ui.partners.guides.withheld': 'Changements lus en partie : {0}',
  'ui.partners.mask.request': '{0} de {1}', 'ui.partners.mask.part.request': 'Requête', 'ui.partners.mask.part.examples': 'Exemples',
  'ui.partners.mask.lift': 'Lever le masque de {0}', 'ui.partners.mask.decision.masking': '{0} · masque {1} · {2}'
};

const internal: PartnerOpenings = { api: 'acme-payments', changeable: true, missingRightIn: null, companies: [{ company: 'lumen-bank', name: 'Lumen Bank', open: false }], decisions: [], masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0 };
const opened: PartnerOpenings = {
  ...internal,
  companies: [{ company: 'lumen-bank', name: 'Lumen Bank', open: true }],
  decisions: [{ by: 'Inès', at: 'now', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'opening' }]
};

const deleted: PartnerMask = { operation: 'DELETE /methods/{id}', name: 'methods.delete', field: null, example: null };
const note = { place: 'body', status: null, path: 'note' };
const maskable: PartnerOpenings = {
  ...internal,
  maskable: [{ operation: 'POST /refunds', name: 'refunds.create' }, { operation: 'DELETE /methods/{id}', name: 'methods.delete' }]
};
const maskableParts = async (_: string, operation: string) => operation === 'POST /refunds'
  ? { operation, fields: [{ field: note, required: false }], examples: ['nominal'] } : { operation, fields: [], examples: [] };
const masked: PartnerOpenings = {
  ...maskable,
  masks: [{ mask: deleted, standing: 'hiding' }],
  maskDecisions: [{ api: 'acme-payments', by: 'Inès', at: 'now', kind: 'masking', mask: deleted }],
  maskable: maskable.maskable.slice(0, 1),
  withheld: 2,
  guidesWithheld: 1
};

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ partnerOpenings: async () => internal, maskableParts, ...overrides });
  const hook = renderHook((props: Partial<PartnerOpeningsViewModelInput>) =>
    usePartnerOpeningsViewModel({ api, name: 'acme-payments', labels, onRefusal, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal };
}

describe('usePartnerOpeningsViewModel', () => {
  it('shows nothing until Foundry answers, then each company, internal by default, and an empty journal', async () => {
    const waiting = setup({ partnerOpenings: () => new Promise(() => {}) });
    expect([waiting.result.current.shown, waiting.result.current.rows, waiting.result.current.changeable]).toEqual([false, [], false]);
    waiting.unmount();
    const partnerOpenings = vi.fn(async () => internal);
    const hook = setup({ partnerOpenings });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect(partnerOpenings).toHaveBeenCalledWith('acme-payments');
    expect(hook.result.current.rows).toEqual([{ company: 'lumen-bank', name: 'Lumen Bank', open: false, awaiting: false, state: 'non ouverte', action: 'Ouvrir à Lumen Bank' }]);
    expect([hook.result.current.changeable, hook.result.current.missingRight, hook.result.current.journal, hook.result.current.busy]).toEqual([true, null, [], false]);
    hook.unmount();
  });

  it('opens the API to a company for its owner team, the tab answered as it now is with the decision traced', async () => {
    let release: (answer: PartnerOpenings) => void = () => {};
    const openToPartner = vi.fn(() => new Promise<PartnerOpenings>(resolve => { release = resolve; }));
    const hook = setup({ openToPartner });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    act(() => hook.result.current.decide('lumen-bank', true));
    expect(hook.result.current.busy).toBe(true);
    expect(hook.onRefusal).toHaveBeenCalledWith(null);
    act(() => hook.result.current.decide('lumen-bank', true));
    expect(openToPartner).toHaveBeenCalledTimes(1);
    await act(async () => release(opened));
    expect(openToPartner).toHaveBeenCalledWith('acme-payments', 'lumen-bank');
    expect([hook.result.current.busy, hook.result.current.rows[0]?.state, hook.result.current.journal.map(line => line.text)]).toEqual([false, 'ouverte', ['Inès · now · Lumen Bank · ouverture']]);
    hook.unmount();
  });

  it('closes it again', async () => {
    const closeToPartner = vi.fn(async () => internal);
    const hook = setup({ partnerOpenings: async () => opened, closeToPartner });
    await waitFor(() => expect(hook.result.current.rows[0]?.open).toBe(true));
    act(() => hook.result.current.decide('lumen-bank', false));
    await waitFor(() => expect(hook.result.current.rows[0]?.open).toBe(false));
    expect(closeToPartner).toHaveBeenCalledWith('acme-payments', 'lumen-bank');
    hook.unmount();
  });

  it.each([
    { confirmed: true, move: 'confirmPartnerOpening', answer: opened, state: 'ouverte', said: 'Lumen Bank : confirmée' },
    { confirmed: false, move: 'dismissPartnerOpening', answer: internal, state: 'non ouverte', said: 'Lumen Bank : écartée' }
  ])('#884: answers what an import proposed, then says it and gives the focus to the title ($move)', async ({ confirmed, move, answer, state, said }) => {
    const proposed = { ...internal, companies: [{ company: 'lumen-bank', name: 'Lumen Bank', open: false, awaiting: true }] };
    const sent = vi.fn(async () => answer);
    const hook = setup({ partnerOpenings: async () => proposed, [move]: sent });
    const title = document.body.appendChild(document.createElement('h2'));
    title.tabIndex = -1;
    await waitFor(() => expect(hook.result.current.rows[0]).toMatchObject({ awaiting: true, state: 'à confirmer' }));
    hook.result.current.titleNode(title);
    expect(hook.result.current).toMatchObject({ awaiting: true, answered: '' });
    act(() => hook.result.current.answer(hook.result.current.rows[0]!, confirmed));
    await waitFor(() => expect(hook.result.current.answered).toBe(said));
    expect(sent).toHaveBeenCalledExactlyOnceWith('acme-payments', 'lumen-bank');
    expect(hook.result.current).toMatchObject({ awaiting: false, rows: [{ state, awaiting: false }] });
    expect(document.activeElement).toBe(title);
    title.remove();
    hook.unmount();
  });

  it('gives no move to a person outside the owner team', async () => {
    const openToPartner = vi.fn(async () => opened);
    const hook = setup({ partnerOpenings: async () => ({ ...internal, changeable: false }), openToPartner });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect(hook.result.current.changeable).toBe(false);
    act(() => hook.result.current.decide('lumen-bank', true));
    expect(openToPartner).not.toHaveBeenCalled();
    hook.unmount();
  });

  it('A2.2: tells a member of the owner team which right is missing, and sends no move', async () => {
    const openToPartner = vi.fn(async () => opened);
    const hook = setup({ partnerOpenings: async () => ({ ...internal, changeable: false, missingRightIn: 'payments-team' }), openToPartner });
    await waitFor(() => expect(hook.result.current.missingRight).toBe('Il manque « Partenaires : Gérer » dans payments-team'));
    act(() => hook.result.current.decide('lumen-bank', true));
    expect(openToPartner).not.toHaveBeenCalled();
    hook.unmount();
  });

  it('masks the operation chosen, or one of its parts, the first operation whole until chosen, then the choice starts again', async () => {
    const maskFromPartners = vi.fn(async () => masked);
    const hook = setup({ partnerOpenings: async () => maskable, maskFromPartners });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    const masking = () => hook.result.current.masking;
    expect([masking().operations.map(choice => choice.value), masking().operation, masking().part]).toEqual([['POST /refunds', 'DELETE /methods/{id}'], 'POST /refunds', 'operation']);
    await waitFor(() => expect(masking().groups.map(group => group.name)).toEqual(['Requête', 'Exemples']));
    act(() => masking().choosePart('field 0'));
    expect([masking().operation, masking().part, hook.result.current.status, hook.result.current.withheld, hook.result.current.guidesWithheld]).toEqual(['POST /refunds', 'field 0', '', null, null]);
    act(() => masking().chooseOperation('DELETE /methods/{id}'));
    expect([masking().operation, masking().part, masking().groups]).toEqual(['DELETE /methods/{id}', 'operation', []]);
    act(() => masking().mask());
    expect(maskFromPartners).toHaveBeenLastCalledWith('acme-payments', { operation: 'DELETE /methods/{id}', field: undefined, example: undefined, masked: true });
    await waitFor(() => expect(hook.result.current.masks.map(line => line.text)).toEqual(['methods.delete']));
    expect(hook.result.current.journal.map(line => line.text)).toEqual(['Inès · masque methods.delete · now']);
    expect([hook.result.current.status, hook.result.current.withheld, hook.result.current.guidesWithheld]).toEqual(['Masqué : methods.delete', 'Textes retirés : 2', 'Changements lus en partie : 1']);
    // The operation masked is no longer a choice: the first one left is.
    expect([masking().operation, masking().part, hook.result.current.busy]).toEqual(['POST /refunds', 'operation', false]);
    await waitFor(() => expect(masking().groups).toHaveLength(2));
    act(() => masking().choosePart('field 0'));
    act(() => masking().mask());
    // What was said of the former move is not said of this one before it is done.
    expect(hook.result.current.status).toBe('');
    expect(maskFromPartners).toHaveBeenLastCalledWith('acme-payments', { operation: 'POST /refunds', field: note, example: undefined, masked: true });
    await waitFor(() => expect(masking().part).toBe('operation'));
    hook.unmount();
  });

  it('lifts a mask, and does nothing when there is nothing to mask or for a person outside the owner team', async () => {
    const maskFromPartners = vi.fn(async () => maskable);
    const hook = setup({ partnerOpenings: async () => masked, maskFromPartners });
    await waitFor(() => expect(hook.result.current.masks).toHaveLength(1));
    act(() => hook.result.current.lift(hook.result.current.masks[0]!));
    await waitFor(() => expect(hook.result.current.masks).toEqual([]));
    expect(hook.result.current.status).toBe('Levé : methods.delete');
    expect(maskFromPartners).toHaveBeenCalledWith('acme-payments', { operation: 'DELETE /methods/{id}', field: undefined, example: undefined, masked: false });
    hook.unmount();
    const none = vi.fn(async () => internal);
    const empty = setup({ maskFromPartners: none });
    await waitFor(() => expect(empty.result.current.shown).toBe(true));
    expect([empty.result.current.masking.operations, empty.result.current.masking.operation, empty.result.current.masking.groups]).toEqual([[], '', []]);
    act(() => empty.result.current.masking.mask());
    empty.unmount();
    const karim = setup({ partnerOpenings: async () => ({ ...masked, changeable: false }), maskFromPartners: none });
    await waitFor(() => expect(karim.result.current.masks).toHaveLength(1));
    act(() => karim.result.current.lift(karim.result.current.masks[0]!));
    expect(none).not.toHaveBeenCalled();
    karim.unmount();
  });

  it('reads the parts of the operation chosen alone, again after a move, and drops those of an operation no longer chosen', async () => {
    const answers: ((parts: MaskableParts) => void)[] = [];
    const read = vi.fn((_: string, __: string) => new Promise<MaskableParts>(resolve => { answers.push(resolve); }));
    const hook = setup({ partnerOpenings: async () => maskable, maskableParts: read, maskFromPartners: async () => ({ ...maskable }) });
    await waitFor(() => expect(read).toHaveBeenCalledWith('acme-payments', 'POST /refunds'));
    act(() => hook.result.current.masking.chooseOperation('DELETE /methods/{id}'));
    await waitFor(() => expect(read).toHaveBeenLastCalledWith('acme-payments', 'DELETE /methods/{id}'));
    await act(async () => answers[0]!({ operation: 'POST /refunds', fields: [], examples: ['nominal'] }));
    expect(hook.result.current.masking.groups).toEqual([]);
    await act(async () => answers[1]!({ operation: 'DELETE /methods/{id}', fields: [], examples: ['efface'] }));
    expect(hook.result.current.masking.groups).toHaveLength(1);
    await act(async () => hook.result.current.masking.mask());
    expect([read.mock.calls.length, hook.result.current.masking.groups]).toEqual([3, []]);
    hook.unmount();
    const refused = setup({ partnerOpenings: async () => maskable, maskableParts: async () => { throw new FoundryRefusal('Réservé', 'PartnerOpeningReservedToOwnerTeam'); } });
    await waitFor(() => expect(refused.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'PartnerOpeningReservedToOwnerTeam' })));
    refused.unmount();
  });

  it('hands the refusal of a reading and of a move to the shell, the moves free again', async () => {
    const reading = setup({ partnerOpenings: async () => { throw new FoundryRefusal('Réservé', 'NotAnInternalUser'); } });
    await waitFor(() => expect(reading.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'NotAnInternalUser' })));
    reading.unmount();
    const hook = setup({ openToPartner: async () => { throw new FoundryRefusal('Réservé', 'PartnerOpeningReservedToOwnerTeam', ['acme-payments']); } });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    act(() => hook.result.current.decide('lumen-bank', true));
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'PartnerOpeningReservedToOwnerTeam' })));
    expect([hook.result.current.busy, hook.result.current.rows[0]?.open]).toEqual([false, false]);
    hook.unmount();
  });

  it('drops an answer that arrives after another API was opened, and the answer of a move after the end of the screen', async () => {
    let late: (answer: PartnerOpenings) => void = () => {};
    const partnerOpenings = vi.fn((name: string) => name === 'acme-payments'
      ? new Promise<PartnerOpenings>(resolve => { late = resolve; })
      : Promise.resolve({ ...internal, api: name, companies: [] }));
    const hook = setup({ partnerOpenings });
    hook.rerender({ name: 'acme-billing' });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    await act(async () => late(opened));
    expect(hook.result.current.rows).toEqual([]);
    hook.unmount();
    let answer: (answer: PartnerOpenings) => void = () => {};
    let refuse: (error: unknown) => void = () => {};
    const moved = setup({ openToPartner: () => new Promise<PartnerOpenings>(resolve => { answer = resolve; }), closeToPartner: () => new Promise<PartnerOpenings>((_, reject) => { refuse = reject; }) });
    await waitFor(() => expect(moved.result.current.shown).toBe(true));
    act(() => moved.result.current.decide('lumen-bank', true));
    moved.rerender({ name: 'acme-billing' });
    await act(async () => answer(opened));
    expect(moved.result.current.rows[0]?.open).not.toBe(true);
    moved.unmount();
    const refused = setup({ partnerOpenings: async () => opened, closeToPartner: () => new Promise<PartnerOpenings>((_, reject) => { refuse = reject; }) });
    await waitFor(() => expect(refused.result.current.shown).toBe(true));
    act(() => refused.result.current.decide('lumen-bank', false));
    refused.unmount();
    await act(async () => refuse(new FoundryRefusal('Réservé', 'PartnerOpeningReservedToOwnerTeam')));
    expect(refused.onRefusal).toHaveBeenCalledTimes(1);
  });
});
