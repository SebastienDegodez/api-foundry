import { describe, expect, it } from 'vitest';
import { initialsOf } from './initials';

describe('the person signed in, as the shell shows them', () => {
  it('shows the initials of their first and last names, else the first two letters of their one name', () => {
    expect(initialsOf('Karim Alaoui')).toBe('KA');
    expect(initialsOf('Jean Paul de la Tour')).toBe('JT');
    expect(initialsOf('  élise   noël ')).toBe('ÉN');
    expect(initialsOf('karim')).toBe('KA');
    expect(initialsOf('k')).toBe('K');
  });
});
