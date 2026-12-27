import { resolve } from 'node:path';
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type TrustedForges } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { AdminScreen } from '../AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// jsdom has no showModal: the window opens without making the page inert, which Playwright checks.
beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) { this.setAttribute('open', ''); };
});
afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const CONTOSO = '7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913';
const ISSUER = `https://vstoken.dev.azure.com/${CONTOSO}`;
const LINE = `Azure DevOps · contoso · ${ISSUER} · déclarée par Thomas`;
const declaration = { person: 'Thomas', at: '2026-12-25T10:00:00Z', name: 'contoso', organisation: CONTOSO, declared: true };
const DECLARED: TrustedForges = { forges: [{ forge: 'Azure DevOps', name: 'contoso', organisation: CONTOSO, issuer: ISSUER, person: 'Thomas', at: declaration.at }], decisions: [declaration] };
const WITHDRAWN: TrustedForges = { forges: [], decisions: [{ ...declaration, at: '2027-01-15T10:00:00Z', declared: false }, declaration] };
const NONE: TrustedForges = { forges: [], decisions: [] };

// Foundry as far as the zone goes: what it holds, then what each decision of Thomas answers.
const foundry = (held: TrustedForges = NONE) => ({
  trustedForges: vi.fn(async () => held),
  declareForge: vi.fn(async (_name: string, _organisation: string) => DECLARED),
  withdrawForge: vi.fn(async (_organisation: string) => WITHDRAWN)
});
const refuse = (reason: string, ...parameters: string[]) => async () => { throw new FoundryRefusal('sent', reason, parameters); };

const mount = async (overrides: Parameters<typeof fakeFoundryApi>[0]) => {
  render(<AdminScreen api={fakeFoundryApi(overrides)} saveFile={vi.fn()} labels={labels} onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />);
  await screen.findByRole('region', { name: 'Forges de confiance' });
};
const zone = () => within(screen.getByRole('region', { name: 'Forges de confiance' }));
const items = (list: string) => within(zone().getByRole('list', { name: list })).getAllByRole('listitem').map(item => item.textContent);
const field = (name: string) => zone().getByRole<HTMLInputElement>('textbox', { name });
const type = (name: string, value: string) => fireEvent.change(field(name), { target: { value } });
const declare = async (name = 'contoso', identifier = CONTOSO) => {
  type('Nom de l\'organisation', name);
  type('Identifiant de l\'organisation', identifier);
  await act(async () => fireEvent.click(zone().getByRole('button', { name: 'Déclarer' })));
};
const press = async (name: string, within_ = zone()) => act(async () => fireEvent.click(within_.getByRole('button', { name })));
const window_ = () => within(screen.getByRole('dialog', { name: 'Retirer contoso' }));

describe('the zone « Forges de confiance » of the Administration (EP-007)', () => {
  it('AC-01: Thomas declares contoso and reads its issuer, who declared it and the journal', async () => {
    const api = foundry();
    await mount(api);
    expect(zone().getByText('Aucune organisation n\'est déclarée.')).toBeTruthy();
    expect(zone().queryByRole('list')).toBeNull();
    expect(zone().getByRole('button', { name: 'Déclarer' })).toHaveProperty('disabled', true);

    await declare(' contoso ', ` ${CONTOSO} `);

    expect(api.declareForge).toHaveBeenCalledExactlyOnceWith('contoso', CONTOSO);
    expect(items('Organisations déclarées')).toEqual([`${LINE}Retirer`]);
    expect(items('Journal des forges de confiance')).toEqual([`contoso (${CONTOSO}) déclarée Thomas, 2026-12-25`]);
    expect(zone().getByRole('status').textContent).toBe('contoso est déclarée.');
    expect([field('Nom de l\'organisation').value, field('Identifiant de l\'organisation').value]).toEqual(['', '']);
    expect(document.activeElement).toBe(zone().getByRole('heading', { name: 'Forges de confiance' }));
  });

  it('says that declaring opens no contract by itself, and to which pipeline, and where the identifier is read', async () => {
    await mount(foundry());
    expect(zone().getByText(/^Déclarer une organisation n'ouvre aucun contrat à elle seule\. Elle permet de reconnaître un pipeline : celui d'un dépôt SDK donné à Foundry/)).toBeTruthy();
    expect(zone().getByRole('textbox', { name: 'Identifiant de l\'organisation', description: /Microsoft Entra ID.*_apis\/connectionData/ })).toBeTruthy();
  });

  it('AC-02: is offered to no one who does not administer the instance', async () => {
    const trustedForges = vi.fn(refuse('NotAnAdministrator'));
    render(<AdminScreen api={fakeFoundryApi({ trustedForges })} saveFile={vi.fn()} labels={labels} onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />);
    await waitFor(() => expect(trustedForges).toHaveBeenCalled());
    await act(async () => undefined);
    expect(screen.queryByRole('region', { name: 'Forges de confiance' })).toBeNull();
  });

  it.each([
    ['ForgeOrganisationNotFound', [], 'Identifiant de l\'organisation', /^Organisation introuvable/],
    ['ForgeIssuerMismatch', [], 'Identifiant de l\'organisation', /^Organisation non confirmée/],
    ['ForgeOrganisationIdUnreadable', [], 'Identifiant de l\'organisation', /^L'identifiant d'une organisation s'écrit comme/],
    ['ForgeOrganisationAlreadyDeclared', ['contoso'], 'Identifiant de l\'organisation', /déjà déclarée, sous le nom contoso$/],
    ['ForgeOrganisationNameTaken', ['contoso', CONTOSO], 'Nom de l\'organisation', /^Une autre organisation est déclarée sous le nom contoso/],
    ['ForgeOrganisationNameUnreadable', [], 'Nom de l\'organisation', /^Le nom d'une organisation est celui/]
  ])('AC-03: ties %s to the field it is about, which stays filled', async (reason, parameters, name, text) => {
    const api = foundry();
    api.declareForge.mockImplementationOnce(refuse(reason, ...parameters));
    await mount(api);
    await declare();

    expect(zone().getByRole('alert').textContent).toMatch(text);
    expect(document.activeElement).toBe(field(name));
    expect([field(name).getAttribute('aria-invalid'), field(name).value]).toEqual(['true', name.startsWith('Nom') ? 'contoso' : CONTOSO]);
    expect(zone().getByRole('textbox', { name, description: new RegExp(text.source.replaceAll(/^\^|\$$/g, '')) })).toBeTruthy();
    expect(zone().getAllByRole('textbox').filter(one => one.hasAttribute('aria-invalid'))).toHaveLength(1);
    expect(api.trustedForges).toHaveBeenCalledTimes(2);

    type(name, 'autre');
    expect(zone().queryByRole('alert')).toBeNull();
  });

  it('says that Azure DevOps gave no answer, which is about no field, and lets Thomas try again', async () => {
    const api = foundry();
    api.declareForge.mockImplementationOnce(refuse('ForgeIssuerUnreachable'));
    await mount(api);
    await declare();
    expect(zone().getByRole('alert').textContent).toMatch(/^Azure DevOps n'a pas répondu à Foundry/);
    expect(zone().getAllByRole('textbox').filter(one => one.hasAttribute('aria-invalid'))).toHaveLength(0);
    expect(document.activeElement).toBe(zone().getByRole('button', { name: 'Déclarer' }));
    await press('Déclarer');
    expect(items('Organisations déclarées')).toHaveLength(1);
  });

  it('asks Foundry once while it waits for the issuer, says so, and withdraws nothing meanwhile', async () => {
    const api = { ...foundry(DECLARED), declareForge: vi.fn(() => new Promise<TrustedForges>(() => undefined)) };
    await mount(api);
    await declare('fabrikam', '7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b914');
    await press('Déclarer');
    await press('Retirer');
    expect(api.declareForge).toHaveBeenCalledOnce();
    expect(zone().getByRole('status').textContent).toBe('Foundry interroge Azure DevOps…');
    expect(zone().getByRole('button', { name: 'Déclarer' }).getAttribute('aria-disabled')).toBe('true');
    expect(screen.queryByRole('dialog')).toBeNull();
    // What would be typed meanwhile would be lost with the answer.
    expect([field('Nom de l\'organisation').readOnly, field('Identifiant de l\'organisation').readOnly]).toEqual([true, true]);
  });

  it('AC-04: Thomas withdraws contoso once confirmed; it leaves the list and the journal keeps it', async () => {
    const api = foundry(DECLARED);
    await mount(api);
    fireEvent.click(zone().getByRole('button', { name: 'Retirer', description: LINE }));
    expect(window_().getByText(`Foundry ne fait plus confiance aux pipelines de contoso (${CONTOSO}).`)).toBeTruthy();
    await press('Annuler', window_());
    expect([screen.queryByRole('dialog'), document.activeElement]).toEqual([null, zone().getByRole('button', { name: 'Retirer' })]);
    expect(api.withdrawForge).not.toHaveBeenCalled();

    await press('Retirer');
    await press('Retirer contoso', window_());

    expect(api.withdrawForge).toHaveBeenCalledExactlyOnceWith(CONTOSO);
    expect([screen.queryByRole('dialog'), zone().queryByRole('list', { name: 'Organisations déclarées' })]).toEqual([null, null]);
    expect(items('Journal des forges de confiance')).toEqual([`contoso (${CONTOSO}) retirée Thomas, 2027-01-15`, `contoso (${CONTOSO}) déclarée Thomas, 2026-12-25`]);
    expect(zone().getByRole('status').textContent).toBe('contoso est retirée.');
    expect(document.activeElement).toBe(zone().getByRole('heading', { name: 'Forges de confiance' }));
  });

  it('says in the window that another administrator withdrew it first, and shows the list as it now is', async () => {
    const api = foundry(DECLARED);
    api.withdrawForge.mockImplementationOnce(refuse('ForgeOrganisationNotDeclared'));
    await mount(api);
    await press('Retirer');
    api.trustedForges.mockImplementation(async () => WITHDRAWN);
    await press('Retirer contoso', window_());
    expect(window_().getByRole('alert').textContent).toBe('Cette organisation n\'est pas déclarée, ou ne l\'est plus');
    await press('Annuler', window_());
    expect(zone().queryByRole('list', { name: 'Organisations déclarées' })).toBeNull();
    expect(document.activeElement).toBe(zone().getByRole('heading', { name: 'Forges de confiance' }));
  });

  it('withdraws once while Foundry answers', async () => {
    const api = { ...foundry(DECLARED), withdrawForge: vi.fn(() => new Promise<TrustedForges>(() => undefined)) };
    await mount(api);
    await press('Retirer');
    await press('Retirer contoso', window_());
    await press('Retirer contoso', window_());
    expect(api.withdrawForge).toHaveBeenCalledOnce();
  });

  it('says why the forges cannot be read, and offers no decision', async () => {
    await mount({ trustedForges: refuse('TrustedForgesUnreadable') });
    expect(zone().getByRole('alert').textContent).toMatch(/^Foundry ne peut pas lire à quelles forges il fait confiance/);
    expect([zone().queryByRole('form'), zone().queryByRole('list'), zone().queryByText('Aucune organisation n\'est déclarée.')]).toEqual([null, null, null]);
  });
});
