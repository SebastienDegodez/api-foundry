// The ViewModel of the « Changements » page of an API (FR-301, NFR-03), standalone only: each version a pull request
// proposes before its merge, compared with the version in force (« v2.4.1 → v3.0.0 »), proposed or « fusionnée le »,
// « comparée le », and its changes under their operation with the verdict of diff.classifier v1 as Foundry kept it; or
// « première version, rien à comparer », dated by its import; the replay pull request of each version (FR-302) and the date
// of the last verification, « ancienne » beyond the threshold; under each breaking change its migration guide published or
// « guide de migration non publié » (FR-304), the command that lists the calls it touches in the person's .NET code (FR-505), and the address of the page in Markdown for an agent (FR-201). The page reads what the last pass of the
// projection kept, never Microcks nor the forge, and classifies nothing. Its one write is the subscription of the caller's
// team (FR-303): « Déclarer un abonnement » to the whole API or one operation, « Retirer l'abonnement »; the subscriptions,
// read on their own, add the teams subscribed to the column of consumers, « checkout-team · déclarée le 2026-12-10 ». A refusal is shown by the shell; an answer is
// dropped when it is no longer the one asked for (another API, a new gateway, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ApiChanges, ApiSubscriptions } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { ApiChangesGateway } from '../../application/ApiChangesGateway';
import {
  changesContextUrl, comparisonBlocks, subscriptionBlock, verificationText, withoutComparison, type ComparisonBlock, type MigrationCopy, type SubscriptionBlock, type VerificationBlock
} from '../../application/changes';

export type ApiChangesViewModelInput = {
  api: ApiChangesGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Back to the catalogue.
  onBack: () => void;
  // Writes the command where the person pastes it; the browser's clipboard by default.
  copyText?: (text: string) => Promise<void>;
};

export type ApiChangesViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  name: string;
  // Once the page is read, the most recent first.
  comparisons: ComparisonBlock[] | null;
  // When the page is read and lists no comparison: « première version, rien à comparer · importée le … », or none being
  // compared.
  empty: string | null;
  // What Foundry compares of an Events API, of a GraphQL one or of a gRPC service, and whom it knows to use it; none for a REST API.
  scope: string | null;
  // The heads of the table of changes: « Canal », « Opération ou type », « Méthode ou message », and a replayed impact for a REST API alone.
  operationHead: string;
  impactHead: string | null;
  // « vérifiée le … » and « ancienne » beyond the threshold (NFR-03); none before the page is read or the first pass.
  verification: VerificationBlock | null;
  // The address of this page in Markdown for an agent (FR-201).
  contextUrl: string;
  // The subscription of the caller's team, once the page and its subscriptions are read; none while they are not, or when
  // the subscriptions could not be read.
  subscription: SubscriptionBlock | null;
  // The value of the subject chosen to subscribe to: '' for the whole API.
  chosen: string;
  choose: (value: string) => void;
  declare: () => void;
  withdraw: (operation: string | null) => void;
  // While a declaration or a withdrawal is under way.
  busy: boolean;
  // Copies a migration command of one comparison (FR-505), as it is: the one that lists, or the one that writes the fixes;
  // copied: the last one copied, by the key of its comparison.
  copy: (comparison: ComparisonBlock, which: MigrationCopy) => void;
  copied: { key: string; which: MigrationCopy } | null;
  back: () => void;
};

const OPERATION_HEADS = { rest: 'ui.changes.operation', event: 'ui.changes.event.channel', graphql: 'ui.changes.graphql.element', grpc: 'ui.changes.grpc.element' } as const;

function protocolOf(changes: ApiChanges | null): keyof typeof OPERATION_HEADS {
  if (changes?.graphQl) {
    return 'graphql';
  }
  if (changes?.grpc) {
    return 'grpc';
  }
  return changes?.events ? 'event' : 'rest';
}

const clipboard = (text: string) => navigator.clipboard.writeText(text);

export function useApiChangesViewModel({ api, name, labels, onRefusal, onBack, copyText = clipboard }: ApiChangesViewModelInput): ApiChangesViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [changes, setChanges] = useState<ApiChanges | null>(null);
  const [subscriptions, setSubscriptions] = useState<ApiSubscriptions | null>(null);
  const [chosen, choose] = useState('');
  const [busy, setBusy] = useState(false);
  const [copied, setCopied] = useState<ApiChangesViewModel['copied']>(null);
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setChanges(null);
    setSubscriptions(null);
    setCopied(null);
    api.apiChanges(name).then(read => {
      if (thisReading === reading.current) {
        setChanges(read);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    // Read on their own: subscriptions that cannot be read leave the page shown, without them.
    api.apiSubscriptions(name).then(read => {
      if (thisReading === reading.current) {
        setSubscriptions(read);
      }
    }, () => undefined);
    return () => {
      reading.current++;
    };
  }, [api, name]);

  // A declaration or a withdrawal answers the subscriptions again; its answer is dropped once the page has changed.
  const change = (asked: Promise<ApiSubscriptions>) => {
    const thisReading = reading.current;
    setBusy(true);
    asked.then(read => {
      if (thisReading === reading.current) {
        setSubscriptions(read);
        choose('');
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)))
      .finally(() => setBusy(false));
  };
  const copy = ({ key, migration }: ComparisonBlock, which: MigrationCopy) => {
    if (migration?.command) {
      const thisReading = reading.current;
      // « Commande copiée » is of this copy alone: gone if it fails, announced again if it succeeds.
      setCopied(null);
      copyText(which === 'apply' ? migration.apply.command : migration.command).then(() => thisReading === reading.current && setCopied({ key, which }),
        error => thisReading === reading.current && onRefusal(refusalOf(error)));
    }
  };
  const subscription = changes && subscriptions && subscriptionBlock(labels, subscriptions, changes.comparisons);

  const protocol = protocolOf(changes);

  return {
    label,
    name,
    scope: protocol === 'rest' ? null : label(`ui.changes.${protocol}.scope`),
    operationHead: label(OPERATION_HEADS[protocol]),
    impactHead: protocol === 'rest' ? label('ui.changes.impact.column') : null,
    comparisons: changes && comparisonBlocks(labels, name, changes.comparisons, subscriptions, protocol !== 'rest'),
    empty: changes && withoutComparison(labels, changes),
    verification: changes && verificationText(labels, changes),
    contextUrl: changesContextUrl(api, name),
    subscription,
    chosen,
    choose,
    declare: () => change(api.declareSubscription(name, subscription?.choices.find(choice => choice.value === chosen)?.operation ?? null)),
    withdraw: operation => change(api.withdrawSubscription(name, operation)),
    busy,
    copy,
    copied,
    back: onBack
  };
}
