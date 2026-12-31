import { describe, expect, it } from 'vitest';
import type { EventChannel, EventContent, EventServer } from '../../shared/kernel/foundry';
import { anEventChannel } from '../../testing/fakeFoundryApi';
import { channelView } from './channels';

const label = (key: string, ...parameters: unknown[]) => [key.replace('ui.channels.', ''), ...parameters].join(' ');
const page = anEventChannel();
const channel = page.channel as EventChannel;
const viewOf = (change: Partial<EventChannel>, servers: EventServer[] = []) => channelView(label, { ...page, channel: { ...channel, ...change }, servers });
const contentOf = (payload: EventContent) => viewOf({ messages: [{ name: 'M', payload }] }).messages[0]?.payload;

describe('channelView', () => {
  it('says what the channel announces, what the API does, and the message with its fields', () => {
    expect(channelView(label, page)).toMatchObject({
      note: null, description: 'Une commande vient d’être créée.', facts: [{ term: 'direction', detail: 'direction.sends' }], parameters: [],
      messages: [{ key: '0', name: 'OrderCreated', title: null, description: null, contentType: null, headers: null,
        payload: { text: 'ui.operations.type.object', rows: [{ name: 'orderId', type: 'ui.operations.type.string', rule: 'ui.operations.required' }] } }],
      servers: [{ name: 'production', note: null, address: 'broker.acme.test:9093', protocol: 'kafka', description: null, access: 'access.unsaid' }]
    });
  });

  it('gives the address when the operation is not named by it, and what the contract says of the operation', () => {
    expect(viewOf({ operation: 'RECEIVE cancelOrder', direction: 'receives', purpose: 'Annuler', access: { security: ['plain'], securityOptional: false } }).facts).toEqual([
      { term: 'address', detail: 'orders/created' }, { term: 'direction', detail: 'direction.receives' },
      { term: 'purpose', detail: 'Annuler' }, { term: 'ui.operations.access', detail: 'ui.operations.access.plain' }
    ]);
    expect(viewOf({ operation: 'SEND x', direction: null, address: null }).facts).toEqual([{ term: 'direction', detail: 'direction.unsaid' }]);
  });

  it.each(['awaited', 'unreadable', 'undescribed', 'tooLarge'] as const)('says why there is no channel: %s', reading => {
    expect(channelView(label, { ...page, reading, channel: null, servers: [] })).toEqual({ note: `reading.${reading}`, description: null, facts: [], parameters: [], messages: [], messagesNote: null, servers: [], serversNote: null, mock: null });
  });

  it('gives the mock beside a channel it cannot read', () => {
    const mock = { standing: 'noExample' as const, everySeconds: null, targets: [], destinationsLeftOut: 0, leftOut: 0, examples: [] };
    expect(channelView(label, { ...page, reading: 'unreadable', channel: null, servers: [], mock }).mock).toMatchObject({ standing: 'mock.noExample', known: true });
  });

  it('has no description when the contract says nothing of the channel', () => {
    expect(viewOf({ description: undefined }).description).toBeNull();
  });

  it('says why there is no message or no server, and nothing when there is one', () => {
    const notes = ({ messagesNote, serversNote }: ReturnType<typeof viewOf>) => [messagesNote, serversNote];
    expect(notes(viewOf({ messages: [] }))).toEqual(['message.none', 'servers.none']);
    expect(notes(viewOf({ messages: [], servers: ['ancien', 'oubli'] }))).toEqual(['message.none', 'servers.undeclared ancien, oubli']);
    expect(notes(viewOf({ messages: [], servers: [], unresolved: true }))).toEqual(['message.unresolved', 'servers.unresolved']);
    expect(notes(channelView(label, page))).toEqual([null, null]);
    expect(notes(viewOf({ servers: ['production'] }, page.servers))).toEqual([null, null]);
  });

  it('names the servers the contract does not declare beside those it does', () => {
    const view = viewOf({ servers: ['production', 'ancien', 'oubli'] }, page.servers);
    expect(view.servers.map(server => server.name)).toEqual(['production']);
    expect(view.serversNote).toBe('servers.undeclared ancien, oubli');
  });

  it('says why a content has no field', () => {
    expect(contentOf({ readable: false, type: null, fields: [] })).toEqual({ text: 'content.unread', rows: [] });
    expect(contentOf({ readable: true, type: null, fields: [], format: 'Avro' })).toEqual({ text: 'content.format Avro', rows: [] });
    expect(contentOf({ readable: true, type: null, fields: [] })).toEqual({ text: 'content.none', rows: [] });
    expect(contentOf({ readable: true, type: { kind: 'array', items: 'object', format: null, unit: null }, fields: [] })?.text).toBe('ui.operations.answers.list ui.operations.type.object');
  });

  it('names a message the contract leaves without name, says its title once, and keeps its headers apart', () => {
    const payload: EventContent = { readable: true, type: null, fields: [] };
    const { messages } = viewOf({ messages: [{ name: null, title: 'Titre', description: 'Sens', contentType: 'application/json', payload, headers: payload }, { name: 'B', title: 'B', payload }] });
    expect(messages).toMatchObject([
      { name: 'message.unnamed 1', title: 'Titre', description: 'Sens', contentType: 'application/json', headers: { text: 'content.none' } },
      { name: 'B', title: null, headers: null }
    ]);
  });

  it('says that a server is placed elsewhere, rather than what the contract would leave unsaid of it', () => {
    expect(viewOf({}, [{ name: 'a', address: null, protocol: null, unresolved: true }]).servers[0]).toMatchObject({ name: 'a', note: 'server.unresolved' });
  });

  it('says what a server leaves unsaid, and that it asks for nothing', () => {
    expect(viewOf({}, [{ name: 'a', address: null, protocol: null, description: 'Le premier', access: { security: [], securityOptional: false } }]).servers)
      .toEqual([{ name: 'a', note: null, address: 'server.noAddress', protocol: 'server.noProtocol', description: 'Le premier', access: 'ui.operations.access.none' }]);
  });
});
