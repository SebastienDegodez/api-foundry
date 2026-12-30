import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { ApiQualityTab } from './ApiQualityTab';

afterEach(cleanup);

const label = (key: string) => `[${key}]`;

describe('ApiQualityTab', () => {
  it('shows the dated audit, its detail left to the owner team, and the divergences of each operation', () => {
    const vm = { label, quality: { audit: 'audité le 2026-12-09', divergences: '1 écart cassant', observed: true,
      operations: [{ key: 'POST /refunds', operation: 'refunds.create', verb: 'POST', path: '/refunds', breaking: '1', nonBreaking: '0', accepted: '0' }] } } as unknown as OperationPageViewModel;
    render(<ApiQualityTab vm={vm} />);
    expect(screen.getByRole('region', { name: '[ui.api.quality.audit]' }).textContent).toContain('[ui.api.quality.auditPrivate]');
    expect(screen.getByRole('rowheader', { name: 'POST /refunds' })).toBeTruthy();
  });

  it('shows the points of the contract before the audit', () => {
    const vm = { label, quality: { audit: 'audité le 2026-12-09', divergences: 'aucun écart', observed: false, operations: [] } } as unknown as OperationPageViewModel;
    render(<ApiQualityTab vm={vm} scorePanel={<section aria-label="points" />} />);
    expect(screen.getAllByRole('region').map(zone => zone.getAttribute('aria-label') ?? zone.getAttribute('aria-labelledby')))
      .toEqual(['points', 'quality-audit', 'quality-divergences']);
  });

  it('shows a dash for an API Foundry neither audits nor confronts, and no detail left to its owner team', () => {
    render(<ApiQualityTab vm={{ label, quality: { audit: null, divergences: null, observed: false, operations: [] } } as unknown as OperationPageViewModel} />);
    expect(screen.getByRole('region', { name: '[ui.api.quality.audit]' }).textContent).toBe('[ui.api.quality.audit]–');
    expect(screen.getByRole('region', { name: '[ui.api.quality.divergences]' }).textContent).toBe('[ui.api.quality.divergences]–');
  });

  it('shows nothing before Foundry answers', () => {
    const { container } = render(<ApiQualityTab vm={{ label, quality: null } as unknown as OperationPageViewModel} />);
    expect(container.textContent).toBe('');
  });
});
