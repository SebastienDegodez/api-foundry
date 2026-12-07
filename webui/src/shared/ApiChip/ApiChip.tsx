export type ApiChipProps = { name: string };

// The protocol badge and the name of an API, as every screen cites one. The API does not tell the protocol of a
// contract yet: every contract Foundry reads today is REST.
export const ApiChip = ({ name }: ApiChipProps) => (
  <span className="api-chip"><span className="protocol">REST</span><span className="api">{name}</span></span>
);
