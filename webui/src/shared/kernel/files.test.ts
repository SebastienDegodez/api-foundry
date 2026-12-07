import { describe, expect, it } from 'vitest';
import { pathOf } from './files';

describe('pathOf', () => {
  it('names a file by its path in the folder picked, else by its name', () => {
    const alone = new File(['Feature: x'], 'orders.feature');
    const inFolder = new File(['Feature: x'], 'orders.feature');
    Object.defineProperty(inFolder, 'webkitRelativePath', { value: 'features/orders.feature' });

    expect(pathOf(alone)).toBe('orders.feature');
    expect(pathOf(inFolder)).toBe('features/orders.feature');
  });
});
