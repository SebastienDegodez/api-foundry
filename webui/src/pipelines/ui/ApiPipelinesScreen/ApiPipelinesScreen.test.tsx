import { resolve } from 'node:path';
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type TrustedPipeline, type TrustedPipelines } from '../../../shared/kernel/foundry';
import { messageFile } from '../../../testing/messageFile';
import { ApiPipelinesScreen } from './ApiPipelinesScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// jsdom has no showModal: the window opens without making the page inert, which Playwright checks.
beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) { this.setAttribute('open', ''); };
});
afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const DOCS = 'payments-team/acme-payments-docs';
const SDK = 'payments-team/acme-payments-sdk-dotnet';
const REVOKE = `Révoquer ${DOCS} pour acme-payments`;
const docs: TrustedPipeline = { api: 'acme-payments', forge: 'GitHub', repository: DOCS, person: 'Inès', at: '2026-12-26T10:00:00Z', sdk: false, suspended: false };
const sdk: TrustedPipeline = { ...docs, repository: SDK, person: 'Thomas', sdk: true };
const added = { person: 'Inès', at: '2026-12-26T10:00:00Z', api: 'acme-payments', repository: DOCS, authorised: true };
const held = (pipelines: TrustedPipeline[], more: Partial<TrustedPipelines> = {}): TrustedPipelines => ({ readable: true, manageable: true, pipelines, decisions: [], ...more });
const WITH_DOCS = held([docs, sdk], { decisions: [added] });
const REVOKED = held([sdk], { decisions: [{ ...added, at: '2027-01-15T10:00:00Z', authorised: false }, added] });

// Foundry as far as the zone goes: what it holds now, which each decision changes.
const foundry = (now: TrustedPipelines) => {
  const state = { now };
  return {
    state,
    apiPipelines: vi.fn(async (_name: string) => state.now),
    authorisePipeline: vi.fn(async (_name: string, _repository: string) => (state.now = WITH_DOCS)),
    revokePipeline: vi.fn(async (_name: string, _repository: string) => (state.now = REVOKED))
  };
};
const refuse = (reason: string, ...parameters: string[]) => async () => { throw new FoundryRefusal('sent', reason, parameters); };
const draw = (api: Omit<ReturnType<typeof foundry>, 'state'>) => render(<ApiPipelinesScreen api={api} name="acme-payments" labels={labels} />);
const mount = async (api: Omit<ReturnType<typeof foundry>, 'state'>) => {
  draw(api);
  await screen.findByRole('region', { name: 'Pipelines de confiance' });
};
const zone = () => within(screen.getByRole('region', { name: 'Pipelines de confiance' }));
const items = (list: string) => within(zone().getByRole('list', { name: list })).getAllByRole('listitem').map(item => item.textContent);
const field = () => zone().getByRole<HTMLInputElement>('textbox', { name: 'Dépôt GitHub du pipeline' });
const press = async (name: string, within_ = zone()) => act(async () => fireEvent.click(within_.getByRole('button', { name })));
const add = async (repository = DOCS) => {
  fireEvent.change(field(), { target: { value: repository } });
  await press('Ajouter');
};
const window_ = (repository = DOCS) => within(screen.getByRole('dialog', { name: `Révoquer ${repository}` }));

describe('the trusted pipelines on the page of an API (EP-007)', () => {
  it('AC-01, AC-02: Inès reads the SDK repository, adds the documentation pipeline and reads the journal', async () => {
    const api = foundry(held([sdk]));
    await mount(api);
    expect(items('Pipelines de confiance')).toEqual([`GitHub · ${SDK} · peut lire acme-payments · ajouté par Thomas · dépôt SDKRévoquer`]);
    expect(zone().queryByRole('combobox')).toBeNull();
    expect(zone().getByRole('button', { name: 'Ajouter' })).toHaveProperty('disabled', true);

    await add(` ${DOCS} `);

    expect(api.authorisePipeline).toHaveBeenCalledExactlyOnceWith('acme-payments', DOCS);
    expect(items('Pipelines de confiance')[0]).toBe(`GitHub · ${DOCS} · peut lire acme-payments · ajouté par InèsRévoquer`);
    expect(items('Journal des pipelines de confiance')).toEqual([`${DOCS} autorisé pour acme-payments Inès, 2026-12-26`]);
    expect(zone().getByRole('status').textContent).toBe(`${DOCS} peut lire le contrat de acme-payments.`);
    expect([field().value, document.activeElement]).toEqual(['', zone().getByRole('heading', { name: 'Pipelines de confiance' })]);
  });

  it('AC-03: Karim, who may only read the API, is offered neither to add nor to revoke', async () => {
    await mount(foundry(held([docs], { manageable: false })));
    expect(items('Pipelines de confiance')).toEqual([`GitHub · ${DOCS} · peut lire acme-payments · ajouté par Inès`]);
    expect([zone().queryByRole('button'), zone().queryByRole('form')]).toEqual([null, null]);
  });

  it.each([
    ['who may not read them', async () => held([], { readable: false, manageable: false })],
    ['a partner', refuse('NotAnInternalUser')]
  ])('shows nothing to %s', async (_who, apiPipelines) => {
    const api = { ...foundry(held([])), apiPipelines: vi.fn(apiPipelines) };
    draw(api);
    await waitFor(() => expect(api.apiPipelines).toHaveBeenCalledWith('acme-payments'));
    await act(async () => undefined);
    expect(screen.queryByRole('region')).toBeNull();
  });

  it('says that nobody is trusted yet, that a pipeline is suspended, and that Foundry did not keep who gave an SDK repository', async () => {
    await mount(foundry(held([])));
    expect([zone().getByText('Aucun pipeline ne peut lire de contrat ici.') !== null, zone().queryByRole('list')]).toEqual([true, null]);
    cleanup();
    await mount(foundry(held([{ ...docs, suspended: true }, { ...sdk, person: null, at: null }])));
    const [suspended, given] = items('Pipelines de confiance');
    expect(suspended).toMatch(/Suspendu : il ne lit rien, car l'équipe qui l'a ajouté n'a plus à la fois l'API et le dépôt\./);
    expect(given).toBe(`GitHub · ${SDK} · peut lire acme-payments · ajouté par un administrateur · dépôt SDKRévoquer`);
  });

  it.each([
    ['PipelineRepositoryNotBound', /^payments-team\/acme-payments-docs n'est pas un dépôt de l'espace qui possède l'API/],
    ['PipelineRepositoryNotReadable', /^Foundry ne peut pas lire payments-team\/acme-payments-docs sur GitHub/],
    ['PipelineAlreadyAuthorised', /^payments-team\/acme-payments-docs est déjà autorisé pour cette API$/]
  ])('AC-04: ties %s to the repository, which stays filled', async (reason, text) => {
    const api = foundry(held([]));
    api.authorisePipeline.mockImplementationOnce(refuse(reason, DOCS));
    await mount(api);
    await add();
    expect(zone().getByRole('alert').textContent).toMatch(text);
    expect([field().getAttribute('aria-invalid'), field().value, document.activeElement]).toEqual(['true', DOCS, field()]);
    expect(zone().getByRole('textbox', { description: new RegExp(text.source.replaceAll(/^\^|\$$/g, '')) })).toBeTruthy();
    expect(api.apiPipelines).toHaveBeenCalledTimes(2);

    fireEvent.change(field(), { target: { value: 'autre' } });
    expect(zone().queryByRole('alert')).toBeNull();
  });

  it('says that GitHub gave no answer, which is not about the repository, and lets Inès try again', async () => {
    const api = foundry(held([]));
    api.authorisePipeline.mockImplementationOnce(refuse('PipelineForgeUnavailable'));
    await mount(api);
    await add();
    expect(zone().getByRole('alert').textContent).toMatch(/^GitHub n'a pas répondu à Foundry/);
    expect([field().hasAttribute('aria-invalid'), document.activeElement]).toEqual([false, zone().getByRole('button', { name: 'Ajouter' })]);
    await press('Ajouter');
    expect(items('Pipelines de confiance')).toHaveLength(2);
  });

  it('asks Foundry once while it reads GitHub, says so, and revokes nothing meanwhile', async () => {
    const api = { ...foundry(held([docs])), authorisePipeline: vi.fn(() => new Promise<TrustedPipelines>(() => undefined)) };
    await mount(api);
    await add('payments-team/other');
    await press('Ajouter');
    await press(REVOKE);
    expect(api.authorisePipeline).toHaveBeenCalledOnce();
    expect([zone().getByRole('status').textContent, field().readOnly, screen.queryByRole('dialog')]).toEqual(['Foundry lit le dépôt sur GitHub…', true, null]);
  });

  it('AC-05: Inès revokes a pipeline once confirmed; it leaves the list and the journal keeps it', async () => {
    const api = foundry(WITH_DOCS);
    await mount(api);
    await press(REVOKE);
    expect(window_().getByText(`Le pipeline de ${DOCS} ne lit plus le contrat de acme-payments, dès son prochain appel.`)).toBeTruthy();
    await press('Annuler', window_());
    expect([screen.queryByRole('dialog'), document.activeElement]).toEqual([null, zone().getByRole('button', { name: REVOKE })]);
    expect(api.revokePipeline).not.toHaveBeenCalled();

    await press(REVOKE);
    await press(`Révoquer ${DOCS}`, window_());

    expect(api.revokePipeline).toHaveBeenCalledExactlyOnceWith('acme-payments', DOCS);
    expect([screen.queryByRole('dialog'), items('Pipelines de confiance')]).toEqual([null, [expect.stringContaining(SDK)]]);
    expect(items('Journal des pipelines de confiance')).toEqual([`${DOCS} révoqué pour acme-payments Inès, 2027-01-15`, `${DOCS} autorisé pour acme-payments Inès, 2026-12-26`]);
    expect(zone().getByRole('status').textContent).toBe(`${DOCS} ne lit plus le contrat de acme-payments.`);
    expect(document.activeElement).toBe(zone().getByRole('heading', { name: 'Pipelines de confiance' }));
  });

  it('warns that the SDK is no longer generated again, says how to trust it again, and asks once while Foundry answers', async () => {
    const api = { ...foundry(held([sdk])), revokePipeline: vi.fn(() => new Promise<TrustedPipelines>(() => undefined)) };
    await mount(api);
    await press(`Révoquer ${SDK} pour acme-payments`);
    expect(window_(SDK).getByText(/ce SDK n'est plus régénéré quand un nouveau contrat est en vigueur\.$/)).toBeTruthy();
    expect(window_(SDK).getByText(/demandez à un administrateur de l'instance de le donner de nouveau à Foundry\. Le journal garde cette révocation\.$/)).toBeTruthy();
    await press(`Révoquer ${SDK}`, window_(SDK));
    await press(`Révoquer ${SDK}`, window_(SDK));
    expect(api.revokePipeline).toHaveBeenCalledOnce();
  });

  it('says in the window that someone else revoked it first, and shows the list as it now is', async () => {
    const api = foundry(WITH_DOCS);
    api.revokePipeline.mockImplementationOnce(refuse('PipelineNotAuthorised'));
    await mount(api);
    await press(REVOKE);
    api.state.now = REVOKED;
    await press(`Révoquer ${DOCS}`, window_());
    expect(window_().getByRole('alert').textContent).toBe('Ce dépôt n\'est pas autorisé pour cette API, ou ne l\'est plus');
    await press('Annuler', window_());
    expect(items('Pipelines de confiance')).toHaveLength(1);
    expect(document.activeElement).toBe(zone().getByRole('heading', { name: 'Pipelines de confiance' }));
  });

  it('says why the pipelines cannot be read, and offers no decision', async () => {
    await mount({ ...foundry(held([])), apiPipelines: vi.fn(refuse('TrustedPipelinesUnreadable')) });
    expect(zone().getByRole('alert').textContent).toMatch(/^Foundry ne peut pas lire à quels pipelines il fait confiance/);
    expect([zone().queryByRole('form'), zone().queryByRole('list'), zone().queryByText('Aucun pipeline ne peut lire de contrat ici.')]).toEqual([null, null, null]);
  });
});
