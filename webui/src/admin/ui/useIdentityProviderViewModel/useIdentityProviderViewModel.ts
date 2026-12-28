// The ViewModel of the identity provider in the Administration (A1.7): its type, its address and, for GitHub, the organisations admitted,
// then what it sent of the person who reads. Read only. A person who does not administer the instance sees nothing.
import { useEffect, useState } from 'react';
import { isNotTheirs } from '../../../shared/application/personalTokens';
import type { IdentityProvider } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { AdminGateway } from '../../application/AdminGateway';

export type IdentityProviderViewModelInput = { api: Pick<AdminGateway, 'identityProvider'>; labels: Labels; inMicrocks: boolean };

type Fact = { term: string; value: string };

export type IdentityProviderViewModel = {
  label: Label;
  // « Connexion gérée par Microcks », inside Microcks alone.
  managed: string | null;
  // Why it cannot be read; nothing else is shown then.
  refusal: string | null;
  read: {
    provider: Fact[];
    person: Fact[];
    groups: string[];
    // Said in place of an empty list.
    noGroup: string | null;
  } | null;
};

type Answer = { read: IdentityProvider } | { refused: Refusal };

export function useIdentityProviderViewModel({ api, labels, inMicrocks }: IdentityProviderViewModelInput): IdentityProviderViewModel | null {
  const [answer, setAnswer] = useState<Answer | null>(null);
  useEffect(() => {
    let current = true;
    api.identityProvider().then(read => current && setAnswer({ read }), (error: unknown) => current && setAnswer({ refused: refusalOf(error) }));
    return () => {
      current = false;
    };
  }, [api]);
  if (!answer || ('refused' in answer && isNotTheirs(answer.refused.reason))) {
    return null;
  }

  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const fact = (key: string, value: string | null): Fact => ({ term: label(`ui.admin.identity.${key}`), value: value ?? label('ui.admin.identity.notSent') });
  const readOf = ({ provider: { kind, address, organisations }, person }: IdentityProvider) => ({
    provider: [
      fact('kind', label(`ui.admin.identity.kind.${kind}`)),
      fact('address', address),
      ...(organisations.length > 0 ? [fact('organisations', organisations.join(', '))] : [])
    ],
    person: [fact('id', person.id), fact('name', person.name), fact('email', person.email)],
    groups: person.groups,
    noGroup: person.groups.length > 0 ? null : label(`ui.admin.identity.groups.none.${kind}`)
  });
  return {
    label,
    managed: inMicrocks ? label('ui.admin.identity.microcks') : null,
    refusal: 'refused' in answer ? refusalText(labels, answer.refused) : null,
    read: 'read' in answer ? readOf(answer.read) : null
  };
}
