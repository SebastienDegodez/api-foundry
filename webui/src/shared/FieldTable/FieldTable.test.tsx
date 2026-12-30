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

  it('starts with the number of each field when the table is numbered', () => {
    const meaning = { deprecated: null, description: 'Le paiement', values: [] };
    render(<FieldTable label={label} name="Contenu" numbered rows={[{ number: 7, name: 'id', type: 'string', rule: 'une valeur', meaning }]} />);
    const table = within(screen.getByRole('table', { name: 'Contenu' }));
    expect(table.getAllByRole('row').map(row => row.textContent)).toEqual(['ui.grpc.numberui.operations.fieldui.operations.typeui.operations.rule', '7idstringune valeur', 'Le paiement']);
    expect((table.getByRole('cell', { name: 'Le paiement' }) as HTMLTableCellElement).colSpan).toBe(4);
  });
});
