import { act, cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ApiPage } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { CatalogueWithChanges } from './CatalogueWithChanges';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const mount = async (kind: 'common' | 'unknown', teamSpace?: string) => {
  const known = fakeFoundryApi();
  const page = await known.apiPage('api-stock');
  const claims = { claimApi: vi.fn(known.claimApi), apiClaim: vi.fn(async () => ({ claimable: true, withdrawable: false, claim: null })) };
  const api = fakeFoundryApi({ ...claims, apiPage: async (): Promise<ApiPage> => ({ ...page, name: 'api-stock', owner: { ...page.owner, kind, teams: [] } }) });
  render(<CatalogueWithChanges api={api} labels={{}} onRefusal={vi.fn()} opening={{ name: 'api-stock', operation: null }} teamSpace={teamSpace} />);
  await act(async () => undefined);
  return claims;
};
const button = () => screen.queryByRole('button', { name: 'ui.claim.action' });

afterEach(cleanup);

describe('the claim on the page of an API', () => {
  it('is offered to the team space the person works in when no team owns the API', async () => {
    const { claimApi } = await mount('common', 'paiements');
    await act(async () => fireEvent.click(button()!));
    expect(claimApi).toHaveBeenCalledWith('api-stock');
    expect(screen.getByRole('button', { name: 'ui.claim.withdraw' })).toBeTruthy();
  });

  it('is asked of nobody without a team space, who claims nothing', async () => {
    const { apiClaim } = await mount('common');
    expect(button()).toBeNull();
    expect(apiClaim).not.toHaveBeenCalled();
  });

  it('is told, not explained, on the page of an API whose owner is not « none »', async () => {
    await mount('unknown', 'paiements');
    expect(screen.queryByText(/ui.claim/)).toBeNull();
  });
});
