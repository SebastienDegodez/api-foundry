import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ChoiceChips } from './ChoiceChips';

afterEach(cleanup);

describe('ChoiceChips', () => {
  it('names each choice, checks the one chosen and tells another one by its key', () => {
    const choose = vi.fn();
    render(<ChoiceChips group="type" legend="Type à lire" choices={[{ key: '0', name: 'Film' }, { key: '1', name: 'Director' }]} chosen="0" choose={choose} />);
    expect(screen.getByRole('group', { name: 'Type à lire' })).toBeTruthy();
    expect(screen.getAllByRole('radio').map(radio => (radio as HTMLInputElement).checked)).toEqual([true, false]);
    fireEvent.click(screen.getByRole('radio', { name: 'Director' }));
    expect(choose).toHaveBeenCalledWith('1');
  });
});
