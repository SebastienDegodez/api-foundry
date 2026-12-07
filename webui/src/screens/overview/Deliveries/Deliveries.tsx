import type { OverviewViewModel, PullRequestRow } from '../useOverviewViewModel';

export type DeliveriesProps = {
  pullRequests: PullRequestRow[];
  archives: OverviewViewModel['archives'];
  noDelivery: boolean;
  label: OverviewViewModel['label'];
};

// What the foundry delivered: the pull requests it opened and the archives ready to download.
export const Deliveries = ({ pullRequests, archives, noDelivery, label }: DeliveriesProps) => (
  <section className="zone panel" aria-labelledby="deliveries-title">
    <h3 id="deliveries-title">{label('ui.overview.deliveries')}</h3>
    {pullRequests.length > 0 && (
      <ul id="delivered-pull-requests" className="rows">
        {pullRequests.map(pullRequest => (
          <li key={pullRequest.address}>
            <span>
              <span className="muted">{pullRequest.forge}</span>{' '}
              <a className="mono" href={pullRequest.address} target="_blank" rel="noopener">#{pullRequest.number}</a>{' '}
              <span className="muted">
                {pullRequest.kind}
                {pullRequest.file && <> <code>{pullRequest.file}</code></>}
              </span>
            </span>
            {' '}<span className="done">{pullRequest.status}</span>
          </li>
        ))}
      </ul>
    )}
    {archives.length > 0 && (
      <ul className="rows">
        {archives.map(archive => (
          <li key={archive.name}>
            <span>
              <span className="muted">{label('ui.overview.deliveries.zip')}</span>{' '}
              <a className="mono" href={archive.href} data-download="">{archive.name}</a>
            </span>
            {' '}<span className="done"><span aria-hidden="true">✓</span> {label('ui.overview.deliveries.ready')}</span>
          </li>
        ))}
      </ul>
    )}
    {noDelivery && <p className="empty">{label('ui.overview.deliveries.none')}</p>}
  </section>
);
