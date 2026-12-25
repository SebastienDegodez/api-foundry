import { describe, expect, it } from 'vitest';
import type { PersonalToken } from '../kernel/foundry';
import { isNotTheirs, issuedTokenRows, ownTokenRows } from './personalTokens';

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const token = (changes: Partial<PersonalToken> = {}): PersonalToken =>
  ({ id: 't1', name: 'poste de Karim', space: 'checkout', permission: 'reading', expiresOn: '2027-02-11', expired: false, asleep: false, lastUsedAt: null, lastUseUnknown: false, revoked: null, ...changes });
const own = (changes: Partial<PersonalToken>) => ownTokenRows(label, [token(changes)], space => space.toUpperCase())[0];

describe('the personal tokens as the pages write them', () => {
  it('writes the space by its name, what the token allows, its last day and its revocation to come', () => {
    expect(own({})).toEqual({
      id: 't1', name: 'poste de Karim', person: '', space: 'CHECKOUT', permission: 'ui.tokens.permission.reading', lastDay: '2027-02-11',
      lastUse: 'ui.tokens.lastUse.none', revoked: null, revoke: 'ui.tokens.revoke.title poste de Karim CHECKOUT'
    });
  });

  it('writes the day and the time of the last use', () => {
    expect(own({ lastUsedAt: '2027-01-14T10:15:00Z' })?.lastUse).toMatch(/^ui\.tokens\.lastUse\.at 2027-01-1\d \d\d:15$/);
  });

  it('says beside its last day that a token sleeps, and lets it be revoked', () => {
    expect(own({ asleep: true })).toMatchObject({ lastDay: 'ui.tokens.asleep 2027-02-11', revoke: 'ui.tokens.revoke.title poste de Karim CHECKOUT' });
    expect(own({ expired: true })).toMatchObject({ lastDay: 'ui.tokens.expired 2027-02-11', revoke: null });
  });

  it('says that a last use Foundry cannot read is unknown, not that there is none', () => {
    expect(own({ lastUseUnknown: true })?.lastUse).toBe('ui.tokens.lastUse.unknown');
  });

  it('tells two tokens of the same name apart by their space, then by their last day, whatever is over', () => {
    const rows = ownTokenRows(label, [
      token(), token({ id: 't2', expiresOn: '2027-03-01' }), token({ id: 't3', space: 'paiements' }), token({ id: 't4', space: 'paiements', expired: true })
    ], space => space);
    expect(rows.map(({ revoke }) => revoke)).toEqual([
      'ui.tokens.revoke.titleUntil ui.tokens.revoke.title poste de Karim checkout 2027-02-11',
      'ui.tokens.revoke.titleUntil ui.tokens.revoke.title poste de Karim checkout 2027-03-01',
      'ui.tokens.revoke.title poste de Karim paiements',
      null
    ]);
  });

  it('offers no revocation of a token that is over or already revoked, and names who revoked it', () => {
    expect(own({ expired: true })).toMatchObject({ lastDay: 'ui.tokens.expired 2027-02-11', revoked: null, revoke: null });
    expect(own({ revoked: { person: 'Nadia', at: '2027-01-15T12:00:00Z' } })).toMatchObject({ revoked: expect.stringMatching(/^ui\.tokens\.revokedBy Nadia 2027-01-1\d$/), revoke: null });
  });

  it('names whose each token is to an administrator', () => {
    expect(issuedTokenRows(label, { tokens: [{ person: 'karim', token: token() }] })[0])
      .toMatchObject({ person: 'karim', space: 'checkout', revoke: 'ui.tokens.revoke.titleOf poste de Karim karim checkout' });
  });

  it('leaves a zone out for who may not read it, not for a storage that cannot be read', () => {
    expect(['NotAnAdministrator', 'PersonalTokensUnreadable', undefined].map(isNotTheirs)).toEqual([true, false, false]);
  });
});
