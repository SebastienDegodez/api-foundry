import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { MigrationGuideItem, MigrationGuidesViewModel } from '../useMigrationGuidesViewModel/useMigrationGuidesViewModel';
import { MigrationGuidesView } from './MigrationGuidesView';

const guide = (overrides: Partial<MigrationGuideItem> = {}): MigrationGuideItem => ({
  id: '3f9c',
  operation: 'refunds.create',
  path: 'POST /payments/{paymentId}/refunds',
  versions: 'v2.4.1 → v3.0.0',
  change: 'body.reason devient requis',
  verdict: 'cassant',
  origin: 'proposé par Foundry, rédigé sans IA',
  example: 'tiré de l\'exemple vérifié « remboursement partiel »',
  before: { title: 'Avant (v2.4.1)', code: 'await before;' },
  after: { title: 'Après (v3.0.0)', code: 'await after;' },
  removed: null,
  state: 'proposed',
  proposedExplanation: 'adaptez',
  explanation: null,
  reviewed: null,
  publication: null,
  draft: 'adaptez',
  canAccept: true,
  busy: false,
  ...overrides
});

const viewModel = (overrides: Partial<MigrationGuidesViewModel> = {}): MigrationGuidesViewModel => ({
  label: key => `[${key}]`,
  shown: true,
  title: 'Guides de migration à relire',
  intro: 'Rien n\'est publié sans l\'accord de payments-team.',
  guides: [guide()],
  edit: vi.fn(),
  accept: vi.fn(),
  reject: vi.fn(),
  ...overrides
});

afterEach(cleanup);

describe('MigrationGuidesView', () => {
  it('writes a guide: its operation, its change and verdict, its origin, its example and its calls before and after', () => {
    const { container } = render(<MigrationGuidesView viewModel={viewModel()} />);
    expect(container.querySelector('section#migration-guides h2')?.textContent).toBe('Guides de migration à relire');
    const article = container.querySelector('article.guide');
    expect(article?.querySelector('h3')?.textContent).toBe('refunds.createPOST /payments/{paymentId}/refunds');
    expect(article?.querySelector('.change')?.textContent).toBe('body.reason devient requis cassant');
    expect(article?.querySelector('.origin')?.textContent).toBe('proposé par Foundry, rédigé sans IA');
    expect([...(article?.querySelectorAll('figure') ?? [])].map(figure => figure.textContent))
      .toEqual(['Avant (v2.4.1)await before;', 'Après (v3.0.0)await after;']);
  });

  it('lets the owner team correct the explanation, accept or reject the guide', () => {
    const vm = viewModel();
    const { getByLabelText, getByText } = render(<MigrationGuidesView viewModel={vm} />);
    fireEvent.change(getByLabelText('[ui.migrationGuides.explanation]'), { target: { value: 'corrigée' } });
    fireEvent.click(getByText('[ui.migrationGuides.accept]'));
    fireEvent.click(getByText('[ui.migrationGuides.reject]'));
    expect([vm.edit, vm.accept, vm.reject].map(spy => (spy as ReturnType<typeof vi.fn>).mock.calls)).toEqual([[['3f9c', 'corrigée']], [['3f9c']], [['3f9c']]]);
  });

  it('cannot accept a guide without an explanation', () => {
    const { getByText } = render(<MigrationGuidesView viewModel={viewModel({ guides: [guide({ canAccept: false })] })} />);
    expect((getByText('[ui.migrationGuides.accept]') as HTMLButtonElement).disabled).toBe(true);
  });

  it('writes a guide reviewed: the explanation accepted and who reviewed it, or that it is not published, and no decision', () => {
    const { container } = render(<MigrationGuidesView viewModel={viewModel({ guides: [
      guide({ id: 'a', state: 'accepted', draft: null, explanation: '« reason » est obligatoire.', reviewed: 'relu par payments-team le 2026-12-10', publication: 'publié' }),
      guide({ id: 'r', state: 'rejected', draft: null, before: null, after: null, example: 'aucun exemple vérifié pour illustrer ce changement',
        reviewed: 'rejeté par payments-team le 2026-12-10', publication: 'guide de migration non publié' })] })} />);
    const [accepted, rejected] = [...container.querySelectorAll('article.guide')];
    expect([accepted?.querySelector('.explanation')?.textContent, accepted?.querySelector('.review')?.textContent])
      .toEqual(['« reason » est obligatoire.', 'relu par payments-team le 2026-12-10 · publié']);
    expect([rejected?.querySelector('figure'), rejected?.querySelector('.review.rejected')?.textContent])
      .toEqual([null, 'rejeté par payments-team le 2026-12-10 · guide de migration non publié']);
    expect(container.querySelector('textarea')).toBeNull();
  });

  it('writes the call before alone for an operation removed, and nothing at all when it is not shown', () => {
    const { container } = render(<MigrationGuidesView viewModel={viewModel({ guides: [guide({ after: null, removed: 'cette opération n\'existe plus dans v3.0.0' })] })} />);
    expect([container.querySelectorAll('figure').length, container.querySelector('.removed')?.textContent]).toEqual([1, 'cette opération n\'existe plus dans v3.0.0']);
    cleanup();
    expect(render(<MigrationGuidesView viewModel={viewModel({ shown: false })} />).container.innerHTML).toBe('');
  });
});
