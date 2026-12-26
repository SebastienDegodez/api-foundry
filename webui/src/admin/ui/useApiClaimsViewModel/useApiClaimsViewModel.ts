// The ViewModel of the claims on the APIs without owner in the Administration (A4.5): those that wait, the oldest first, each validated or
// refused. The partner companies an API is open to read it again once it is given: the person reads their names and confirms, and Foundry asks
// again when one came meanwhile. A claim answered or withdrawn by someone else leaves the list, read again, with the refusal under the title.
import { useCallback, useEffect, useRef, useState } from 'react';
import type { ApiClaims, WaitingApiClaim } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { SpaceChoice } from '../../../shared/kernel/spaces';
import { dayAndTime } from '../../../shared/kernel/written';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { AdminGateway } from '../../application/AdminGateway';
import type { AssignmentConfirmation } from '../useApiAssignmentsViewModel/useApiAssignmentsViewModel';

export type ApiClaimsViewModelInput = {
  api: Pick<AdminGateway, 'apiClaims' | 'validateApiClaim' | 'refuseApiClaim'>;
  labels: Labels;
  // The team spaces Foundry knows, as they are written; null for a person who does not administer the instance.
  spaces: SpaceChoice[] | null;
  // An API received an owner: the assignments shown beside have changed.
  onValidated: () => void;
};

export type ApiClaimsPanel = {
  label: Label;
  nodeOf: (...keys: string[]) => FocusNode;
  rows: { id: string; what: string; asked: string; validateLabel: string; refuseLabel: string; validate: () => void; refuse: () => void }[];
  // Said once read, when none waits.
  empty: string | null;
  deciding: boolean;
  confirmation: AssignmentConfirmation | null;
  // What the last answer did, empty before one.
  said: string;
  refusal: string | null;
};

export type ApiClaimsViewModel = {
  // Null for a person who does not administer the instance.
  panel: ApiClaimsPanel | null;
  // Reads the claims again: another zone changed who owns an API.
  reload: () => void;
};

const ASKS_AGAIN = 'ApiOpenToPartners';

export function useApiClaimsViewModel({ api, labels, spaces, onValidated }: ApiClaimsViewModelInput): ApiClaimsViewModel {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const administers = spaces !== null;
  const [read, setRead] = useState<ApiClaims | null>(null);
  const [asked, setAsked] = useState<string | null>(null);
  const [deciding, setDeciding] = useState(false);
  const [said, setSaid] = useState<{ key: string; claim: WaitingApiClaim } | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  const { nodeOf, focusOn } = useFocus();
  // The last reading or answer asked for: the answer of an older one is not shown.
  const scope = useRef(0);

  // Answers what it read; null when it could not, or when a later one was asked for.
  const reload = useCallback(async (): Promise<ApiClaims | null> => {
    const mine = ++scope.current;
    setDeciding(false);
    setAsked(null);
    setSaid(null);
    try {
      const answer = await api.apiClaims();
      if (mine !== scope.current) {
        return null;
      }
      setRead(answer);
      setRefusal(null);
      return answer;
    } catch (error) {
      if (mine === scope.current) {
        setRead(null);
        setRefusal(refusalOf(error));
      }
      return null;
    }
  }, [api]);
  useEffect(() => {
    if (!administers) {
      return;
    }
    void reload();
    return () => {
      scope.current++;
    };
  }, [administers, reload]);
  const again = () => {
    if (administers) {
      void reload();
    }
  };
  if (!spaces) {
    return { panel: null, reload: again };
  }

  const written = (space: string) => spaces.find(({ id }) => id === space)?.text ?? space;
  // Refused: the claims may have changed meanwhile, so they are read again. A partner that came since is asked about.
  const refused = async (claim: WaitingApiClaim, why: Refusal) => {
    const answer = await reload();
    if (!answer) {
      return;
    }
    if (why.reason === ASKS_AGAIN && answer.claims.some(({ id }) => id === claim.id)) {
      setAsked(claim.id);
      focusOn('confirmation');
      return;
    }
    setRefusal(why);
    focusOn('title');
  };
  const answerTo = (claim: WaitingApiClaim, key: string, decide: () => Promise<ApiClaims>, done?: () => void) => {
    if (deciding) {
      return;
    }
    const mine = ++scope.current;
    setDeciding(true);
    setRefusal(null);
    setSaid(null);
    decide().then(left => {
      done?.();
      if (mine === scope.current) {
        setRead(left);
        setAsked(null);
        setSaid({ key, claim });
        setDeciding(false);
        focusOn('title');
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        void refused(claim, refusalOf(error));
      }
    });
  };
  const validate = (claim: WaitingApiClaim) =>
    answerTo(claim, 'ui.admin.apis.said.assigned', () => api.validateApiClaim(claim.id, claim.partners.map(({ company }) => company)), onValidated);
  const start = (claim: WaitingApiClaim) => {
    if (claim.partners.length === 0) {
      validate(claim);
      return;
    }
    setRefusal(null);
    setSaid(null);
    setAsked(claim.id);
    focusOn('confirmation');
  };

  const claims = read?.claims ?? [];
  const confirmed = claims.find(({ id }) => id === asked);
  const askedText = ({ partners }: WaitingApiClaim) =>
    partners.length === 0 ? label('ui.admin.apis.confirm.closed') : label('ui.refusal.ApiOpenToPartners', partners.map(({ name }) => name).join(', '));
  return {
    reload: again,
    panel: {
      label,
      nodeOf,
      rows: claims.map(claim => ({
        id: claim.id,
        what: label('ui.admin.claims.what', claim.api, written(claim.space)),
        asked: label('ui.admin.claims.asked', claim.person, dayAndTime(claim.at)?.[0] ?? claim.at),
        validateLabel: label('ui.admin.claims.validateFor', claim.api, written(claim.space)),
        refuseLabel: label('ui.admin.claims.refuseFor', claim.api, written(claim.space)),
        validate: () => start(claim),
        refuse: () => answerTo(claim, 'ui.admin.claims.said.refused', () => api.refuseApiClaim(claim.id))
      })),
      empty: read?.claims.length === 0 ? label('ui.admin.claims.none') : null,
      deciding,
      confirmation: confirmed ? {
        asked: askedText(confirmed),
        // Every partner left since the person read them: nobody sees the API again.
        consequence: label(confirmed.partners.length > 0 ? 'ui.admin.claims.confirm.consequence' : 'ui.admin.apis.confirm.assign.consequence', confirmed.api, written(confirmed.space)),
        go: label('ui.admin.claims.confirm'),
        confirm: () => validate(confirmed),
        cancel: () => {
          setAsked(null);
          focusOn(`validate:${confirmed.id}`, 'title');
        }
      } : null,
      said: said ? label(said.key, said.claim.api, written(said.claim.space)) : '',
      refusal: refusal && refusalText(labels, refusal)
    }
  };
}
