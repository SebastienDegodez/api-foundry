import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ExampleView, MockView } from '../../application/channelMocks';
import type { ChannelView, MessageView } from '../../application/channels';
import { MessageExamples } from './MessageExamples';

afterEach(cleanup);

const label = (key: string) => key.replace('ui.channels.', '');
const example = (change: Partial<ExampleView> = {}): ExampleView => ({
  key: '0', name: 'commande payée', message: '0', reviewed: false, standing: 'pas relu', origin: 'du contrat', headers: [], content: '{}', microcksUrl: null, ...change
});
const show = (examples: ExampleView[], messages: number, leftOut: string | null = null, chooseExample = vi.fn()) => {
  const mock: MockView = { examples, leftOut, standing: '', targets: [], destinationsLeftOut: null, microcksUrl: null, known: true };
  const message = { key: '0' } as MessageView;
  const channel = { messages: Array.from({ length: messages }, () => message), mock } as ChannelView;
  render(<MessageExamples vm={{ label, channel, message, examples, example: examples[0] ?? null, chooseExample }} />);
};

describe('MessageExamples', () => {
  it('shows the example, whether it is reviewed, where it comes from, its headers and its content', () => {
    show([example({ reviewed: true, standing: 'relu', headers: [{ name: 'trace', value: 'c-1' }], content: '{"id":1}' })], 1);
    const card = screen.getByRole('region', { name: 'examples' });
    expect(card.textContent).toContain('commande payéereludu contrat');
    expect(within(card).getByRole('term').textContent).toBe('trace');
    expect(within(card).getByRole('definition').textContent).toBe('c-1');
    expect(within(card).getByRole('figure', { name: 'examples.payload' }).textContent).toContain('{"id":1}');
    expect(screen.queryByRole('radio')).toBeNull();
  });

  it('gives the choice between several examples', () => {
    const chooseExample = vi.fn();
    show([example(), example({ key: '1', name: 'commande vide' })], 1, null, chooseExample);
    const choice = screen.getByRole('group', { name: 'examples.choose' });
    expect(within(choice).getByRole<HTMLInputElement>('radio', { name: 'commande payée' }).checked).toBe(true);
    fireEvent.click(within(choice).getByRole('radio', { name: 'commande vide' }));
    expect(chooseExample).toHaveBeenCalledWith('1');
  });

  it('says nobody tells the message of an example, only when the channel has several', () => {
    show([example({ message: null })], 2);
    expect(screen.getByText('examples.unplaced')).toBeTruthy();
    cleanup();
    show([example({ message: null })], 1);
    expect(screen.queryByText('examples.unplaced')).toBeNull();
  });

  it('says there is no example, and how many are not shown', () => {
    show([], 1);
    expect(screen.getByText('examples.none')).toBeTruthy();
    cleanup();
    show([example()], 1, '10 autres');
    expect(screen.getByText('10 autres')).toBeTruthy();
    cleanup();
    show([], 1, '1 autre');
    expect(screen.getByText('1 autre')).toBeTruthy();
    expect(screen.queryByText('examples.none')).toBeNull();
  });
});
