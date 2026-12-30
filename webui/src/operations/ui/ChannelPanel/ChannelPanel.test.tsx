import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { MockView } from '../../application/channelMocks';
import type { ChannelView, MessageView } from '../../application/channels';
import { ChannelPanel } from './ChannelPanel';

afterEach(cleanup);

const label = (key: string, ...parameters: unknown[]) => [key.replace('ui.channels.', ''), ...parameters].join(' ');
const row = { name: 'orderId', type: 'chaîne', rule: 'requis', meaning: { deprecated: null, description: null, values: [] } };
const message = (change: Partial<MessageView> = {}): MessageView => ({
  key: '0', name: 'OrderCreated', title: null, description: null, contentType: null, payload: { text: 'objet', rows: [row] }, headers: null, ...change
});
const channel = (change: Partial<ChannelView> = {}): ChannelView => ({
  note: null, description: null, facts: [{ term: 'Sens', detail: 'L’API envoie' }], parameters: [], messages: [message()], messagesNote: null, servers: [], serversNote: null, mock: null, ...change
});
const show = (view: ChannelView | null, chosen: MessageView | null = view?.messages[0] ?? null, chooseMessage = vi.fn()) =>
  render(<ChannelPanel vm={{ label, channel: view, message: chosen, chooseMessage, examples: [], example: null, chooseExample: vi.fn(), microcksUrl: null, copy: vi.fn(), copied: false }} />);

describe('ChannelPanel', () => {
  it('shows nothing before Foundry answered, then the sentence that stands for a channel it could not read', () => {
    expect(show(null).container.textContent).toBe('');
    show(channel({ note: 'Contrat illisible' }));
    expect(screen.getByRole('status').textContent).toBe('Contrat illisible');
    expect(screen.queryByRole('article')).toBeNull();
  });

  it('keeps the examples and the mock beside a contract Foundry could not read, and says nothing of examples no pass read', () => {
    const mock: MockView = { examples: [], leftOut: null, standing: 'not sent', targets: [], destinationsLeftOut: null, microcksUrl: null, known: true };
    show(channel({ note: 'Contrat illisible', messages: [], mock }));
    expect(screen.getByRole('status').textContent).toBe('Contrat illisible');
    expect(screen.getByRole('region', { name: 'examples' })).toBeTruthy();
    expect(screen.getByRole('region', { name: 'mock' }).textContent).toContain('not sent');
    expect(screen.queryByRole('region', { name: 'servers' })).toBeNull();
    cleanup();
    show(channel({ mock: { ...mock, known: false } }));
    expect(screen.queryByRole('region', { name: 'examples' })).toBeNull();
    expect(screen.getByRole('region', { name: 'mock' })).toBeTruthy();
  });

  it('shows what the channel announces, the fields of its message, and its headers apart', () => {
    show(channel({ description: 'Une commande est créée', messages: [message({ title: 'Commande créée', description: 'Une fois par commande', contentType: 'application/json', headers: { text: 'objet', rows: [{ ...row, name: 'trace' }] } })] }));
    expect(screen.getByText('Une commande est créée')).toBeTruthy();
    expect(screen.getByRole('definition').textContent).toBe('L’API envoie');
    const shown = screen.getByRole('region', { name: 'message' });
    expect(shown.textContent).toContain('OrderCreatedapplication/jsonCommande crééeUne fois par commande');
    expect(within(within(shown).getByRole('table', { name: 'content' })).getByRole('rowheader').textContent).toBe('orderId');
    expect(within(within(shown).getByRole('table', { name: 'headers' })).getByRole('rowheader').textContent).toBe('trace');
    expect(screen.queryByRole('radio')).toBeNull();
    expect(screen.queryByRole('region', { name: 'parameters' })).toBeNull();
  });

  it('gives the choice between several messages', () => {
    const chooseMessage = vi.fn();
    const messages = [message({ name: 'OrderPaid' }), message({ key: '1', name: 'OrderRefunded' })];
    show(channel({ messages }), messages[0], chooseMessage);
    const choice = screen.getByRole('group', { name: 'message.choose' });
    expect(within(choice).getByRole<HTMLInputElement>('radio', { name: 'OrderPaid' }).checked).toBe(true);
    fireEvent.click(within(choice).getByRole('radio', { name: 'OrderRefunded' }));
    expect(chooseMessage).toHaveBeenCalledWith('1');
  });

  it('says why a content has no field, without table', () => {
    show(channel({ messages: [message({ payload: { text: 'Décrit en Avro', rows: [] } })] }));
    expect(screen.getByText('Décrit en Avro')).toBeTruthy();
    expect(screen.queryByRole('table')).toBeNull();
  });

  it('shows the parameters of the address, and says there is neither message nor server', () => {
    show(channel({ parameters: [{ ...row, name: 'region' }], messages: [], messagesNote: 'no message', serversNote: 'no server' }));
    expect(within(screen.getByRole('region', { name: 'parameters' })).getByRole('rowheader').textContent).toBe('region');
    expect(screen.getByText('no message')).toBeTruthy();
    expect(screen.getByText('no server')).toBeTruthy();
  });

  it('shows where and how to connect', () => {
    show(channel({ servers: [
      { name: 'production', note: null, address: 'broker:9093', protocol: 'kafka', description: 'La production', access: 'SASL' }, { name: 'recette', note: null, address: 'recette:9092', protocol: 'kafka', description: null, access: 'Aucune' }
    ] }));
    expect(within(screen.getByRole('list', { name: 'servers' })).getAllByRole('listitem').map(item => item.textContent))
      .toEqual(['productionbroker:9093kafkaLa productionui.operations.accessSASL', 'recetterecette:9092kafkaui.operations.accessAucune']);
  });

  it('shows a server placed elsewhere by its name and why, and the servers left undeclared under the others', () => {
    show(channel({ servers: [{ name: 'production', note: 'dans un autre fichier', address: 'adresse non précisée', protocol: 'protocole non précisé', description: null, access: 'non dite' }], serversNote: 'ancien, non déclaré' }));
    const servers = screen.getByRole('region', { name: 'servers' });
    expect(within(servers).getByRole('listitem').textContent).toBe('productiondans un autre fichier');
    expect(within(servers).getByText('ancien, non déclaré')).toBeTruthy();
  });
});
