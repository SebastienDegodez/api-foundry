import { resolve } from 'node:path';
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { PartnerApiPage, PartnerClientGenerator } from '../../../shared/kernel/foundry';
import { clientCommands, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { PartnerPortalScreen } from '../PartnerPortalScreen/PartnerPortalScreen';
import { PartnerToolsScreen } from './PartnerToolsScreen';

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const page: PartnerApiPage = {
  name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z', description: null,
  operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: null }, { operation: 'GET /health', key: 'GET /health', group: null }],
  license: { name: 'Conditions partenaires Acme', url: 'https://acme.example/conditions-partenaires' }
};
const api = (overrides = {}) => fakeFoundryApi({ partnerApi: async () => page, ...overrides });
const generator = async (): Promise<PartnerClientGenerator> => ({ generator: 'Kiota', version: '1.40.0', languages: [
  { language: 'csharp', maturity: 'stable', proved: true, packages: [{ name: 'Microsoft.Kiota.Bundle', version: '2.2.0' }], commands: clientCommands('csharp') },
  { language: 'python', maturity: 'stable', proved: true, packages: [{ name: 'microsoft-kiota-bundle', version: '1.19.1' }], commands: clientCommands('python') },
  { language: 'dart', maturity: 'experimental', proved: false, packages: [{ name: 'microsoft_kiota_bundle', version: '0.1.2' }], commands: clientCommands('dart') }
] });

afterEach(cleanup);

describe('PartnerToolsScreen', () => {
  it('gives the .NET command of the operation ready to copy, its packages and the licence of the contract (AC-04)', async () => {
    const copyText = vi.fn(async () => {});
    render(<PartnerToolsScreen api={api()} name="acme-payments" operation="refunds.create" labels={labels} onRefusal={vi.fn()} copyText={copyText} />);

    expect(await screen.findByRole('heading', { level: 2, name: 'Vos outils · refunds.create' })).not.toBeNull();
    const dotnet = within(screen.getByRole('region', { name: 'C#' }));
    const command = 'foundry client generate acme-payments --ops refunds.create --lang csharp';
    expect(within(dotnet.getByRole('group', { name: 'Commande de génération (C#)' })).getByText(command)).not.toBeNull();
    expect(within(dotnet.getByRole('list', { name: 'Paquets Kiota à ajouter au projet .NET' })).getByRole('listitem').textContent).toBe('Microsoft.Kiota.Bundle 2.2.0');
    expect(screen.getByRole('link', { name: 'Licence : Conditions partenaires Acme' }).getAttribute('href')).toBe('https://acme.example/conditions-partenaires');
    expect(screen.getByRole('link', { name: 'Retour à refunds.create' }).getAttribute('href')).toBe('#partners/acme-payments/refunds.create');
    expect(screen.getByRole('status').textContent).toBe('');
    fireEvent.click(dotnet.getByRole('button', { name: 'Copier la commande (C#)' }));
    await vi.waitFor(() => expect(screen.getByRole('status').textContent).toBe('Commande copiée'));
    expect(copyText).toHaveBeenCalledWith(command);
  });

  it('gives a command in each language, with what Kiota and Foundry say of it', async () => {
    render(<PartnerToolsScreen api={api({ partnerClientGenerator: generator })} name="acme-payments" operation="refunds.create" labels={labels} onRefusal={vi.fn()} />);

    const python = within(await screen.findByRole('region', { name: 'Python' }));
    expect(python.getByText('foundry client generate acme-payments --ops refunds.create --lang python')).not.toBeNull();
    expect(python.getByText('pip install microsoft-kiota-bundle==1.19.1')).not.toBeNull();
    expect(python.getByRole('button', { name: 'Copier la commande d\'installation (Python)' })).not.toBeNull();
    expect(python.getByText('Éprouvé par Foundry')).not.toBeNull();
    const dart = within(screen.getByRole('region', { name: 'Dart' }));
    expect(dart.getByText('Expérimental chez Kiota')).not.toBeNull();
    expect(dart.getByText('Pas encore éprouvé par Foundry')).not.toBeNull();
    expect(dart.getByText('foundry client generate acme-payments --ops refunds.create --lang dart')).not.toBeNull();
  });

  it.each([[null, 'Retour à acme-payments', 'Vos outils · acme-payments'], ['GET /health', 'Retour à GET /health', 'Vos outils · GET /health']])(
    'gives the command of the whole client for the API, and for an operation without operationId (%s)', async (operation, back, title) => {
      render(<PartnerToolsScreen api={api()} name="acme-payments" operation={operation} labels={labels} onRefusal={vi.fn()} />);

      expect(await screen.findByText('foundry client generate acme-payments --lang csharp')).not.toBeNull();
      expect(screen.getByRole('heading', { level: 2, name: title })).not.toBeNull();
      expect(screen.getByText('Générez dans votre dépôt le client typé des opérations de l\'API acme-payments ouvertes à votre entreprise.')).not.toBeNull();
      expect(screen.getByRole('link', { name: back })).not.toBeNull();
    });

  it.each(['http://acme.example', 'javascript:alert(1)', null])('writes the licence as a text when its address cannot be followed (%s)', async url => {
    render(<PartnerToolsScreen api={api({ partnerApi: async () => ({ ...page, license: { name: '<b>Conditions</b>', url } }) })} name="acme-payments" operation={null} labels={labels} onRefusal={vi.fn()} />);

    expect(await screen.findByText('Licence : <b>Conditions</b>')).not.toBeNull();
    expect(screen.queryByRole('link', { name: /Licence/ })).toBeNull();
  });

  it('says nothing of a licence the contract does not give', async () => {
    render(<PartnerToolsScreen api={api({ partnerApi: async () => ({ ...page, license: null }) })} name="acme-payments" operation={null} labels={labels} onRefusal={vi.fn()} />);

    expect(await screen.findByRole('region', { name: 'C#' })).not.toBeNull();
    expect(screen.queryByText(/Licence/)).toBeNull();
  });

  it('says « Page introuvable » alike for an API not open and for an operation the page of the API does not list, without their names', async () => {
    render(<PartnerToolsScreen api={api()} name="acme-payments" operation="methods.delete" labels={labels} onRefusal={vi.fn()} />);
    expect(await screen.findByRole('heading', { name: 'Page introuvable' })).not.toBeNull();
    expect(screen.queryByText(/methods|acme/)).toBeNull();
    const masked = document.body.innerHTML;
    cleanup();
    render(<PartnerToolsScreen api={fakeFoundryApi()} name="acme-ledger" operation={null} labels={labels} onRefusal={vi.fn()} />);
    expect(await screen.findByRole('heading', { name: 'Page introuvable' })).not.toBeNull();
    expect(document.body.innerHTML).toBe(masked);
  });

  it('hands any other refusal to the page, nothing shown, and a copy the browser refuses', async () => {
    const onRefusal = vi.fn();
    render(<PartnerToolsScreen api={api({ partnerClientGenerator: async () => { throw new Error('down'); } })} name="acme-payments" operation={null} labels={labels} onRefusal={onRefusal} />);
    await vi.waitFor(() => expect(onRefusal).toHaveBeenCalledOnce());
    expect(screen.queryByRole('heading')).toBeNull();
    cleanup();
    onRefusal.mockClear();
    render(<PartnerToolsScreen api={api()} name="acme-payments" operation={null} labels={labels} onRefusal={onRefusal} copyText={async () => { throw new Error('denied'); }} />);
    fireEvent.click(await screen.findByRole('button', { name: 'Copier la commande (C#)' }));
    await vi.waitFor(() => expect(onRefusal).toHaveBeenCalledOnce());
    expect(screen.getByRole('status').textContent).toBe('');
  });

  it('opens from the portal, by the link of the page of the API or of the operation', async () => {
    const props = { api: api(), catalogue: { company: 'lumen-bank', name: 'Lumen Bank', apis: [] }, labels, onRefusal: vi.fn() };
    render(<PartnerPortalScreen {...props} opened={{ api: 'acme-payments', operation: null }} />);
    expect((await screen.findByRole('link', { name: 'Vos outils' })).getAttribute('href')).toBe('#partner-tools/acme-payments');
    cleanup();
    render(<PartnerPortalScreen {...props} opened={{ api: 'acme-payments', operation: 'refunds.create', tools: true }} />);
    expect(await screen.findByRole('heading', { name: 'Vos outils · refunds.create' })).not.toBeNull();
  });
});
