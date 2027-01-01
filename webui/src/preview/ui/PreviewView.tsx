import { OfOneApi } from '../../shared/OfOneApi/OfOneApi';
import { ChangedFiles } from './ChangedFiles/ChangedFiles';
import { ChecksTable } from './ChecksTable/ChecksTable';
import { Crumbs } from './Crumbs/Crumbs';
import { DiffCard } from './DiffCard/DiffCard';
import { PreviewChips } from './PreviewChips/PreviewChips';
import { PreviewHeading } from './PreviewHeading/PreviewHeading';
import { PullRequestText } from './PullRequestText/PullRequestText';
import type { PreviewViewModel } from './usePreviewViewModel';

export type PreviewViewProps = { viewModel: PreviewViewModel };

const BANNER_CLASS = { refused: 'refused', unavailable: 'hint', blocked: 'blocked' } as const;

// The Preview screen (PRD §19, Prévisualisation avant PR): markup only, everything it shows comes ready from the
// ViewModel.
export const PreviewView = ({ viewModel: vm }: PreviewViewProps) => {
  const { label, delivery, pullRequest, banner, target, description } = vm;
  return (
    <OfOneApi api={vm.apiName}>
      <section id="preview" className="preview" aria-labelledby="preview-heading" aria-busy={vm.status === 'loading' ? 'true' : undefined}>
        <Crumbs label={label('ui.preview.crumbs')} back={label('ui.tab.review')} current={label('ui.preview.proposed')} onBack={vm.back} />
        <PreviewHeading label={label} back={vm.back} replaces={vm.replaces} delivery={delivery} pullRequest={pullRequest} />
        {vm.opened ? (
          <p id="pull-request-opened" className="opened" role="status">
            {label('ui.preview.opened')} <a href={vm.opened.address} target="_blank" rel="noopener">{vm.opened.address}</a>
          </p>
        ) : null}
        {vm.refused ? <p id="pull-request-refused" className="refused" role="alert">{vm.refused}</p> : null}
        {banner ? (
          <p id={banner.id} className={BANNER_CLASS[banner.reason]} role={banner.alert ? 'alert' : undefined}>{banner.text}</p>
        ) : null}
        {vm.status === 'ready' ? (
          <>
            <PreviewChips label={label} chips={vm.chips} target={target} />
            <div className="top">
              <ChangedFiles heading={vm.files.heading} rows={vm.files.rows} />
              <DiffCard diff={vm.diff} changes={vm.changes} />
            </div>
            <div className="bottom">
              <PullRequestText label={label} description={description} />
              <ChecksTable label={label} checks={vm.checks} />
            </div>
          </>
        ) : null}
      </section>
    </OfOneApi>
  );
};
