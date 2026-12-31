import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ConsumerNoticesZone } from '../useOverviewViewModel';
import { ConsumerNotices } from './ConsumerNotices';

const label = (key: string) => `[${key}]`;
const line = 'acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, appelée par checkout-service, est touchée · 2026-12-09 11:05';
const zone = (overrides: Partial<ConsumerNoticesZone> = {}): ConsumerNoticesZone => ({
  intro: 'Les versions proposées, avant leur fusion', rows: [], unavailable: null, ...overrides
});

afterEach(cleanup);

describe('ConsumerNotices', () => {
  it('writes each notice on its line, with the way to the « Changements » page of its API (AC-02)', () => {
    const run = vi.fn();
    const { container, getByRole } = render(<ConsumerNotices zone={zone({ rows: [{ key: '0', text: line, changes: { text: 'Voir les changements', run } }] })} label={label} />);
    expect(container.querySelector('h3#consumer-notices-title')?.textContent).toBe('[ui.overview.consumerNotices]');
    expect([...container.querySelectorAll('#consumer-notices .notice')].map(notice => notice.textContent)).toEqual([line]);
    fireEvent.click(getByRole('button', { name: 'Voir les changements' }));
    expect(run).toHaveBeenCalledOnce();
    expect(container.querySelector('.empty')).toBeNull();
  });

  it('writes a notice without a way when the page cannot open the « Changements » page', () => {
    const { container } = render(<ConsumerNotices zone={zone({ rows: [{ key: '0', text: line, changes: null }] })} label={label} />);
    expect(container.querySelector('#consumer-notices button')).toBeNull();
  });

  it('says that no proposed version breaks what the services of the team call, without a list', () => {
    const { container } = render(<ConsumerNotices zone={zone({ unavailable: 'Pas lus cette fois' })} label={label} />);
    expect(container.querySelector('#consumer-notices')).toBeNull();
    expect(container.querySelector('.empty')?.textContent).toBe('Pas lus cette fois');
  });
});
