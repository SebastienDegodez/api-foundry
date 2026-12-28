import { FoundryRefusal } from '../kernel/foundry';

// The problem Foundry answered a refusal with: its detail, its reason and the parameters of the reason.
export function refusalOf(statusText: string, answer: Record<string, unknown>): FoundryRefusal {
  return new FoundryRefusal(
    String(answer.detail || statusText),
    answer.reason as string | undefined,
    (answer.parameters as unknown[] | undefined) ?? []
  );
}
