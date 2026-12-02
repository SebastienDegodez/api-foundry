<svelte:options customElement={{ tag: 'microcks-foundry', props: { base: { attribute: 'base', type: 'String' } } }} />

<script>
  // The web component of Foundry (PRD E5.6): the Overview, Generate, Review,
  // Preview and Context screens of PRD §19, in the language its user chose
  // (E1.21). Every decision is taken by the HTTP resources, through the same
  // use cases as the CLI (E5.4): the component holds no business rule.
  import { onMount } from 'svelte';
  import { foundry, proposalPath } from './lib/foundry.js';
  import { labelOf } from './lib/labels.js';
  import { tally } from './lib/review.js';
  import Generate from './screens/Generate.svelte';
  import Review from './screens/Review.svelte';
  import Preview from './screens/Preview.svelte';
  import Onboarding from './screens/Onboarding.svelte';
  import { showsWithoutMicrocks } from './lib/setup.js';
  import Overview from './screens/Overview.svelte';
  import Context from './screens/Context.svelte';

  let { base = '' } = $props();

  const LANGUAGE_KEY = 'foundry.language';
  const host = $host();
  let language = $state('en');
  let labels = $state({});
  let settings = $state(null);
  let screen = $state('generate');
  let proposal = $state(null);
  let decisions = $state([]);
  let refusal = $state('');
  let focusItem = $state(null);
  let setup = $state(null);
  const api = foundry(base ?? '', () => language);
  const label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  let pending = $derived(proposal ? tally(proposal.items).pending : 0);

  function chosenLanguage() {
    try {
      return localStorage.getItem(LANGUAGE_KEY) || navigator.language || 'en';
    } catch (unavailable) {
      return navigator.language || 'en';
    }
  }

  function remember(chosen) {
    try {
      localStorage.setItem(LANGUAGE_KEY, chosen);
    } catch (unavailable) {
      // The choice then lasts until the page is closed.
    }
  }

  // The host page learns the language too: standalone, index.html gives it
  // to the whole document.
  async function speak(wanted) {
    language = wanted;
    const body = await api.ask('/api/messages');
    labels = body.messages;
    language = body.language;
    host.setAttribute('lang', body.language);
    host.dispatchEvent(new CustomEvent('languagechange', { detail: body.language, bubbles: true, composed: true }));
    if (proposal) {
      await show(await api.ask(proposalPath(proposal.proposalId)));
    }
  }

  async function attempt(action) {
    try {
      await action();
      refusal = '';
    } catch (error) {
      refusal = error.message;
    }
  }

  async function show(shownProposal) {
    proposal = shownProposal;
    const journal = await api.ask(`/api/decisions?proposal=${encodeURIComponent(shownProposal.proposalId)}`);
    decisions = journal.entries;
  }

  function generated(created) {
    return attempt(async () => {
      await show(created);
      screen = 'review';
    });
  }

  function decide(kind, item, details = {}) {
    return attempt(async () => show(await api.post(proposalPath(proposal.proposalId, `items/${kind}`),
      { operation: item.operation, itemName: item.itemName, ...details })));
  }

  function approve() {
    return attempt(async () => show(await api.ask(proposalPath(proposal.proposalId, 'approval'), { method: 'POST' })));
  }

  async function choose(event) {
    remember(event.target.value);
    await attempt(() => speak(event.target.value));
  }

  // A review link « ?proposal=<id>#<operation item> » (the link of a breaking
  // change in a pull request description) opens that proposal and its item.
  async function openLinkedProposal() {
    const linked = new URLSearchParams(window.location.search).get('proposal');
    if (!linked) {
      return;
    }
    await attempt(async () => {
      await show(await api.ask(proposalPath(linked)));
      focusItem = decodeURIComponent(window.location.hash.slice(1)) || null;
      screen = 'review';
    });
  }

  // Stand-alone, a team space without configuration opens on its first launch
  // (E5.6); once set up, the screens of the space, with the banner « Working
  // without Microcks » when its first launch skipped Microcks.
  async function setUp(recorded) {
    setup = recorded;
    screen = 'generate';
    await attempt(async () => (settings = await api.ask('/api/team-space')));
  }

  onMount(async () => {
    await attempt(async () => {
      await speak(chosenLanguage());
      settings = await api.ask('/api/team-space');
      setup = await api.ask('/api/team-space/setup');
      screen = setup.firstLaunch ? 'onboarding' : screen;
    });
    await openLinkedProposal();
  });
</script>

<div class="foundry">
  <header class="top-bar">
    <span class="brand">Foundry</span>
    <p id="team-space" class="team-space" role="status">
      {#if settings}{label('ui.teamSpace.settings', settings.teamSpace, settings.seed ?? '—',
        label(`ui.examplesMode.${settings.examples}`))}{/if}
    </p>
    <label class="language" for="language">{label('ui.language')}</label>
    <select id="language" value={language} onchange={choose}>
      <option value="en">EN</option>
      <option value="fr">FR</option>
    </select>
  </header>

  {#if screen !== 'onboarding'}
  <nav class="tabs" aria-label={label('ui.screens')}>
    <button type="button" class="tab" aria-current={screen === 'overview' ? 'page' : undefined}
      onclick={() => (screen = 'overview')}>{label('ui.tab.overview')}</button>
    <button type="button" class="tab" aria-current={screen === 'generate' ? 'page' : undefined}
      onclick={() => (screen = 'generate')}>{label('ui.tab.generate')}</button>
    <button type="button" class="tab" aria-current={screen === 'review' || screen === 'preview' ? 'page' : undefined}
      disabled={!proposal} onclick={() => (screen = 'review')}>
      {label('ui.tab.review')}{#if proposal}<span class="count">{pending}</span>{/if}
    </button>
    <button type="button" class="tab" aria-current={screen === 'context' ? 'page' : undefined}
      onclick={() => (screen = 'context')}>{label('ui.tab.context')}</button>
  </nav>
  {/if}

  <main>
    {#if showsWithoutMicrocks(setup, screen)}
      <p id="without-microcks" class="banner" role="status">
        <strong>{label('ui.banner.withoutMicrocks.title')}</strong>
        <span>{label('ui.banner.withoutMicrocks.text')}</span>
        <a href="#connect-microcks" onclick={event => { event.preventDefault(); screen = 'onboarding'; }}>
          {label('ui.banner.withoutMicrocks.connect')}</a>
      </p>
    {/if}
    {#if screen === 'onboarding'}
      <Onboarding {api} {label} {setup} onFinished={setUp} onSkip={() => (screen = 'generate')}
        onRefusal={message => (refusal = message)} onClear={() => (refusal = '')} />
    {/if}
    <div hidden={screen !== 'generate'}>
      <Generate {api} {label} {labels} {settings} onGenerated={generated} onRefusal={message => (refusal = message)}
        onClear={() => (refusal = '')} />
    </div>
    {#if screen === 'overview'}
      <Overview {api} {label} {labels} {proposal} onRefusal={message => (refusal = message)} />
    {/if}
    {#if proposal && screen === 'review'}
      <Review {proposal} {decisions} {label} {labels} {settings} {language} {focusItem}
        download={api.url(proposalPath(proposal.proposalId, 'archive'))}
        onDecide={decide} onApprove={approve} onPreview={() => (screen = 'preview')} />
    {/if}
    {#if proposal && screen === 'preview'}
      <Preview {api} {label} {labels} proposalId={proposal.proposalId} approved={proposal.approved}
        download={api.url(proposalPath(proposal.proposalId, 'archive'))}
        onBack={() => (screen = 'review')} onApprove={approve}
        onRefusal={message => (refusal = message)} onClear={() => (refusal = '')} />
    {/if}
    {#if screen === 'context'}
      <Context {api} {label} onRefusal={message => (refusal = message)} onClear={() => (refusal = '')} />
    {/if}
    <p id="refusal" class="refusal" role="alert">{refusal}</p>
  </main>
</div>

<style>
  :host {
    --ink: #1b2533;
    --muted: #5b6675;
    --line: #d6dce5;
    --surface: #ffffff;
    --page: #f5f7fb;
    --soft: #eef2f7;
    --primary: #0b63c4;
    --primary-ink: #ffffff;
    --selected: #dce9f8;
    --info: #eaf3fd;
    --info-line: #b6d4f2;
    --accepted: #217a3c;
    --rejected: #b42318;
    --ai: #9a6700;
    --rest: #4d7c0f;
    --mono: 'IBM Plex Mono', ui-monospace, SFMono-Regular, Menlo, monospace;
    display: block;
    color: var(--ink);
    background: var(--page);
    font-family: 'IBM Plex Sans', system-ui, -apple-system, 'Segoe UI', sans-serif;
    font-size: 15px;
    line-height: 1.5;
  }
  .foundry {
    max-width: 76rem;
    margin: 0 auto;
    padding: 1.25rem 1.5rem 2rem;
  }
  .top-bar {
    display: flex;
    flex-wrap: wrap;
    gap: 0.75rem;
    align-items: center;
  }
  .brand {
    font-weight: 700;
    font-size: 1.5rem;
    font-variant: small-caps;
    letter-spacing: 0.04em;
    text-transform: lowercase;
    margin-right: auto;
  }
  .brand::first-letter {
    text-transform: uppercase;
  }
  .team-space {
    margin: 0;
    color: var(--muted);
    font-size: 0.85rem;
  }
  .language {
    font-size: 0.85rem;
    color: var(--muted);
  }
  select {
    font: inherit;
    padding: 0.2rem 0.4rem;
    border: 1px solid var(--line);
    border-radius: 6px;
    background: var(--surface);
  }
  .tabs {
    display: flex;
    gap: 0.25rem;
    border-bottom: 1px solid var(--line);
    margin: 1rem 0 1.25rem;
  }
  .tab {
    font: inherit;
    color: var(--ink);
    background: none;
    border: none;
    border-bottom: 3px solid transparent;
    padding: 0.6rem 1rem;
    cursor: pointer;
  }
  .tab[aria-current='page'] {
    font-weight: 600;
    border-bottom-color: var(--primary);
  }
  .tab:disabled {
    color: var(--muted);
    cursor: default;
  }
  .count {
    margin-left: 0.3rem;
    font-size: 0.8rem;
    color: var(--muted);
    font-weight: 400;
  }
  .banner {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5rem 0.75rem;
    align-items: baseline;
    margin: 0 0 1.25rem;
    padding: 0.75rem 1rem;
    background: var(--info);
    border: 1px solid var(--info-line);
    border-radius: 6px;
    font-size: 0.9rem;
  }
  .banner a {
    color: var(--primary);
    font-weight: 600;
  }
  .refusal {
    color: var(--rejected);
    font-weight: 500;
    min-height: 1.5rem;
  }
  .refusal:empty {
    display: none;
  }
  @media (max-width: 640px) {
    .foundry {
      padding: 1rem;
    }
  }
</style>
