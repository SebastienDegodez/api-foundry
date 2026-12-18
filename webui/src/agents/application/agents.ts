// The page « Pour les agents » (EP-002-S03, FR-206, NFR-04) as pure functions. Stub of the acceptance design: the green
// writes them.
import type { AgentConnection } from '../../shared/kernel/foundry';
import type { Labels } from '../../shared/kernel/labels';

export type ToolRow = { name: string; does: string; use: string; review: boolean };
export type AlsoItem = { key: string; text: string; address: string | null };

export function accessPills(_labels: Labels, _connection: AgentConnection): string[] {
  return [];
}

export function toolRows(_labels: Labels, _connection: AgentConnection): ToolRow[] {
  return [];
}

export function toolsCount(_labels: Labels, _connection: AgentConnection): string {
  return '';
}

export function alsoAvailable(_labels: Labels, _connection: AgentConnection, _index: string): AlsoItem[] {
  return [];
}

export function connectCommand(_connection: AgentConnection): string | null {
  return null;
}
