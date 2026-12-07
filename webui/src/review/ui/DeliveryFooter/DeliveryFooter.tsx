import type { ReviewViewModel } from '../useReviewViewModel';

export type DeliveryFooterProps = { delivery: ReviewViewModel['delivery']; label: ReviewViewModel['label'] };

// Zone 6: what is decided, then the preview, the approval or the download, and the pull request, with why it cannot
// open.
export const DeliveryFooter = ({ delivery, label }: DeliveryFooterProps) => (
  <footer className="card delivery">
    <p id="pending" role="status">
      <strong>{delivery.accepted}</strong>
      {' · '}{delivery.rejected}{' · '}{delivery.pending}
      {delivery.withdrawn ? <>{' · '}{delivery.withdrawn}</> : null}
    </p>
    <div className="actions">
      <button id="preview-open" type="button" className="secondary" onClick={delivery.openPreview}>{label('ui.preview.open')}</button>
      {delivery.approved ? (
        <a id="download" className="secondary" href={delivery.download} data-download>{label('ui.download')}</a>
      ) : (
        <button id="approve" type="button" className="secondary" onClick={delivery.approve}>{label('ui.approve')}</button>
      )}
      <button id="pull-request-open" type="button" className="primary" disabled={delivery.pullRequest.disabled}
        aria-describedby={delivery.pullRequest.describedBy} onClick={delivery.pullRequest.open}>
        {delivery.pullRequest.text}
      </button>
    </div>
    {delivery.unavailable ? (
      <p id="pull-request-unavailable" className="unavailable" role={delivery.unavailable.alert ? 'alert' : undefined}>
        {delivery.unavailable.text}
      </p>
    ) : null}
  </footer>
);
