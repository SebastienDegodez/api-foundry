// Ported from foundry-app/src/main/webui/src/lib/context.js by scripts/migration/svelte2react.mjs, in part: only what the
// Review screen uses. The rest of the module comes with the Context screen.

// The forge as its users name it, on the button that opens the pull request.
export function forgeName(forge: string): string {
  return ({ github: 'GitHub', 'azure-devops': 'Azure DevOps' } as Record<string, string>)[forge] ?? forge;
}
