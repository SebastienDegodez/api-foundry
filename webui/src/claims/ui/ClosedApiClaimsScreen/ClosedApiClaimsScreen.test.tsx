import { act, cleanup, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ClosedApiClaims } from '../../../shared/kernel/foundry';
import { ClosedApiClaimsScreen } from './ClosedApiClaimsScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = { 'ui.claim.closed.archived': 'Demande close : espace archivé', 'ui.claim.closed.archived.for': '{0}, demandée par {1} le {2}' };
const page = (closedApiClaims: (api: string) => Promise<ClosedApiClaims>, name = 'api-stock') => <ClosedApiClaimsScreen api={{ closedApiClaims }} name={name} labels={labels} />;
const mount = async (closedApiClaims: (api: string) => Promise<ClosedApiClaims>) => {
  const view = render(page(closedApiClaims));
  await act(async () => undefined);
  return view;
};

afterEach(cleanup);

describe('the claims that closed with an archived team space (A2.2)', () => {
  it('tells which one closed, who asked and when', async () => {
    const read = vi.fn(async () => ({ claims: [{ space: 'livraison', person: 'Karim', at: '2027-01-12T12:00:00Z' }] }));
    await mount(read);
    expect(read).toHaveBeenCalledWith('api-stock');
    expect(within(screen.getByRole('region', { name: 'Demande close : espace archivé' })).getByText('livraison, demandée par Karim le 2027-01-12')).toBeTruthy();
  });

  it('shows nothing when none did, or when Foundry cannot tell', async () => {
    const view = await mount(async () => ({ claims: [] }));
    expect(view.container.innerHTML).toBe('');
    view.unmount();
    expect((await mount(async () => { throw new Error('unreadable'); })).container.innerHTML).toBe('');
  });

  it('drops the answer about another API', async () => {
    let answer: (claims: ClosedApiClaims) => void = () => undefined;
    const view = await mount(name => name === 'api-stock' ? new Promise(resolve => { answer = resolve; }) : Promise.resolve({ claims: [] }));
    view.rerender(page(name => name === 'api-stock' ? new Promise(() => undefined) : Promise.resolve({ claims: [] }), 'api-facture'));
    await act(async () => answer({ claims: [{ space: 'livraison', person: 'Karim', at: 'one day' }] }));
    expect(view.container.innerHTML).toBe('');
  });
});
