import { describe, expect, it, vi } from 'vitest';
import { cutCode, declareRecette, decisionLine, readApiRecette, secretVariable, withdrawRecette } from './recette';

const labels = { 'ui.recette.decision': '{0} · {1} · {2} → {3}', 'ui.recette.none.short': 'aucune' };
const address = 'https://recette.acme-payments.example/v2';

describe('the recette address of an API', () => {
  it('reads it, and sends the declaration and the withdrawal of the owner team through the gateway', async () => {
    const none = { address: null, team: 'payments-team', missingRightIn: null, lapsed: null, decisions: [] };
    const gateway = { apiRecette: vi.fn(async () => none), declareRecette: vi.fn(async () => ({ ...none, address })), withdrawRecette: vi.fn(async () => none) };

    expect(await readApiRecette(gateway, 'acme-payments')).toBe(none);
    expect((await declareRecette(gateway, 'acme-payments', ` ${address}\n`)).address).toBe(address);
    expect(gateway.declareRecette).toHaveBeenCalledWith('acme-payments', address);
    expect(await withdrawRecette(gateway, 'acme-payments')).toBe(none);
    expect(gateway.withdrawRecette).toHaveBeenCalledWith('acme-payments');
  });

  it('names the variable of the secret as the command line does', () => {
    expect(secretVariable('acme-payments')).toBe('FOUNDRY_RECETTE_SECRET_ACME_PAYMENTS');
    expect(secretVariable('Acme Billing.v2é')).toBe('FOUNDRY_RECETTE_SECRET_ACME_BILLING_V2_');
  });

  it('cuts the option and the variable out of a sentence, and leaves any other sentence whole', () => {
    expect(cutCode('appels faits avec --target recette.', 'X_SECRET')).toEqual([{ text: 'appels faits avec ' }, { text: '--target recette', kind: 'option' }, { text: '.' }]);
    expect(cutCode('X_SECRET ; --target recette', 'X_SECRET')).toEqual([{ text: 'X_SECRET', kind: 'variable' }, { text: ' ; ' }, { text: '--target recette', kind: 'option' }]);
    expect(cutCode('rien', 'X_SECRET')).toEqual([{ text: 'rien' }]);
  });

  it('writes a decision with its day in UTC, « aucune » for no address', () => {
    const decision = { person: 'Inès', team: 'payments-team', at: '2026-12-20T23:30:00Z' };
    expect(decisionLine(labels, { ...decision, from: null, to: address })).toBe(`Inès · 2026-12-20 · aucune → ${address}`);
    expect(decisionLine(labels, { ...decision, from: address, to: null })).toBe(`Inès · 2026-12-20 · ${address} → aucune`);
  });
});
