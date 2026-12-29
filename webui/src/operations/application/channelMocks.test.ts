import { describe, expect, it } from 'vitest';
import type { EventExample, EventMock, EventMockTarget } from '../../shared/kernel/foundry';
import { examplesOf, mockView } from './channelMocks';

const label = (key: string, ...parameters: unknown[]) => [key.replace('ui.channels.', ''), ...parameters].join(' ');
const example: EventExample = { name: 'commande payée', message: 0, headers: [{ name: 'trace', value: 'c-1' }], content: '{"id":1}', ofContract: true, reviewed: false, microcksUrl: null };
const mock = (change: Partial<EventMock> = {}): EventMock => ({ standing: 'sent', everySeconds: 3, targets: [], examples: [example], leftOut: 0, ...change });
const viewOf = (change: Partial<EventMock> = {}) => mockView(label, { mock: mock(change), microcksUrl: null });
const listenTo = (target: EventMockTarget) => viewOf({ targets: [target] }).targets[0];

describe('mockView', () => {
  it('gives each example its headers, its content, where it comes from and whether a person reviewed it', () => {
    const { examples } = viewOf({ examples: [example, { ...example, name: 'relu', message: null, content: '', ofContract: false, reviewed: true, microcksUrl: 'https://m' }] });
    expect(examples).toEqual([
      { key: '0', name: 'commande payée', message: '0', reviewed: false, standing: 'examples.notReviewed', origin: 'examples.ofContract', headers: example.headers, content: '{\n  "id": 1\n}', microcksUrl: null },
      { key: '1', name: 'relu', message: null, reviewed: true, standing: 'examples.reviewed', origin: 'examples.ofOtherFile', headers: example.headers, content: 'examples.empty', microcksUrl: 'https://m' }
    ]);
  });

  it('says every how many seconds Microcks sends the messages, and gives the broker and each topic to copy', () => {
    const view = viewOf({ targets: [{ protocol: 'KAFKA', broker: 'kafka.test:9092', destinations: ['orders-fr', 'orders-de'] }] });
    expect(view).toMatchObject({ standing: 'mock.sent 3', known: true, leftOut: null });
    expect(view.targets).toEqual([{
      key: 'KAFKA', protocol: 'Kafka', note: null,
      lines: [{ key: 'broker-kafka.test:9092', term: 'mock.broker', value: 'kafka.test:9092' }, { key: 'topic-orders-fr', term: 'mock.topic', value: 'orders-fr' }, { key: 'topic-orders-de', term: 'mock.topic', value: 'orders-de' }],
      all: 'mock.protocol: Kafka\nmock.broker: kafka.test:9092\nmock.topic: orders-fr\nmock.topic: orders-de\nmock.interval: mock.interval.seconds 3'
    }]);
  });

  it('joins the address and the path of a WebSocket, and gives the path alone without address', () => {
    expect(listenTo({ protocol: 'WS', broker: 'microcks.test:8081', destinations: ['/api/ws/a/1/b'] })).toMatchObject({ protocol: 'WebSocket', note: null, lines: [{ term: 'mock.address', value: 'microcks.test:8081/api/ws/a/1/b' }] });
    expect(listenTo({ protocol: 'WS', broker: null, destinations: ['/api/ws/a/1/b'] })).toMatchObject({ note: 'mock.brokerUnknown', lines: [{ term: 'mock.path', value: '/api/ws/a/1/b' }] });
  });

  it('says a broker is not known rather than inventing it, and names a protocol it does not know as Microcks does', () => {
    expect(listenTo({ protocol: 'KAFKA', broker: null, destinations: ['a'] })).toMatchObject({ note: 'mock.brokerUnknown', lines: [{ term: 'mock.topic', value: 'a' }] });
    expect(listenTo({ protocol: 'PULSAR', broker: 'b', destinations: ['a'] })).toMatchObject({ protocol: 'PULSAR', lines: [{ term: 'mock.broker' }, { term: 'mock.topic' }] });
  });

  it.each([
    ['MQTT', 'broker', 'topic'], ['AMQP', 'broker', 'exchange'], ['NATS', 'broker', 'subject'], ['GOOGLEPUBSUB', 'project', 'topic'], ['SQS', 'region', 'queue'], ['SNS', 'region', 'topic'], ['IBMMQ', 'broker', 'queue']
  ])('speaks the words of %s', (protocol, broker, destination) => {
    expect(listenTo({ protocol, broker: 'b', destinations: ['a'] })?.lines.map(line => line.term)).toEqual([`mock.${broker}`, `mock.${destination}`]);
  });

  it.each(['noComponent', 'stopped', 'intervalNotServed', 'onRequest', 'noExample', 'noProtocol'] as const)('says why Microcks does not send the messages, without address: %s', standing => {
    expect(viewOf({ standing, everySeconds: null })).toMatchObject({ standing: `mock.${standing}`, targets: [], examples: [{ name: 'commande payée' }] });
  });

  it('counts the examples left out, and says the next pass reads a mock not known yet', () => {
    expect(viewOf({ leftOut: 1 }).leftOut).toBe('examples.leftOut.one');
    expect(viewOf({ leftOut: 10 }).leftOut).toBe('examples.leftOut.many 10');
    expect(mockView(label, { mock: null, microcksUrl: 'https://m' })).toEqual({ examples: [], leftOut: null, standing: 'mock.awaited', targets: [], microcksUrl: 'https://m', known: false });
  });
});

describe('examplesOf', () => {
  it('keeps the examples of the message and those nobody places, all of them without message', () => {
    const view = viewOf({ examples: [example, { ...example, name: 'b', message: 1 }, { ...example, name: 'c', message: null }] });
    expect(examplesOf(view, '1').map(one => one.name)).toEqual(['b', 'c']);
    expect(examplesOf(view, null)).toHaveLength(3);
    expect(examplesOf(null, '1')).toEqual([]);
  });
});
