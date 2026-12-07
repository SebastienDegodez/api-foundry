import type { Label } from '../kernel/labels';

// The engine as its users name it, in their language when the message file names it (« OpenAI-compatible endpoint »);
// an unknown provider as it is.
export function engineName(label: Label, provider: string | null): string {
  if (provider === null) {
    return label('ui.context.ai.none');
  }
  const key = `ui.ai.provider.${provider}`;
  const named = label(key);
  if (named && named !== key) {
    return named;
  }
  return ({ 'copilot-cli': 'GitHub Copilot CLI' } as Record<string, string>)[provider] ?? provider;
}
