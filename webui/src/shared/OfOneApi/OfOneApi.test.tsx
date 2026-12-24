import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { ChangeButton, ReadOnlyReason } from '../ChangeButton/ChangeButton';
import { GivenApis, OfOneApi } from './OfOneApi';

afterEach(cleanup);
const disabledFor = (reason: string | null, given: string[], api: string | null) => {
  render(
    <ReadOnlyReason value={reason}>
      <GivenApis value={given}><OfOneApi api={api}><ChangeButton>Approve</ChangeButton></OfOneApi></GivenApis>
    </ReadOnlyReason>
  );
  return screen.getByRole<HTMLButtonElement>('button', { name: 'Approve' }).disabled;
};

describe('the actions about one API', () => {
  it.each([
    ['a contributor, on any API', null, [], 'acme-refunds', false],
    ['a reader, on an API they were given', 'why', ['acme-payments'], 'acme-payments', false],
    ['a reader, on another API', 'why', ['acme-payments'], 'acme-refunds', true],
    ['a reader given an API, on a contract file', 'why', ['acme-payments'], null, false],
    ['a reader given none, on a contract file', 'why', [], null, true]
  ])('%s', (_, reason, given, api, disabled) => {
    expect(disabledFor(reason, given, api)).toBe(disabled);
  });
});
