import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { MockView } from '../../application/channelMocks';
import type { ChannelView } from '../../application/channels';
import { MockListening } from './MockListening';

afterEach(cleanup);

const label = (key: string) => key.replace('ui.channels.', '');
const mock: MockView = {
  examples: [], leftOut: null, standing: 'toutes les 3 secondes', destinationsLeftOut: null, microcksUrl: null, known: true,
  targets: [{ key: 'KAFKA', protocol: 'Kafka', notes: [], all: 'tout', lines: [{ key: 'b', term: 'Broker', value: 'kafka.test:9092' }, { key: 't', term: 'Topic', value: 'orders' }] }]
};
const show = (view: MockView | null, change: { microcksUrl?: string; copied?: boolean } = {}, copy = vi.fn()) =>
  render(<MockListening vm={{ label, channel: { mock: view } as ChannelView, microcksUrl: null, copied: false, copy, ...change }} />);

describe('MockListening', () => {
  it('gives each value to copy under its term, then all of them', () => {
    const copy = vi.fn();
    show(mock, {}, copy);
    const target = screen.getByRole('region', { name: 'Kafka' });
    fireEvent.click(within(within(target).getByRole('group', { name: 'Broker' })).getByRole('button', { name: 'ui.operations.copy' }));
    fireEvent.click(within(within(target).getByRole('group', { name: 'Topic' })).getByRole('button', { name: 'ui.operations.copy' }));
    fireEvent.click(within(target).getByRole('button', { name: 'mock.copyAll' }));
    expect(copy.mock.calls).toEqual([['kafka.test:9092'], ['orders'], ['tout']]);
    expect(screen.queryByRole('link')).toBeNull();
  });

  it('says why Microcks does not send the messages, with nothing to copy, and still leads to Microcks', () => {
    show({ ...mock, standing: 'pas envoyés', targets: [] }, { microcksUrl: 'https://microcks.test/#/services/a' });
    expect(screen.getByRole('region', { name: 'mock' }).textContent).toContain('pas envoyés');
    expect(screen.queryByRole('button')).toBeNull();
    expect(screen.queryByRole('status')).toBeNull();
    const link = screen.getByRole('link', { name: 'ui.operations.openInMicrocks' });
    expect(link.getAttribute('href')).toBe('https://microcks.test/#/services/a');
    expect(link.getAttribute('rel')).toBe('noopener noreferrer');
  });

  it('announces a copy in a status that is there, empty, before it', () => {
    const vm = { label, channel: { mock } as ChannelView, microcksUrl: null, copied: false, copy: vi.fn() };
    const { rerender } = render(<MockListening vm={vm} />);
    const status = screen.getByRole('status');
    expect(status.textContent).toBe('');
    rerender(<MockListening vm={{ ...vm, copied: true }} />);
    expect(screen.getByRole('status')).toBe(status);
    expect(status.textContent).toBe('mock.copied');
  });

  it('says the address of the broker is not known, and that a value is copied', () => {
    show({ ...mock, targets: mock.targets.map(target => ({ ...target, notes: ['envoi non dit', 'broker inconnu'] })) }, { copied: true });
    expect(screen.getByText('envoi non dit')).toBeTruthy();
    expect(screen.getByText('broker inconnu')).toBeTruthy();
    expect(screen.getByRole('status').textContent).toBe('mock.copied');
  });

  it('says how many destinations are not shown', () => {
    show({ ...mock, destinationsLeftOut: '20 autres' });
    expect(screen.getByText('20 autres')).toBeTruthy();
  });

  it('shows nothing without mock', () => {
    expect(show(null).container.textContent).toBe('');
  });
});
