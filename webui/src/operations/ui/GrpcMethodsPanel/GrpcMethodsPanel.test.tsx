import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { someGrpcMethods } from '../../../testing/fakeFoundryApi';
import { grpcMethodsView } from '../../application/grpc';
import { GrpcMethodsPanel } from './GrpcMethodsPanel';

afterEach(cleanup);

const label = (key: string, ...parameters: unknown[]) => [key, ...parameters].join(' ');
const vm = (overrides: Parameters<typeof someGrpcMethods>[0] = {}) => ({ label, methods: grpcMethodsView(label, someGrpcMethods(overrides)), choose: vi.fn() });

describe('GrpcMethodsPanel', () => {
  it('lists each method with its stream and what the contract says of it, and opens the one chosen', () => {
    const shown = vm();
    render(<GrpcMethodsPanel vm={shown} />);
    expect(within(screen.getByRole('region', { name: 'ui.grpc.methods' })).getAllByRole('listitem').map(line => line.textContent)).toEqual([
      'CreateRefundui.grpc.stream.noneRembourse un paiement', 'WatchRefundsui.grpc.deprecatedui.grpc.stream.received'
    ]);
    expect(screen.getByText('Rembourse les paiements')).toBeTruthy();
    expect(screen.queryByRole('status')).toBeNull();
    expect(screen.queryByRole('region', { name: 'ui.grpc.imports' })).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'WatchRefunds' }));
    expect(shown.choose).toHaveBeenCalledWith('WatchRefunds');
  });

  it('names the files the download does not hold, that the service is deprecated, and why no contract is read', () => {
    render(<GrpcMethodsPanel vm={vm({ reading: 'unreadable', deprecated: true, methods: [], imports: ['acme/common/v1/money.proto'] })} />);
    expect(screen.getByRole('status').textContent).toBe('ui.grpc.reading.unreadable');
    expect(screen.getByText('ui.grpc.service.deprecated')).toBeTruthy();
    expect(within(screen.getByRole('region', { name: 'ui.grpc.imports' })).getByRole('listitem').textContent).toBe('acme/common/v1/money.proto');
    expect(screen.queryByRole('region', { name: 'ui.grpc.methods' })).toBeNull();
  });

  it('shows nothing until Foundry answered', () => {
    const { container } = render(<GrpcMethodsPanel vm={{ label, methods: null, choose: vi.fn() }} />);
    expect(container.textContent).toBe('');
  });
});
