import { OfOneApi } from '../../shared/OfOneApi/OfOneApi';
import { DeliveryFooter } from './DeliveryFooter/DeliveryFooter';
import { ExamplePreview } from './ExamplePreview/ExamplePreview';
import { ExampleRow } from './ExampleRow/ExampleRow';
import { MergeLine } from './MergeLine/MergeLine';
import { Notices } from './Notices/Notices';
import { ProposalNotes } from './ProposalNotes/ProposalNotes';
import { ReviewHeader } from './ReviewHeader/ReviewHeader';
import { TechniqueFilters } from './TechniqueFilters/TechniqueFilters';
import { UncoveredDetails } from './UncoveredDetails/UncoveredDetails';
import type { ReviewViewModel } from './useReviewViewModel';
import { WhyCard } from './WhyCard/WhyCard';
import { Withdrawal } from './Withdrawal/Withdrawal';

export type ReviewViewProps = { viewModel: ReviewViewModel };

// The Review screen (PRD §19, Revue des exemples): markup only, everything it shows comes ready from the ViewModel.
export const ReviewView = ({ viewModel: vm }: ReviewViewProps) => {
  const { label } = vm;
  if (!vm.loaded) {
    return <section className="review" aria-labelledby="review-heading" aria-busy="true"><h2 id="review-heading" className="visually-hidden">{label('ui.review.heading')}</h2></section>;
  }
  return (
    <OfOneApi api={vm.header.apiName}>
      <section className="review" aria-labelledby="review-heading">
        <ReviewHeader header={vm.header} label={label} />
        {vm.mergeLine ? <MergeLine line={vm.mergeLine} label={label} /> : null}
        {vm.withdrawal ? <Withdrawal withdrawal={vm.withdrawal} label={label} /> : null}
        <TechniqueFilters filters={vm.filters} label={label} />

        <div className="columns">
          <div className="main">
            <section className="card examples" aria-labelledby="examples-heading">
              <h3 id="examples-heading" className="visually-hidden">{label('ui.examples')}</h3>
              {vm.thresholdInvalid ? <p className="threshold-invalid" role="alert">⚠ {vm.thresholdInvalid}</p> : null}
              <div className="row heading" aria-hidden="true">
                <span>{label('ui.review.column.example')}</span>
                {' '}<span>{label('ui.review.column.technique')}</span>
                {' '}<span>{label('ui.review.column.origins')}</span>
                {' '}<span>{label('ui.review.column.trace')}</span>
                {' '}<span>{label('ui.review.column.score')}</span>
                {' '}<span>{label('ui.review.column.decision')}</span>
              </div>
              <ul id="items" aria-labelledby="examples-heading">
                {vm.rows.map(row => <ExampleRow key={row.key} row={row} label={label} />)}
              </ul>
            </section>

            {vm.proposalNotes.length > 0 ? <ProposalNotes notes={vm.proposalNotes} /> : null}
            {vm.notices.length > 0 ? <Notices notices={vm.notices} label={label} /> : null}
            <UncoveredDetails uncovered={vm.uncovered} />
          </div>

          <aside className="side">
            <ExamplePreview preview={vm.preview} label={label} />
            <WhyCard why={vm.why} sources={vm.sources} label={label} />
          </aside>
        </div>

        <DeliveryFooter delivery={vm.delivery} label={label} />
      </section>
    </OfOneApi>
  );
};
