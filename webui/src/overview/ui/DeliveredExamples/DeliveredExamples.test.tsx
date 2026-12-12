import { render, screen, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { DeliveredExamples } from './DeliveredExamples';

const label = (key: string) => `[${key}]`;
const merged = {
  key: 'https://github.com/paiements/acme-payments/pull/482 POST /refunds remboursement-partiel-25-eur',
  entry: 'acme-payments · 2.3.0 · POST /refunds · remboursement-partiel-25-eur · valeurs limites · provenance : trafic de recette · relu par Claire · 2026-12-10',
  pullRequest: { text: 'PR 482', href: 'https://github.com/paiements/acme-payments/pull/482' },
  state: 'fusionnée',
  delivered: 'livré',
  microcks: 'importé dans Microcks · dernier test réussi le 2027-01-06 à 09:12'
};
const closed = {
  ...merged,
  key: 'https://github.com/paiements/acme-payments/pull/488 POST /refunds remboursement-total-devise-jpy',
  entry: 'acme-payments · 2.3.0 · POST /refunds · remboursement-total-devise-jpy · valeurs limites · provenance : — · relu par Inès · 2026-12-10',
  pullRequest: { text: 'PR 488', href: null },
  state: 'fermée sans fusion',
  delivered: null,
  microcks: null
};
const read = { reading: null, stale: null };

describe('DeliveredExamples', () => {
  it('writes each entry with its pull request, its state, what Microcks holds of it and, once merged, the delivered badge', () => {
    render(<DeliveredExamples journal={{ rows: [merged, closed], empty: null, ...read }} label={label} />);
    const zone = screen.getByRole('region', { name: '[ui.overview.deliveredExamples]' });
    const [first, second] = within(zone).getAllByRole('listitem');
    expect(first?.textContent).toBe(`${merged.entry} · PR 482 · fusionnée · importé dans Microcks · dernier test réussi le 2027-01-06 à 09:12 livré`);
    const link = within(first!).getByRole('link', { name: 'PR 482' });
    expect([link.getAttribute('href'), link.getAttribute('rel')]).toEqual(['https://github.com/paiements/acme-payments/pull/482', 'noopener']);
    expect(second?.textContent).toBe(`${closed.entry} · PR 488 · fermée sans fusion`);
    expect(within(second!).queryByRole('link')).toBeNull();
    expect(within(zone).queryByText('[ui.deliveredExamples.empty]')).toBeNull();
    expect(zone.querySelector('.reading')).toBeNull();
  });

  it('writes the day Microcks was last read and, beyond the threshold, « stale » (NFR-03)', () => {
    const { container, rerender } = render(
      <DeliveredExamples journal={{ rows: [merged], empty: null, reading: 'lu dans Microcks le 2027-01-07', stale: 'ancienne' }} label={label} />
    );
    expect(container.querySelector('.reading')?.textContent).toBe('lu dans Microcks le 2027-01-07 ancienne');
    expect(container.querySelector('.stale')?.textContent).toBe('ancienne');
    rerender(<DeliveredExamples journal={{ rows: [merged], empty: null, reading: 'lu dans Microcks le 2027-01-07', stale: null }} label={label} />);
    expect(container.querySelector('.reading')?.textContent).toBe('lu dans Microcks le 2027-01-07');
    expect(container.querySelector('.stale')).toBeNull();
  });

  it('says so when nothing was delivered', () => {
    const { container } = render(<DeliveredExamples journal={{ rows: [], empty: 'No example delivered yet.', ...read }} label={label} />);
    expect(container.querySelector('#delivered-examples')).toBeNull();
    expect(screen.getByText('No example delivered yet.')).toBeTruthy();
  });
});
