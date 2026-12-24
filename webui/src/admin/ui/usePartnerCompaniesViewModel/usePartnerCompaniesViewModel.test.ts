import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PartnerCompanies, type PartnerCompany } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { usePartnerCompaniesViewModel } from './usePartnerCompaniesViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.partners.declared': 'déclarée par {0} le {1}', 'ui.admin.partners.changed': 'modifiée par {0} le {1}', 'ui.admin.partners.seeded': 'amorcée par les réglages de la plateforme',
  'ui.admin.partners.none': 'Aucune entreprise partenaire', 'ui.admin.partners.field.issuer': 'Adresse de l\'émetteur',
  'ui.refusal.PartnerIssuerReserved': 'Cet émetteur est réservé à l\'interne'
};
const lumen: PartnerCompany = {
  company: 'lumen-bank', name: 'Lumen Bank', address: 'lumen-group', issuer: 'https://login.lumenbank.example', administrator: 'marc.roy@lumenbank.example',
  declaredBy: 'Nadia', declaredAt: '2027-01-06T10:00:00Z', changedBy: null, changedAt: null, revision: 'd1', openApis: 1
};
const norda: PartnerCompany = {
  company: 'norda-bank', name: 'Norda Bank', address: 'norda-bank', issuer: 'https://id.nordabank.example', administrator: null,
  declaredBy: null, declaredAt: null, changedBy: null, changedAt: null, revision: null, openApis: 0
};
const held = (...companies: PartnerCompany[]): PartnerCompanies => ({ companies, decisions: [] });
const submit = { preventDefault: vi.fn() } as never;

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  return renderHook(({ api }) => usePartnerCompaniesViewModel({ api, labels, saveFile: vi.fn() }), { initialProps: { api: fakeFoundryApi(overrides) } });
}

type Hook = ReturnType<typeof setup>;
const read = (hook: Hook) => waitFor(() => expect(hook.result.current).not.toBeNull());
const write = (hook: Hook, ...values: string[]) => values.forEach((value, index) => act(() => hook.result.current!.fields[index]!.write(value)));

describe('usePartnerCompaniesViewModel', () => {
  it('lists each company with its portal, its issuer, its administrator and who declared it when, or that the settings seed it', async () => {
    const hook = setup({ partnerCompanies: async () => held(lumen, norda, { ...lumen, company: 'x', declaredAt: 'unread', changedBy: 'Paul', changedAt: '2027-02-03T10:00:00Z' }) });
    expect(hook.result.current).toBeNull();
    await read(hook);
    expect(hook.result.current).toMatchObject({ empty: null, refusal: null, declarable: false });
    expect(hook.result.current!.rows).toEqual([
      { key: 'lumen-bank', name: 'Lumen Bank', portal: '/#portal/lumen-group', issuer: 'https://login.lumenbank.example', administrator: 'marc.roy@lumenbank.example', declaration: 'déclarée par Nadia le 2027-01-06', change: null, decidable: true },
      { key: 'norda-bank', name: 'Norda Bank', portal: '/#portal/norda-bank', issuer: 'https://id.nordabank.example', administrator: '—', declaration: 'amorcée par les réglages de la plateforme', change: null, decidable: false },
      expect.objectContaining({ key: 'x', declaration: 'déclarée par Nadia le unread', change: 'modifiée par Paul le 2027-02-03' })
    ]);
    hook.unmount();
  });

  it('offers nothing to a person Foundry refuses the companies to', async () => {
    const partnerCompanies = vi.fn(async () => { throw new FoundryRefusal('no', 'NotAnAdministrator'); });
    const hook = setup({ partnerCompanies });
    await waitFor(() => expect(partnerCompanies).toHaveBeenCalled());
    await act(async () => {});
    expect(hook.result.current).toBeNull();
    hook.unmount();
  });

  it('declares the company typed, without the spaces around, once its three fields are filled, then shows what Foundry answers', async () => {
    const declarePartnerCompany = vi.fn(async () => held(lumen));
    const hook = setup({ declarePartnerCompany });
    await read(hook);
    expect(hook.result.current!.empty).toBe('Aucune entreprise partenaire');
    expect(hook.result.current!.fields.map(field => [field.key, field.type])).toEqual([['name', 'text'], ['issuer', 'url'], ['administrator', 'email']]);
    expect(hook.result.current!.fields[1]!.label).toBe('Adresse de l\'émetteur');
    write(hook, ' Lumen Bank ', 'https://login.lumenbank.example ', '  ');
    expect(hook.result.current!.declarable).toBe(false);
    write(hook, ' Lumen Bank ', 'https://login.lumenbank.example ', 'marc.roy@lumenbank.example');
    expect(hook.result.current!.declarable).toBe(true);
    act(() => hook.result.current!.declare(submit));
    expect(hook.result.current!.declarable).toBe(false);
    await waitFor(() => expect(hook.result.current!.rows).toHaveLength(1));
    expect(declarePartnerCompany).toHaveBeenCalledWith({ name: 'Lumen Bank', issuer: 'https://login.lumenbank.example', administrator: 'marc.roy@lumenbank.example' });
    expect(hook.result.current!.fields.map(field => field.value)).toEqual(['', '', '']);
    hook.unmount();
  });

  it('writes the refusal in the person\'s language, keeps what was typed, and lets them declare again', async () => {
    const declarePartnerCompany = vi.fn(async (): Promise<PartnerCompanies> => { throw new FoundryRefusal('reserved', 'PartnerIssuerReserved', []); });
    const hook = setup({ declarePartnerCompany });
    await read(hook);
    write(hook, 'Lumen Bank', 'https://login.acme.example', 'marc.roy@lumenbank.example');
    act(() => hook.result.current!.declare(submit));
    await waitFor(() => expect(hook.result.current!.refusal).toBe('Cet émetteur est réservé à l\'interne'));
    expect(hook.result.current).toMatchObject({ rows: [], declarable: true });
    expect(hook.result.current!.fields[1]!.value).toBe('https://login.acme.example');
    act(() => hook.result.current!.declare(submit));
    expect(hook.result.current!.refusal).toBeNull();
    await waitFor(() => expect(hook.result.current!.refusal).not.toBeNull());
    hook.unmount();
  });

  it('drops the answers that come after the screen was left or read another Foundry', async () => {
    let first: (answer: PartnerCompanies) => void = () => {};
    let declared: (answer: PartnerCompanies) => void = () => {};
    let refused: (reason: Error) => void = () => {};
    const hook = setup({ partnerCompanies: () => new Promise(resolve => { first = resolve; }) });
    const declarePartnerCompany = vi.fn()
      .mockReturnValueOnce(new Promise(resolve => { declared = resolve; }))
      .mockReturnValueOnce(new Promise((_, reject) => { refused = reject; }));
    hook.rerender({ api: fakeFoundryApi({ partnerCompanies: async () => held(norda), declarePartnerCompany }) });
    await act(async () => first(held(lumen)));
    await waitFor(() => expect(hook.result.current?.rows.map(row => row.name)).toEqual(['Norda Bank']));
    act(() => hook.result.current!.declare(submit));
    act(() => hook.result.current!.declare(submit));
    hook.unmount();
    await act(async () => { declared(held(lumen)); refused(new Error('late')); });
    expect(hook.result.current).toMatchObject({ refusal: null, rows: [{ name: 'Norda Bank' }] });
  });
});
