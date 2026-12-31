import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import { ApiChip } from '../../../shared/ApiChip/ApiChip';
import type { ReviewViewModel } from '../useReviewViewModel';

export type ReviewHeaderProps = { header: ReviewViewModel['header']; label: ReviewViewModel['label'] };

// Zone 1: the API, the proposal and its seed, the automatic acceptance and merge, and « Regenerate AI » when offered.
export const ReviewHeader = ({ header, label }: ReviewHeaderProps) => (
  <header className="zone-header">
    <ApiChip name={`${header.apiName} ${header.apiVersion}`} protocol={header.protocol ?? undefined} />
    <h2 id="review-heading">{label('ui.review.heading')}</h2>
    <span className="proposal-id">{label('ui.review.proposal')} <code>{header.proposalId}</code></span>
    {' '}<span className="seed">
      {label('ui.review.seed')} <code>foundry.seed = {header.seed}</code>
      {' · '}
      <span id="auto-accept" className={`auto-accept ${header.autoAccept.tone}`}>{header.autoAccept.text}</span>
      {' · '}
      <span id="auto-merge" className={`auto-merge ${header.autoMerge.tone}`}>{header.autoMerge.text}</span>
    </span>
    {header.regenerate ? (
      <ChangeButton id="review-regenerate-ai" className="secondary small regenerate-ai" disabled={header.regenerate.disabled}
        title={label('ui.generate.regenerateAi.hint')} onClick={header.regenerate.run}>
        {label('ui.generate.regenerateAi')}
      </ChangeButton>
    ) : null}
  </header>
);
