// Bindings of disabled-techniques.feature (S3_), and what the Review screen writes for S1_ of
// tests/Foundry.UnitTest/DisabledTechniques/disabled-techniques.feature. Each screen is read with the French words Foundry
// serves, over the in-process double of its gateways.
import { act, cleanup, render, screen, waitFor } from '@testing-library/react';
import { resolve } from 'node:path';
import { afterEach, describe, expect, it } from 'vitest';

import { GenerateScreen } from '../../generate/ui/GenerateScreen';
import { ReviewScreen } from '../../review/ui/ReviewScreen';
import { aProposal, anItem, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { messageFile } from '../../testing/messageFile';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = false;

const labels = messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const nothing = () => {};

afterEach(cleanup);

// Opens « Générer » for a team space whose « boundary.values » algorithm is in the state given, its answers applied.
const openGenerate = async (boundaryValues: 'ON' | 'OFF') => {
  const api = fakeFoundryApi({
    algorithms: async () => ({
      algorithms: [
        { algorithm: 'equivalence.partitions', version: 1, state: 'ON' },
        { algorithm: 'boundary.values', version: 1, state: boundaryValues },
        { algorithm: 'state.transitions', version: 1, state: 'ON' }
      ],
      ignored: []
    })
  });
  await act(async () => {
    render(<GenerateScreen api={api} labels={labels} settings={null} onGenerated={nothing} onRefusal={nothing} />);
  });
};

describe('Techniques désactivées par l’équipe', () => {
  // S1_Inès lit dans la proposition que « valeurs limites » n'a pas tourné
  it('S1_should say by its name that the technique did not run because the team switched it off', async () => {
    const api = fakeFoundryApi({
      proposal: async proposalId => aProposal({
        proposalId, items: [anItem()], pendingCount: 1, notes: [{ reason: 'DisabledTechnique', parameters: ['boundary-values'] }]
      })
    });

    render(
      <ReviewScreen api={api} labels={labels} language="fr" settings={{ teamSpace: 'payments-team', seed: '4211' }}
        proposalId="p1" regeneration={null} onRegenerated={nothing} onOpened={nothing} onUnavailable={nothing}
        onChanged={nothing} onRefusal={nothing} onPreview={nothing} repositories={[]} repositoriesRefused={null} />
    );

    await waitFor(() => {
      const written = screen.queryAllByRole('listitem').map(item => item.textContent).join('\n');
      expect(written).toMatch(/valeurs limites.*n'a pas tourné.*l'équipe l'a désactivée/i);
    });
  });

  // S3_Inès voit à l'ouverture de « Générer » si son équipe a désactivé « Valeurs limites »
  it('S3_should show boundary values unchecked, not selectable and switched off by the team for payments-team', async () => {
    await openGenerate('OFF');

    await waitFor(() => {
      const switchedOff = /désactivée par votre équipe/;
      const box = screen.queryByRole('checkbox', { name: /Valeurs limites.*désactivée par votre équipe/ })
        ?? screen.queryByRole('checkbox', { name: /Valeurs limites/, description: switchedOff });
      expect(box, 'Valeurs limites porte « désactivée par votre équipe »').not.toBeNull();
      expect([(box as HTMLInputElement).checked, (box as HTMLInputElement).disabled]).toEqual([false, true]);
    });
  });

  // S3_Inès voit à l'ouverture de « Générer » si son équipe a désactivé « Valeurs limites »
  it('S3_should keep boundary values selectable and mark no technique for orders-team', async () => {
    await openGenerate('ON');

    const box = screen.getByRole('checkbox', { name: /Valeurs limites/ });
    expect((box as HTMLInputElement).disabled).toBe(false);
    expect(screen.queryByText(/désactivée par votre équipe/)).toBeNull();
    expect(screen.queryByRole('checkbox', { name: /désactivée par votre équipe/ })).toBeNull();
  });
});
