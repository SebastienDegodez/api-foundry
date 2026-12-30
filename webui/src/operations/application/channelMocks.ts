// The mock of the channel of an Events API as the person reads it (FR-104, FR-105): the examples Microcks holds, each with where it
// comes from and whether a person reviewed it, then where to listen. An interval is given only over a protocol Microcks is known to
// send over; nothing is given when it does not send the messages, and the sentence says why.
import type { EventChannelPage, EventExample, EventMock, EventMockTarget } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { indentedJson } from './jsonScalars';

export type ExampleView = {
  key: string;
  name: string;
  // The key of its message; none when nothing says which one it is an example of.
  message: string | null;
  reviewed: boolean;
  // Whether it was reviewed, then where it comes from.
  standing: string;
  origin: string;
  headers: { name: string; value: string }[];
  content: string;
  microcksUrl: string | null;
};
// A value to copy, under the word the protocol has for it.
export type ListenLine = { key: string; term: string; value: string };
export type ListenView = {
  key: string;
  protocol: string;
  lines: ListenLine[];
  // What Microcks does not tell: whether it sends over this protocol, beside another it does send over, and the address.
  notes: string[];
  // The protocol, every line and the interval when it is known, to paste as they are.
  all: string;
};
export type MockView = {
  examples: ExampleView[];
  leftOut: string | null;
  // Whether Microcks sends the messages, and every how many seconds, else why not.
  standing: string;
  targets: ListenView[];
  destinationsLeftOut: string | null;
  microcksUrl: string | null;
  // False until a pass reads the mock: whether there are examples is not known.
  known: boolean;
};

// The name of each protocol, never translated, and what it calls its address and its destination.
const PROTOCOLS: Record<string, { name: string; broker: string; destination: string }> = {
  KAFKA: { name: 'Kafka', broker: 'broker', destination: 'topic' },
  MQTT: { name: 'MQTT', broker: 'broker', destination: 'topic' },
  AMQP: { name: 'AMQP', broker: 'broker', destination: 'exchange' },
  NATS: { name: 'NATS', broker: 'broker', destination: 'subject' },
  WS: { name: 'WebSocket', broker: 'address', destination: 'path' },
  GOOGLEPUBSUB: { name: 'Google Pub/Sub', broker: 'project', destination: 'topic' },
  SQS: { name: 'Amazon SQS', broker: 'region', destination: 'queue' },
  SNS: { name: 'Amazon SNS', broker: 'region', destination: 'topic' },
  IBMMQ: { name: 'IBM MQ', broker: 'broker', destination: 'queue' }
};

const exampleView = (label: Label, example: EventExample, index: number): ExampleView => ({
  key: String(index),
  name: example.name,
  message: example.message === null ? null : String(example.message),
  reviewed: example.reviewed,
  standing: label(example.reviewed ? 'ui.channels.examples.reviewed' : 'ui.channels.examples.notReviewed'),
  origin: label(example.ofContract ? 'ui.channels.examples.ofContract' : 'ui.channels.examples.ofOtherFile'),
  headers: example.headers,
  content: example.content ? indentedJson(example.content) : label('ui.channels.examples.empty'),
  microcksUrl: example.microcksUrl
});

// A WebSocket is one address, its path after the host; any other protocol has its broker, then its destinations.
function linesOf(label: Label, { protocol, broker, destinations }: EventMockTarget): ListenLine[] {
  const words = PROTOCOLS[protocol] ?? { broker: 'broker', destination: 'topic' };
  const line = (word: string, value: string): ListenLine => ({ key: `${word}-${value}`, term: label(`ui.channels.mock.${word}`), value });
  if (protocol === 'WS' && broker) {
    return destinations.map(path => line('address', broker + path));
  }
  return [...(broker ? [line(words.broker, broker)] : []), ...destinations.map(destination => line(words.destination, destination))];
}

function listenView(label: Label, target: EventMockTarget, { standing, everySeconds }: EventMock): ListenView {
  const protocol = PROTOCOLS[target.protocol]?.name ?? target.protocol;
  const lines = linesOf(label, target);
  const told = [
    { term: label('ui.channels.mock.protocol'), value: protocol },
    ...lines,
    ...(everySeconds === null || !target.confirmed ? [] : [{ term: label('ui.channels.mock.interval'), value: label('ui.channels.mock.interval.seconds', everySeconds) }])
  ];
  return {
    key: target.protocol,
    protocol,
    lines,
    notes: [
      ...(target.confirmed || standing === 'unconfirmed' ? [] : [label('ui.channels.mock.protocolUnconfirmed', protocol)]),
      ...(target.broker ? [] : [label('ui.channels.mock.brokerUnknown')])
    ],
    all: told.map(({ term, value }) => `${term}: ${value}`).join('\n')
  };
}

function leftOutText(label: Label, what: 'examples' | 'mock', leftOut: number): string | null {
  if (leftOut === 0) {
    return null;
  }
  return leftOut === 1 ? label(`ui.channels.${what}.leftOut.one`) : label(`ui.channels.${what}.leftOut.many`, leftOut);
}

export function mockView(label: Label, { mock, microcksUrl }: Pick<EventChannelPage, 'mock' | 'microcksUrl'>): MockView {
  if (!mock) {
    return { examples: [], leftOut: null, standing: label('ui.channels.mock.awaited'), targets: [], destinationsLeftOut: null, microcksUrl, known: false };
  }
  return {
    examples: mock.examples.map((example, index) => exampleView(label, example, index)),
    leftOut: leftOutText(label, 'examples', mock.leftOut),
    standing: label(`ui.channels.mock.${mock.standing}`, ...(mock.everySeconds === null ? [] : [mock.everySeconds])),
    targets: mock.targets.map(target => listenView(label, target, mock)),
    destinationsLeftOut: leftOutText(label, 'mock', mock.destinationsLeftOut),
    microcksUrl,
    known: true
  };
}

// The examples to read with this message: its own, then those of a message nobody names; all of them without message.
export const examplesOf = (mock: MockView | null, message: string | null): ExampleView[] =>
  (mock?.examples ?? []).filter(example => message === null || example.message === null || example.message === message);
