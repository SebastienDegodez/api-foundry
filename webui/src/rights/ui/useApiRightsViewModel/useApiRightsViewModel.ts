// The ViewModel of « Droits sur une API » (A2.2): the API chosen in the team space shown, who has a right on it and why, the
// form that adds an exception for a group or a person, and the exceptions on an API that left the space. Read apart from the roles: when
// Foundry refuses it, the roles stay shown.
import { useEffect, useRef, useState, type FormEvent } from 'react';
import type { ApiRight, ApiRightDecision, ApiRights, ExplainedApiRights, GivenApiRight, SpaceRoles } from '../../../shared/kernel/foundry';
import { refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { RightsGateway } from '../../application/RightsGateway';
import { apiRightRows, GIVEN_RIGHTS, lostRights, shownApi, type ApiRightRow, type LostRight } from '../../application/apiRights';
import { typedHolder } from '../../application/rights';

export type ApiRightsViewModelInput = {
  api: RightsGateway;
  label: Label;
  labels: Labels;
  space: string;
  // The roles of the space, once read: a role changed may change why someone has a right.
  roles: SpaceRoles | null;
  onDecided?: (() => void) | undefined;
};

type Withdrawable<T> = T & { withdrawLabel: string; withdraw: () => void };

export type ApiRightsCard = {
  title: string;
  apis: { all: string[]; chosen: string; choose: (api: string) => void } | null;
  empty: string | null;
  // Who has a right on the API chosen, once read.
  rows: Withdrawable<ApiRightRow>[] | null;
  lost: Withdrawable<LostRight>[];
  // A decision is on its way: none other is taken until it is answered.
  deciding: boolean;
  rights: { value: ApiRight; text: string }[];
  form: {
    who: string;
    right: ApiRight;
    writeWho: (who: string) => void;
    chooseRight: (right: ApiRight) => void;
    ready: boolean;
    give: (event: FormEvent) => void;
  } | null;
  refusal: string | null;
};

export type ApiRightsViewModel = {
  // None until the roles and the rights of the space are read.
  card: ApiRightsCard | null;
  given: GivenApiRight[];
  decisions: ApiRightDecision[];
};

export function useApiRightsViewModel({ api, label, labels, space, roles, onDecided }: ApiRightsViewModelInput): ApiRightsViewModel {
  const [answered, setAnswered] = useState<ApiRights | null>(null);
  const [explained, setExplained] = useState<ExplainedApiRights | null>(null);
  const [chosen, setChosen] = useState('');
  const [who, setWho] = useState('');
  const [right, setRight] = useState<ApiRight>('modify');
  const [deciding, setDeciding] = useState(false);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // The rights of one space: another space, a new API, or the end of the screen, closes them.
  const scope = useRef(0);

  useEffect(() => {
    const mine = ++scope.current;
    setAnswered(null);
    setExplained(null);
    setRefusal(null);
    setDeciding(false);
    if (space) {
      api.apiRights(space).then(rights => mine === scope.current && setAnswered(rights), (error: unknown) => mine === scope.current && setRefusal(refusalOf(error)));
    }
    return () => {
      scope.current++;
    };
  }, [api, space]);

  // An answer about another space than the one shown is not this space's.
  const read = answered?.space === space ? answered : null;
  const shown = read ? shownApi(read.apis, chosen) : '';
  useEffect(() => {
    if (!shown || !roles) {
      return;
    }
    let open = true;
    api.explainedApiRights(space, shown).then(rights => open && setExplained(rights), (error: unknown) => open && setRefusal(refusalOf(error)));
    return () => {
      open = false;
    };
  }, [api, space, shown, roles, read]);

  // Sends a decision and shows the rights as Foundry answers them.
  const decide = (decision: Promise<ApiRights>, done?: () => void) => {
    const mine = scope.current;
    setDeciding(true);
    setRefusal(null);
    decision.then(rights => {
      onDecided?.();
      if (mine === scope.current) {
        setAnswered(rights);
        setDeciding(false);
        done?.();
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        setRefusal(refusalOf(error));
        setDeciding(false);
      }
    });
  };

  // What was refused on the API left is not said of the one chosen.
  const choose = (name: string) => {
    setRefusal(null);
    setChosen(name);
  };

  const withdrawable = <T extends LostRight | (ApiRightRow & { api: string })>(row: T): Withdrawable<T> => ({
    ...row,
    withdrawLabel: label('ui.rights.withdrawException', row.holder.name, row.api),
    withdraw: () => decide(api.withdrawApiRight(space, row.holder, row.api))
  });

  const ready = shown !== '' && !deciding && who.trim() !== '';
  const current = explained?.space === space && explained.api === shown ? explained : null;
  const shownRefusal = refusal && refusalText(labels, refusal);
  return {
    given: read?.given ?? [],
    decisions: read?.decisions ?? [],
    card: roles && (read ?? refusal) ? {
      title: shown ? label('ui.rights.onApi.title', shown) : label('ui.rights.onApis.title'),
      apis: read?.apis.length ? { all: read.apis, chosen: shown, choose } : null,
      empty: read?.apis.length === 0 ? label('ui.rights.noApi') : null,
      rows: read && current && apiRightRows(label, current, read.given).map(row => withdrawable({ ...row, api: shown })),
      lost: read ? lostRights(label, read).map(withdrawable) : [],
      deciding,
      rights: GIVEN_RIGHTS.map(value => ({ value, text: label(`ui.rights.right.${value}`) })),
      form: shown && roles.manageable ? {
        who,
        right,
        writeWho: setWho,
        chooseRight: setRight,
        ready,
        give: event => {
          event.preventDefault();
          if (ready) {
            decide(api.giveApiRight(space, typedHolder(who), shown, right), () => setWho(''));
          }
        }
      } : null,
      refusal: shownRefusal
    } : null
  };
}
