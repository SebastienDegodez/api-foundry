import type { SourcesViewModel } from '../useSourcesViewModel';

export type ListenerProtocolsProps = { protocols: SourcesViewModel['listener']['protocols'] };

// The protocols the listener receives, each with its address.
export const ListenerProtocols = ({ protocols }: ListenerProtocolsProps) => (
  <ul className="protocols">
    {protocols.map(protocol => (
      <li key={protocol.key}>
        <label>
          <input type="checkbox" checked={protocol.received} disabled readOnly />
          {' '}<span className="protocol-name">{protocol.name}</span>
        </label>
        {' '}<code className="address">{protocol.address}</code>
      </li>
    ))}
  </ul>
);
