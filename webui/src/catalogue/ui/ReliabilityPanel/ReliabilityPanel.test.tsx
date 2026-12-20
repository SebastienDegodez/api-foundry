import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { ReliabilityPanel } from './ReliabilityPanel';

afterEach(cleanup);

describe('ReliabilityPanel', () => {
  it('writes each count after what it counts, under its title', () => {
    render(<ReliabilityPanel title="Fiabilité du catalogue" lines={[
      { key: 'trafficConfronted', label: 'Contrats confrontés au trafic', value: '21 / 24' },
      { key: 'owned', label: 'API avec propriétaire', value: '19 / 24' }]} />);
    expect(screen.getByRole('heading', { name: 'Fiabilité du catalogue' })).toBeTruthy();
    expect(screen.getAllByRole('term').map(term => term.textContent)).toEqual(['Contrats confrontés au trafic', 'API avec propriétaire']);
    expect(screen.getAllByRole('definition').map(count => count.textContent)).toEqual(['21 / 24', '19 / 24']);
  });

  it('writes nothing before the first pass', () => {
    const { container } = render(<ReliabilityPanel title="Fiabilité du catalogue" lines={null} />);
    expect(container.innerHTML).toBe('');
  });
});
