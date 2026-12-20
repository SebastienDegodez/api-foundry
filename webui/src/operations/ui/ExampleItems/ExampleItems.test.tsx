import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { ExampleItems } from './ExampleItems';

afterEach(cleanup);

describe('ExampleItems', () => {
  it('writes each example with its badge once verified, its facts and the day it was replayed', () => {
    render(<ul><ExampleItems lines={[
      { key: 'refund-25-eur', name: 'refund-25-eur', kind: 'nominal', technique: 'technique : Nominal', provenance: 'provenance : dictionnaire',
        standing: 'vérifié', by: 'relu par Inès le 2026-12-02', verified: true, badge: '✓ Rejoué dans Microcks', replayed: 'le 2026-12-08', tab: 'refund-25-eur', exchange: null },
      { key: 'refund-too-high', name: 'refund-too-high', kind: 'erreur 422', technique: 'technique : Erreurs déclarées',
        provenance: 'provenance : technique', standing: 'relu et livré', by: 'relu par Inès le 2026-12-02', verified: false, badge: null, replayed: null, tab: 'refund-too-high · 422', exchange: null }
    ]} /></ul>);
    expect(screen.getAllByRole('listitem').map(item => item.textContent)).toEqual([
      'refund-25-eur✓ Rejoué dans Microcksnominaltechnique : Nominalprovenance : dictionnairevérifiéle 2026-12-08relu par Inès le 2026-12-02',
      'refund-too-higherreur 422technique : Erreurs déclaréesprovenance : techniquerelu et livrérelu par Inès le 2026-12-02'
    ]);
  });
});
