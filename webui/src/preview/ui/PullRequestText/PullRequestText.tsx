import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import type { PreviewViewModel } from '../usePreviewViewModel';

export type PullRequestTextProps = { label: PreviewViewModel['label']; description: PreviewViewModel['description'] };

// Zone 4: the title and description of the pull request, which can still be rewritten and saved.
export const PullRequestText = ({ label, description }: PullRequestTextProps) => (
  <section className="card" aria-labelledby="preview-pull-request-heading">
    <h3 id="preview-pull-request-heading">{label('ui.preview.pullRequest')}</h3>
    <label htmlFor="preview-title">{label('ui.preview.title')}</label>
    {' '}<input id="preview-title" type="text" value={description.title} onChange={event => description.setTitle(event.target.value)} />
    <label htmlFor="preview-body">{label('ui.preview.description')}</label>
    <textarea id="preview-body" rows={8} value={description.body} onChange={event => description.setBody(event.target.value)} />
    <ChangeButton id="preview-save" className="secondary" disabled={description.disabled} onClick={description.save}>{label('ui.preview.save')}</ChangeButton>
  </section>
);
