export type ApiProtocolBadge = { tone: 'event' | 'graphql' | 'grpc'; text: string };

export type ApiChipProps = { name: string; protocol?: ApiProtocolBadge | undefined };

// The protocol badge and the name of an API, as every screen cites one. A screen that also shows Events, GraphQL and gRPC APIs
// gives the word of their protocol for them; every other API cited is REST.
export const ApiChip = ({ name, protocol }: ApiChipProps) => (
  <span className="api-chip">
    <span className={protocol ? `protocol ${protocol.tone}` : 'protocol'}>{protocol?.text ?? 'REST'}</span><span className="api">{name}</span>
  </span>
);
