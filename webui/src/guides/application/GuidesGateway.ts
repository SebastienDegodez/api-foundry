import type { ApiGuide, ApiGuides } from '../../shared/kernel/foundry';

// What the tab « Guides » asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface GuidesGateway {
  // The guides the owner team of an API wrote for it, in the order it chose, without their text.
  apiGuides(name: string): Promise<ApiGuides>;
  // One of them, by the name of its file, its Markdown as written.
  apiGuide(name: string, guide: string): Promise<ApiGuide>;
}
