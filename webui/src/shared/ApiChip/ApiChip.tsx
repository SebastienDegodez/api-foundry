export type ApiChipProps = { name: string; events?: string };

// The protocol badge and the name of an API, as every screen cites one. A screen that also shows Events APIs gives the
// word of their protocol for them; every other API cited is REST.
export const ApiChip = ({ name, events }: ApiChipProps) => (
  <span className="api-chip">
    <span className={events ? 'protocol event' : 'protocol'}>{events ?? 'REST'}</span><span className="api">{name}</span>
  </span>
);
