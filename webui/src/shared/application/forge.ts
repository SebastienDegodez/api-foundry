// The forge as its users name it.
export function forgeName(forge: string): string {
  return ({ github: 'GitHub', 'azure-devops': 'Azure DevOps' } as Record<string, string>)[forge] ?? forge;
}
