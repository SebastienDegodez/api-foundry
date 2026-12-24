import { describe, expect, it, vi } from 'vitest';
import type { VisibilityDecision } from '../../shared/kernel/foundry';
import { chooseVisibility, decisionLine, helpLines, levelLabel, readApiVisibility } from './visibility';

const labels = {
  'ui.visibility.public': 'Publique',
  'ui.visibility.internal': 'Interne',
  'ui.visibility.private': 'Privée',
  'ui.visibility.help.public': 'Publique : tout le monde',
  'ui.visibility.help.internal': 'Interne : toute personne connectée',
  'ui.visibility.help.private': 'Privée : la seule équipe propriétaire',
  'ui.visibility.decision': '{0} · {1} · visibilité : {2} → {3}'
};

const decision = (overrides: Partial<VisibilityDecision> = {}): VisibilityDecision =>
  ({ person: 'Inès', team: 'payments-team', at: '2026-12-20T09:00:00Z', from: 'internal', to: 'public', ...overrides });

describe('the visibility of an API', () => {
  it('reads it and sends the choice of the owner team through the gateway', async () => {
    const gateway = {
      apiVisibility: vi.fn(async () => ({ visibility: 'internal' as const, team: 'payments-team', missingRightIn: null, decisions: [] })),
      chooseVisibility: vi.fn(async () => ({ visibility: 'private' as const, team: 'payments-team', missingRightIn: null, decisions: [decision({ to: 'private' })] }))
    };

    expect((await readApiVisibility(gateway, 'acme-payments')).visibility).toBe('internal');
    expect((await chooseVisibility(gateway, 'acme-payments', 'private')).visibility).toBe('private');
    expect(gateway.chooseVisibility).toHaveBeenCalledWith('acme-payments', 'private');
  });

  it('names each level', () => {
    expect(levelLabel(labels, 'public')).toBe('Publique');
    expect(levelLabel(labels, 'internal')).toBe('Interne');
    expect(levelLabel(labels, 'private')).toBe('Privée');
  });

  it('explains the three levels, from the widest to the narrowest', () => {
    expect(helpLines(labels)).toEqual([
      { level: 'public', text: 'Publique : tout le monde' },
      { level: 'internal', text: 'Interne : toute personne connectée' },
      { level: 'private', text: 'Privée : la seule équipe propriétaire' }
    ]);
  });

  it('writes a decision of the journal with its day in UTC and the levels in lower case', () => {
    expect(decisionLine(labels, decision({ at: '2026-12-22T23:30:00Z', from: 'public', to: 'internal' })))
      .toBe('Inès · 2026-12-22 · visibilité : publique → interne');
  });
});
