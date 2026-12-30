import { cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { FieldTable } from './FieldTable';

afterEach(cleanup);

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');

describe('FieldTable', () => {
  it('shows each field with its type and its rules, then what the contract says of it', () => {
    render(<FieldTable label={label} name="Contenu" rows={[
      { name: 'id', type: 'chaîne', rule: 'requis', meaning: { deprecated: null, description: null, values: [] } },
      { name: 'old', type: 'entier', rule: 'facultatif', meaning: { deprecated: 'Abandonné', description: 'Ancien numéro', values: [] } }
    ]} />);
    const rows = within(screen.getByRole('table', { name: 'Contenu' })).getAllByRole('row').map(row => row.textContent);
    expect(rows).toEqual(['ui.operations.fieldui.operations.typeui.operations.rule', 'idchaînerequis', 'old Abandonnéentierfacultatif', 'Ancien numéro']);
  });
});
