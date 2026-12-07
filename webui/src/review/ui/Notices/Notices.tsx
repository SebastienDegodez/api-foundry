import type { ReviewViewModel } from '../useReviewViewModel';

export type NoticesProps = { notices: string[]; label: ReviewViewModel['label'] };

// What the contract left out or contradicts, noticed while generating.
export const Notices = ({ notices, label }: NoticesProps) => (
  <section className="card">
    <h3 id="notices-heading">{label('ui.notices')}</h3>
    <ul id="notices" aria-labelledby="notices-heading">
      {notices.map((notice, index) => <li key={index}>{notice}</li>)}
    </ul>
  </section>
);
