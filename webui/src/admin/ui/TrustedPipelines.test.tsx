import { resolve } from 'node:path';
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type TrustedPipeline, type TrustedPipelines } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { messageFile } from '../../testing/messageFile';
import { AdminScreen } from './AdminScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;
afterEach(cleanup);

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const line = (api: string, repository: string): TrustedPipeline => ({ api, forge: 'GitHub', repository, person: 'Thomas', at: '2026-12-26T10:00:00Z', sdk: false, suspended: false });
const listed = (pipelines: TrustedPipeline[]): TrustedPipelines => ({ readable: true, manageable: true, pipelines, decisions: [] });
const mount = (overrides: Parameters<typeof fakeFoundryApi>[0]) =>
  render(<AdminScreen api={fakeFoundryApi(overrides)} saveFile={vi.fn()} labels={labels} onBack={vi.fn()} onNamed={vi.fn()} onMembers={vi.fn()} onRefusal={vi.fn()} />);
const zone = async () => within(await screen.findByRole('region', { name: 'Pipelines de confiance' }));

describe('the zone « Pipelines de confiance » of the Administration (EP-007)', () => {
  it('AC-01: shows the pipelines of every API, and adds one for the API chosen', async () => {
    let now = listed([line('acme-orders', 'orders-team/docs')]);
    const authorisePipeline = vi.fn(async (api: string, repository: string) => {
      now = listed([...now.pipelines, line(api, repository)]);
      return listed([line(api, repository)]);
    });
    const served = (name: string) => ({ name, version: '1.0.0', protocol: 'REST', owner: { kind: 'team' as const, teams: ['payments-team'] } });
    mount({
      trustedPipelines: async () => now, authorisePipeline, sdkRepositories: async () => ({ repositories: [] }),
      catalogue: async () => ({ apis: [served('acme-payments'), served('acme-orders')], verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'], recentChanges: [] })
    });
    const pipelines = await zone();
    await waitFor(() => expect(pipelines.getAllByRole('option').map(option => option.textContent)).toEqual(['acme-orders', 'acme-payments']));

    fireEvent.change(pipelines.getByRole('combobox', { name: 'API' }), { target: { value: 'acme-payments' } });
    fireEvent.change(pipelines.getByRole('textbox', { name: 'Dépôt GitHub du pipeline' }), { target: { value: 'payments-team/docs' } });
    await act(async () => fireEvent.click(pipelines.getByRole('button', { name: 'Ajouter' })));

    expect(authorisePipeline).toHaveBeenCalledExactlyOnceWith('acme-payments', 'payments-team/docs');
    expect(within(pipelines.getByRole('list', { name: 'Pipelines de confiance' })).getAllByRole('listitem').map(item => item.textContent)).toEqual([
      'GitHub · orders-team/docs · peut lire acme-orders · ajouté par ThomasRévoquer', 'GitHub · payments-team/docs · peut lire acme-payments · ajouté par ThomasRévoquer'
    ]);
    expect(pipelines.getByText(/Ceux d'une API privée à d'autres équipes ne sont pas montrés ici/)).toBeTruthy();
  });

  it('is offered to no one who does not administer the instance', async () => {
    const trustedPipelines = vi.fn(async () => { throw new FoundryRefusal('sent', 'NotAnAdministrator', []); });
    mount({ trustedPipelines });
    await waitFor(() => expect(trustedPipelines).toHaveBeenCalled());
    await act(async () => undefined);
    expect(screen.queryByRole('region', { name: 'Pipelines de confiance' })).toBeNull();
  });
});
