import type { AuditCorrectionViewModel } from '../useAuditCorrectionViewModel';

export type PullRequestTextProps = { label: AuditCorrectionViewModel['label']; text: AuditCorrectionViewModel['text'] };

// Zone 4: the title and the description of the pull request, as they will be opened.
export const PullRequestText = ({ label, text }: PullRequestTextProps) => (
  <section className="card pull-request" aria-labelledby="correction-pull-request-heading">
    <h3 id="correction-pull-request-heading">{label('ui.preview.pullRequest')}</h3>
    <label htmlFor="correction-title">{label('ui.preview.title')}</label>
    {' '}<input id="correction-title" type="text" readOnly value={text.title} />
    {' '}<label htmlFor="correction-body">{label('ui.preview.description')}</label>
    <textarea id="correction-body" rows={12} readOnly value={text.body} />
  </section>
);
