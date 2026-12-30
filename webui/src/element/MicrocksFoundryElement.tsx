import { StrictMode } from 'react';
import { createRoot, type Root } from 'react-dom/client';
import type { Session } from '../shared/infrastructure/session';
import { HostAccountContext, type HostAccount } from '../app/AccountMenu/HostAccount';
import { App } from '../app/App/App';
import { adoptPageTheme, adoptStyles } from './theme';
import { languageOf } from './language';

export const TAG = 'microcks-foundry';

// <microcks-foundry> (PRD E5.6): the web page of Foundry, standalone or inside a host page such as Microcks. Its
// React tree and its styles live in a shadow root. A change of its lang, theme, base or host attribute, or of the
// host page's language inside Microcks, renders it again.
export class MicrocksFoundryElement extends HTMLElement {
  static observedAttributes = ['lang', 'theme', 'base', 'host'];

  #root: Root | undefined;
  #session: Session | undefined;
  #account: HostAccount | null = null;
  #watcher: MutationObserver | undefined;

  get session(): Session | undefined {
    return this.#session;
  }

  set session(session: Session | undefined) {
    this.#session = session;
    this.#render();
  }

  // The person and their choices, kept by Foundry's own page; a host page such as Microcks gives none.
  set account(account: HostAccount | null) {
    this.#account = account;
    this.#render();
  }

  connectedCallback(): void {
    if (!this.#root) {
      const shadow = this.shadowRoot ?? this.attachShadow({ mode: 'open' });
      adoptPageTheme(this.ownerDocument);
      adoptStyles(shadow);
      const mount = this.ownerDocument.createElement('div');
      shadow.append(mount);
      this.#root = createRoot(mount);
    }
    // Inside Microcks, the page's own language is the element's.
    this.#watcher = new MutationObserver(() => this.#render());
    this.#watcher.observe(this.ownerDocument.documentElement, { attributes: true, attributeFilter: ['lang'] });
    this.#render();
  }

  disconnectedCallback(): void {
    this.#watcher?.disconnect();
    this.#root?.unmount();
    this.#root = undefined;
    this.shadowRoot?.replaceChildren();
  }

  attributeChangedCallback(): void {
    this.#render();
  }

  #render(): void {
    if (!this.#root) {
      return;
    }
    const host = this.getAttribute('host') ?? '';
    const language = languageOf(this.getAttribute('lang'), this.ownerDocument.documentElement.lang, navigator.language);
    this.#root.render(
      <StrictMode>
        <HostAccountContext value={host === 'microcks' ? null : this.#account}>
          <App base={this.getAttribute('base') ?? ''} host={host} language={language} session={this.#session} />
        </HostAccountContext>
      </StrictMode>
    );
  }
}

export function defineFoundryElement(registry: CustomElementRegistry = customElements): void {
  if (!registry.get(TAG)) {
    registry.define(TAG, MicrocksFoundryElement);
  }
}
