import type { PartnerCall } from '../../application/partnerChanges';

export type PartnerCallFigureProps = { call: PartnerCall };

// One call of a migration guide, « Avant (v2.3.0) » or « Après (v3.0.0) », and its C# code.
export const PartnerCallFigure = ({ call }: PartnerCallFigureProps) => (
  <figure aria-label={call.title}>
    <figcaption>{call.title}</figcaption>
    <pre><code>{call.code}</code></pre>
  </figure>
);
