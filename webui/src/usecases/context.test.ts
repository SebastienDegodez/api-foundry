import { describe, expect, it } from 'vitest';
import { chosenRepository, repositoryOption } from './context';

describe('the target repository of a pull request', () => {
  it('keeps the forge and the name of a target repository through its option', () => {
    const option = repositoryOption({ forge: 'azure-devops', name: 'contoso/Payments/order-api' });

    expect(option).toBe('azure-devops:contoso/Payments/order-api');
    expect(chosenRepository(option)).toEqual({ forge: 'azure-devops', name: 'contoso/Payments/order-api' });
  });
});
