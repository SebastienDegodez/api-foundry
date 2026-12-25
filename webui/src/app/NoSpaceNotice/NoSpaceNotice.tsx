import type { Label } from '../../shared/kernel/labels';

export type NoSpaceNoticeProps = { label: Label };

// Inside Microcks, to a person of no team space (A3.4): joining one is done on the page of Foundry, where they are signed in.
export const NoSpaceNotice = ({ label }: NoSpaceNoticeProps) => (
  <section aria-labelledby="no-space-title">
    <h2 id="no-space-title">{label('ui.join.none')}</h2>
    <p>{label('ui.join.elsewhere')}</p>
  </section>
);
