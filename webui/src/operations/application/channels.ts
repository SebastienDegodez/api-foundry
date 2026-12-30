// The channel of an operation of an Events API as the person reads it (FR-101, FR-103): what it announces, whether the API sends
// or receives, its messages, each with its content and its headers apart, and the servers it is on, in the words of the page of
// a REST operation. What Foundry could not read is said, and no field stands in its place.
import { accessText } from '../../shared/kernel/accesses';
import { contractRows, shapeText, type AnswerRow } from '../../shared/kernel/answers';
import type { EventAccess, EventChannel, EventChannelPage, EventContent, EventMessage, EventServer } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { mockView, type MockView } from './channelMocks';

// What a content is, « objet » or why its fields are not shown, and its fields.
export type ContentView = { text: string; rows: AnswerRow[] };
export type MessageView = {
  key: string;
  name: string;
  title: string | null;
  description: string | null;
  contentType: string | null;
  payload: ContentView;
  // None when the contract declares none.
  headers: ContentView | null;
};
// Its note stands for the rest of a server Foundry could not read.
export type ServerView = { name: string; note: string | null; address: string; protocol: string; description: string | null; access: string };
export type ChannelFact = { term: string; detail: string };
export type ChannelView = {
  // What stands for the channel when Foundry could not read it.
  note: string | null;
  description: string | null;
  facts: ChannelFact[];
  parameters: AnswerRow[];
  messages: MessageView[];
  // Why there is no message; none when there is one.
  messagesNote: string | null;
  servers: ServerView[];
  // Why there is no server, or those missing beside the others; none when there is nothing to say.
  serversNote: string | null;
  // None beside a channel Foundry could not read, while no pass read its mock either.
  mock: MockView | null;
};

const accessOf = (label: Label, access: EventAccess | undefined) => accessText(label, access ?? {}) ?? label('ui.channels.access.unsaid');

function contentView(label: Label, content: EventContent): ContentView {
  const rows = contractRows(label, content.fields);
  if (!content.readable) {
    return { text: label('ui.channels.content.unread'), rows };
  }
  if (content.format) {
    return { text: label('ui.channels.content.format', content.format), rows };
  }
  return { text: content.type ? shapeText(label, content.type) : label('ui.channels.content.none'), rows };
}

function messageView(label: Label, message: EventMessage, index: number): MessageView {
  const name = message.name ?? label('ui.channels.message.unnamed', index + 1);
  return {
    key: String(index),
    name,
    title: message.title && message.title !== name ? message.title : null,
    description: message.description ?? null,
    contentType: message.contentType ?? null,
    payload: contentView(label, message.payload),
    headers: message.headers ? contentView(label, message.headers) : null
  };
}

const serverView = (label: Label, server: EventServer): ServerView => ({
  name: server.name,
  note: server.unresolved ? label('ui.channels.server.unresolved') : null,
  address: server.address ?? label('ui.channels.server.noAddress'),
  protocol: server.protocol ?? label('ui.channels.server.noProtocol'),
  description: server.description ?? null,
  access: accessOf(label, server.access)
});

// The address when the title of the page is not it already, the direction, then what the contract says of the operation itself.
function factsOf(label: Label, channel: EventChannel): ChannelFact[] {
  const named = channel.operation.endsWith(` ${channel.address}`);
  return [
    ...(channel.address && !named ? [{ term: label('ui.channels.address'), detail: channel.address }] : []),
    { term: label('ui.channels.direction'), detail: label(`ui.channels.direction.${channel.direction ?? 'unsaid'}`) },
    ...(channel.purpose ? [{ term: label('ui.channels.purpose'), detail: channel.purpose }] : []),
    ...(channel.access ? [{ term: label('ui.operations.access'), detail: accessOf(label, channel.access) }] : [])
  ];
}

// Why no server is shown, or not every one: the channel is elsewhere, names servers the contract does not declare, or the contract gives none.
function serversText(label: Label, { unresolved, servers = [] }: EventChannel, declared: EventServer[]): string | null {
  if (unresolved) {
    return label('ui.channels.servers.unresolved');
  }
  const missing = servers.filter(name => !declared.some(server => server.name === name));
  if (missing.length > 0) {
    return label('ui.channels.servers.undeclared', missing.join(', '));
  }
  return declared.length > 0 ? null : label('ui.channels.servers.none');
}

export function channelView(label: Label, page: EventChannelPage): ChannelView {
  const { channel } = page;
  if (!channel) {
    const mock = page.mock ? mockView(label, page) : null;
    return { note: label(`ui.channels.reading.${page.reading}`), description: null, facts: [], parameters: [], messages: [], messagesNote: null, servers: [], serversNote: null, mock };
  }
  return {
    note: null,
    description: channel.description ?? null,
    facts: factsOf(label, channel),
    parameters: contractRows(label, channel.parameters),
    messages: channel.messages.map((message, index) => messageView(label, message, index)),
    messagesNote: channel.messages.length > 0 ? null : label(channel.unresolved ? 'ui.channels.message.unresolved' : 'ui.channels.message.none'),
    servers: page.servers.map(server => serverView(label, server)),
    serversNote: serversText(label, channel, page.servers),
    mock: mockView(label, page)
  };
}
