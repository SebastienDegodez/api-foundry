import { cleanup, render } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { FieldName } from '../FieldName/FieldName';
import { FieldMeaning } from './FieldMeaning';

const table = (meaning: Parameters<typeof FieldMeaning>[0]['meaning']) => render(
  <table><tbody>
    <tr><th scope="row"><FieldName name="currency" deprecated={meaning.deprecated} /></th><td>string</td><td>required</td></tr>
    <FieldMeaning label={key => key} meaning={meaning} columns={3} />
  </tbody></table>
);

describe('what the contract says of a field', () => {
  afterEach(cleanup);

  it('is read under the field, on the width of the table, « Deprecated » beside its name', () => {
    const { getByRole, getAllByRole } = table({ deprecated: 'Deprecated', description: 'The currency', values: ['Default: EUR', 'Example: USD'] });
    expect(getByRole('rowheader').textContent).toBe('currency Deprecated');
    const said = getAllByRole('cell')[2] as HTMLTableCellElement;
    expect([said.colSpan, said.textContent]).toEqual([3, 'The currencyDefault: EURExample: USD']);
  });

  it('adds no line under a field the contract says nothing of', () => {
    const { getAllByRole } = table({ deprecated: null, description: null, values: [] });
    expect(getAllByRole('row')).toHaveLength(1);
    expect(getAllByRole('rowheader')[0]?.textContent).toBe('currency');
  });
});
