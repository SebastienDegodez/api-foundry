import { describe, expect, it } from 'vitest';
import { initialsOf, nameOf } from './person';

// A token as the provider signs it: header, claims and signature, each in base64url.
const tokenWith = (claims: Record<string, unknown>) =>
  ['{"alg":"RS256"}', JSON.stringify(claims)].map(part => Buffer.from(part, 'utf8').toString('base64url')).join('.') + '.signature';

describe('the person signed in, as the shell shows them', () => {
  it('is named by the name the access token carries', () => {
    expect(nameOf(tokenWith({ name: 'Karim Alaoui', preferred_username: 'karim' }))).toBe('Karim Alaoui');
  });

  it('is named by their given and family names, else their user name, when the token carries no name', () => {
    expect(nameOf(tokenWith({ given_name: 'Karim', family_name: 'Alaoui', preferred_username: 'karim' }))).toBe('Karim Alaoui');
    expect(nameOf(tokenWith({ preferred_username: 'karim' }))).toBe('karim');
  });

  it('reads the accents of a name', () => {
    expect(nameOf(tokenWith({ name: 'Élise Noël' }))).toBe('Élise Noël');
  });

  it('is unknown without a token, with a token that is no JWT, or a token naming nobody', () => {
    expect(nameOf(null)).toBeNull();
    expect(nameOf('opaque-token')).toBeNull();
    expect(nameOf('a.%%%.c')).toBeNull();
    expect(nameOf(tokenWith({ name: '  ', sub: '42' }))).toBeNull();
  });

  it('shows the initials of their first and last names, else the first two letters of their one name', () => {
    expect(initialsOf('Karim Alaoui')).toBe('KA');
    expect(initialsOf('Jean Paul de la Tour')).toBe('JT');
    expect(initialsOf('  élise   noël ')).toBe('ÉN');
    expect(initialsOf('karim')).toBe('KA');
    expect(initialsOf('k')).toBe('K');
  });
});
