// The notices to the consumers kept in the team space (FR-303, NFR-02) as the zone writes them: one dated line per notice,
// « acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, appelée par checkout-service, est touchée · 2026-12-09 11:05 »;
// an operation the team is told of by its subscription only, « refunds.create, à laquelle checkout-team est abonnée, ».
// Which teams, which operations and which services are Foundry's: the zone only writes its answer, in its order.
import type { ConsumerNotice } from '../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import { dayAndTime, versionText } from '../../shared/kernel/written';

export type ConsumerNoticeLine = { key: string; api: string; text: string };

export function consumerNoticeLines(labels: Labels, notices: ConsumerNotice[]): ConsumerNoticeLine[] {
  return notices.map((notice, rank) => {
    const touched = notice.operations
      .map(operation => operation.subscribedTeam
        ? labelOf(labels, 'ui.overview.consumerNotices.subscribed', operation.operation, operation.subscribedTeam)
        : labelOf(labels, 'ui.overview.consumerNotices.operation', operation.operation, operation.services.join(', ')))
      .join(` ${labelOf(labels, 'ui.overview.consumerNotices.and')} `);
    return {
      key: `${rank} ${notice.api} ${notice.proposedVersion}`,
      api: notice.api,
      text: labelOf(labels, `ui.overview.consumerNotices.${notice.operations.length === 1 ? 'one' : 'many'}`, notice.api,
        versionText(notice.currentVersion), versionText(notice.proposedVersion), touched, ...(dayAndTime(notice.noticedAt) ?? ['', '']))
    };
  });
}
