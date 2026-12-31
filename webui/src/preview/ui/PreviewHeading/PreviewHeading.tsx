import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import type { PreviewViewModel } from '../usePreviewViewModel';

export type PreviewHeadingProps = {
  label: PreviewViewModel['label'];
  back: () => void;
  replaces: PreviewViewModel['replaces'];
  delivery: PreviewViewModel['delivery'];
  pullRequest: PreviewViewModel['pullRequest'];
};

// Zone 1: the title of the screen, the file the pull request would replace, and its actions, back, approve or download, open the pull request.
export const PreviewHeading = ({ label, back, replaces, delivery, pullRequest }: PreviewHeadingProps) => (
  <div className="zone-header">
    <div>
      <h2 id="preview-heading">{label('ui.preview')}</h2>
      <p>{label('ui.preview.intro')}</p>
      {replaces ? <p className="replaces">{replaces}</p> : null}
    </div>
    <div className="actions">
      <button type="button" className="secondary" onClick={back}>{label('ui.back')}</button>
      {delivery.kind === 'download' ? (
        <a className="secondary" href={delivery.href} data-download>{label('ui.download')}</a>
      ) : (
        <ChangeButton className="secondary" disabled={delivery.disabled} onClick={delivery.approve}>{label('ui.approve')}</ChangeButton>
      )}
      <ChangeButton id="preview-pull-request" className="primary" disabled={pullRequest.disabled} onClick={pullRequest.open}>
        {pullRequest.text}
      </ChangeButton>
    </div>
  </div>
);
