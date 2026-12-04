<svelte:options customElement={{ tag: 'microcks-foundry', props: { base: { attribute: 'base', type: 'String' },
  host: { attribute: 'host', type: 'String', reflect: true } } }} />

<script>
  // The web component of Foundry (PRD E5.6): the Overview, Generate, Review,
  // Preview, Audit, Sources, Context and Administration screens of PRD §19, in the language its user chose
  // (E1.21). Every decision is taken by the HTTP resources, through the same
  // use cases as the CLI (E5.4): the component holds no business rule. Inside a
  // host page (host "microcks") it opens on the overview, sends the host's
  // session and follows the host's theme and language; standalone, its person
  // chooses the language and the colours (lib/preferences.js).
  import { onDestroy, onMount } from 'svelte';
  import { foundry, proposalPath } from './lib/foundry.js';
  import { labelOf } from './lib/labels.js';
  import { tally } from './lib/review.js';
  import { bearerToken } from './lib/session.js';
  import { saveWithSession } from './lib/download.js';
  import { adoptTheme } from './lib/theme.js';
  import { LANGUAGE_KEY, THEME_KEY, PAPER, DEEP_INK, inherits, offersChoices, languageOf, themeOf, storageOf, recall,
    keep, watchLanguage, watchSystemColours, latestOnly } from './lib/preferences.js';
  import theme from './theme/foundry-theme.css?inline';
  import Overview from './screens/Overview.svelte';
  import Generate from './screens/Generate.svelte';
  import Review from './screens/Review.svelte';
  import Preview from './screens/Preview.svelte';
  import Onboarding from './screens/Onboarding.svelte';
  import { showsWithoutMicrocks } from './lib/setup.js';
  import Context from './screens/Context.svelte';
  import Audit from './screens/Audit.svelte';
  import { AUDITS, auditCount } from './lib/audit.js';
  import Sources from './screens/Sources.svelte';
  import Divergences from './screens/Divergences.svelte';
  import Workflows from './screens/Workflows.svelte';
  import { saveWorkflow } from './lib/workflows.js';
  import Settings from './screens/Settings.svelte';
  import Admin from './screens/Admin.svelte';

  let { base = '', host: hostPage = '', session = undefined } = $props();

  // « #admin » opens the Administration screen of the AI providers (E4.5): an
  // administrator may belong to no team space.
  const ADMINISTRATION = '#admin';
  const administration = window.location.hash === ADMINISTRATION;
  const host = $host();
  let language = $state('en');
  let colours = $state(null);
  let labels = $state({});
  let settings = $state(null);
  let screen = $state(administration ? 'admin' : hostPage === 'microcks' ? 'overview' : 'generate');
  let proposal = $state(null);
  let open = $state(null);
  let decisions = $state([]);
  let refusal = $state('');
  let focusItem = $state(null);
  let setup = $state(null);
  let audits = $state(null);
  const api = foundry(base ?? '', () => language, () => bearerToken(session, hostPage));
  const label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  // The Review count is the team space's, the same figure as the overview's
  // « waiting for your decision »; the proposal's own until it is known.
  let pending = $derived(open?.pendingItems ?? (proposal ? tally(proposal.items).pending : 0));

  const storage = storageOf(window);
  const page = host.ownerDocument.documentElement;
  const systemDark = window.matchMedia?.('(prefers-color-scheme: dark)');

  function chosenLanguage() {
    return languageOf({ hostPage, chosen: recall(storage, LANGUAGE_KEY), hostLanguage: page.lang,
      browserLanguage: navigator.language });
  }

  // Standalone, the element wears the colours itself (theme/foundry-theme.css)
  // and tells its page, which index.html paints the same way.
  function paint(wanted) {
    colours = wanted;
    if (!wanted) {
      return;
    }
    host.setAttribute('theme', wanted);
    host.dispatchEvent(new CustomEvent('themechange', { detail: wanted, bubbles: true, composed: true }));
  }

  function chosenColours() {
    return themeOf({ hostPage, chosen: recall(storage, THEME_KEY), prefersDark: systemDark?.matches === true });
  }

  function chooseColours(event) {
    keep(storage, THEME_KEY, event.target.value);
    paint(event.target.value);
  }

  // What the element watches outside itself, stopped when it is removed
  // (each visit of Foundry in Microcks mounts a new element).
  const stops = [];
  onDestroy(() => stops.splice(0).forEach(stop => stop()));
  const nextAnswer = latestOnly();

  // The host page learns the language too: standalone, index.html gives it
  // to the whole document.
  async function speak(wanted) {
    const latest = nextAnswer();
    language = wanted;
    const body = await api.ask('/api/messages');
    if (!latest()) {
      return;
    }
    labels = body.messages;
    language = body.language;
    host.setAttribute('lang', body.language);
    host.dispatchEvent(new CustomEvent('languagechange', { detail: body.language, bubbles: true, composed: true }));
    if (proposal) {
      await show(await api.ask(proposalPath(proposal.proposalId)));
    }
  }

  // Whether the action went through; a refusal is shown with its message.
  async function attempt(action) {
    try {
      await action();
      refusal = '';
      return true;
    } catch (error) {
      refusal = error.message;
      return false;
    }
  }

  async function summarize() {
    open = await api.ask('/api/proposals/open').catch(() => null);
  }

  async function show(shownProposal) {
    proposal = shownProposal;
    summarize();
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

  // What the contract says of a value typed in the example editor (E5.5).
  function validate(item, path, value) {
    return api.post(proposalPath(proposal.proposalId, 'items/validation'),
      { operation: item.operation, itemName: item.itemName, path, value });
  }

  function approve() {
    return attempt(async () => show(await api.ask(proposalPath(proposal.proposalId, 'approval'), { method: 'POST' })));
  }

  // Inside a host page, a download link fetches its file with the host's
  // session instead of leaving the page (E5.6).
  function download(event) {
    const link = event.target.closest?.('a[data-download]');
    if (!link || (hostPage !== 'microcks' && !session)) {
      return;
    }
    event.preventDefault();
    attempt(async () => saveWithSession(link.href, await bearerToken(session, hostPage)));
  }

  // A workflow file is a POST of the uploads (E3.3), saved with the session.
  async function saveWorkflowFile(path, form) {
    await saveWorkflow(api.url(path), await bearerToken(session, hostPage), form, language);
  }

  async function choose(event) {
    keep(storage, LANGUAGE_KEY, event.target.value);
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
    adoptTheme(host.ownerDocument, theme);
    paint(chosenColours());
    stops.push(watchSystemColours(systemDark, () => paint(chosenColours())));
    if (inherits(hostPage)) {
      // Inside Microcks, a change of the page's language reaches the element.
      stops.push(watchLanguage(page, () => attempt(() => speak(chosenLanguage()))));
    }
    if (administration) {
      await attempt(() => speak(chosenLanguage()));
      settings = await api.ask('/api/team-space').catch(() => null);
      return;
    }
    await attempt(async () => {
      await speak(chosenLanguage());
      settings = await api.ask('/api/team-space');
      setup = await api.ask('/api/team-space/setup');
      screen = setup.firstLaunch && hostPage !== 'microcks' ? 'onboarding' : screen;
    });
    await summarize();
    audits = await api.ask(AUDITS).catch(() => null);
    await openLinkedProposal();
  });
</script>

<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
<div class="foundry" onclick={download}>
  <header class="top-bar">
    <div class="title">
      <h1 class="brand">Foundry</h1>
      <p class="tagline">{label('ui.overview.tagline')}</p>
      <p id="team-space" class="team-space" role="status">
        {#if settings}{label('ui.teamSpace.settings', settings.teamSpace, settings.seed ?? '—',
          label(`ui.examplesMode.${settings.examples}`))}{/if}
      </p>
    </div>
    <span class="space-label">{label('ui.overview.space')}</span>
    <span id="space" class="space">{settings?.teamSpace ?? '—'}</span>
    {#if offersChoices(hostPage)}
      <label class="choice" for="language">{label('ui.language')}</label>
      <select id="language" value={language} onchange={choose}>
        <option value="en">EN</option>
        <option value="fr">FR</option>
      </select>
      <label class="choice" for="theme">{label('ui.theme')}</label>
      <select id="theme" value={colours} onchange={chooseColours}>
        <option value={PAPER}>{label('ui.theme.paper')}</option>
        <option value={DEEP_INK}>{label('ui.theme.deep-ink')}</option>
      </select>
    {/if}
  </header>

  {#if screen !== 'onboarding' && screen !== 'admin'}
  <nav class="tabs" aria-label={label('ui.screens')}>
    <button type="button" class="tab" aria-current={screen === 'overview' ? 'page' : undefined}
      onclick={() => (screen = 'overview')}>{label('ui.tab.overview')}</button>
    <button type="button" class="tab" aria-current={screen === 'generate' ? 'page' : undefined}
      onclick={() => (screen = 'generate')}>{label('ui.tab.generate')}</button>
    <button type="button" class="tab" aria-current={screen === 'review' || screen === 'preview' ? 'page' : undefined}
      disabled={!proposal} onclick={() => (screen = 'review')}>
      {label('ui.tab.review')}{#if proposal || open}<span class="count">{pending}</span>{/if}
    </button>
    <button type="button" class="tab" aria-current={screen === 'audit' ? 'page' : undefined}
      onclick={() => (screen = 'audit')}>
      {label('ui.tab.audit')}{#if audits?.contracts.length}<span class="count">{auditCount(audits)}</span>{/if}
    </button>
    <button type="button" class="tab" aria-current={screen === 'workflows' ? 'page' : undefined}
      onclick={() => (screen = 'workflows')}>{label('ui.tab.workflows')}</button>
    <button type="button" class="tab" aria-current={screen === 'sources' ? 'page' : undefined}
      onclick={() => (screen = 'sources')}>{label('ui.tab.sources')}</button>
    <button type="button" class="tab" aria-current={screen === 'divergences' ? 'page' : undefined}
      onclick={() => (screen = 'divergences')}>{label('ui.tab.divergences')}</button>
    <button type="button" class="tab" aria-current={screen === 'context' ? 'page' : undefined}
      onclick={() => (screen = 'context')}>{label('ui.tab.context')}</button>
    <button type="button" class="tab" aria-current={screen === 'settings' ? 'page' : undefined}
      onclick={() => (screen = 'settings')}>{label('ui.tab.settings')}</button>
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
      <Overview {api} {label} {labels} {proposal} {open} {language} onRefusal={message => (refusal = message)} />
    {/if}
    {#if proposal && screen === 'review'}
      <Review {proposal} {decisions} {label} {labels} {settings} {language} {focusItem}
        download={api.url(proposalPath(proposal.proposalId, 'archive'))}
        onDecide={decide} onValidate={validate} onApprove={approve} onPreview={() => (screen = 'preview')} />
    {/if}
    {#if proposal && screen === 'preview'}
      <Preview {api} {label} {labels} proposalId={proposal.proposalId} approved={proposal.approved}
        download={api.url(proposalPath(proposal.proposalId, 'archive'))}
        onBack={() => (screen = 'review')} onApprove={approve}
        onRefusal={message => (refusal = message)} onClear={() => (refusal = '')} />
    {/if}
    {#if screen === 'audit'}
      <Audit {api} {label} {labels} onAudited={overview => (audits = overview)}
        onRefusal={message => (refusal = message)} onClear={() => (refusal = '')} />
    {/if}
    {#if screen === 'workflows'}
      <Workflows {api} {label} save={saveWorkflowFile} onGenerated={generated} onRefusal={message => (refusal = message)}
        onClear={() => (refusal = '')} />
    {/if}
    {#if screen === 'sources'}
      <Sources {api} {label} onOpened={generated} onRefusal={message => (refusal = message)}
        onClear={() => (refusal = '')} />
    {/if}
    {#if screen === 'divergences'}
      <Divergences {api} {label} {labels} onRefusal={message => (refusal = message)} />
    {/if}
    {#if screen === 'context'}
      <Context {api} {label} onRefusal={message => (refusal = message)} onClear={() => (refusal = '')}
        onAdministration={() => (screen = 'admin')} />
    {/if}
    {#if screen === 'admin'}
      <Admin {api} {label} {language} teamSpace={settings?.teamSpace ?? ''} onBack={() => (screen = 'context')}
        onRefusal={message => (refusal = message)} />
    {/if}
    {#if screen === 'settings'}
      <Settings {api} {label} teamSpace={settings?.teamSpace ?? ''} onRefusal={message => (refusal = message)} />
    {/if}
    <p id="refusal" class="refusal" role="alert">{refusal}</p>
  </main>
</div>

<style>
  /* The theme comes from the host page's --foundry-* properties
     (theme/foundry-theme.css); these fallbacks are Paper. */
  :host {
    --ink: var(--foundry-ink, #1b2533);
    --muted: var(--foundry-muted, #5b6675);
    --line: var(--foundry-line, #d6dce5);
    --surface: var(--foundry-surface, #ffffff);
    --page: var(--foundry-page, #f5f7fb);
    --soft: var(--foundry-soft, #eef2f7);
    --primary: var(--foundry-primary, #0b63c4);
    --primary-ink: var(--foundry-primary-ink, #ffffff);
    --selected: var(--foundry-selected, #dce9f8);
    --accepted: var(--foundry-accepted, #217a3c);
    --rejected: var(--foundry-rejected, #b42318);
    --ai: var(--foundry-ai, #9a6700);
    --rest: var(--foundry-rest, #4d7c0f);
    --banner: var(--foundry-banner, #dce9f8);
    --banner-line: var(--foundry-banner-line, #a9c7ea);
    --on-chip: var(--foundry-on-chip, #ffffff);
    --added: var(--foundry-added, #e6f4e3);
    --removed: var(--foundry-removed, #fbe5e6);
    --mono: 'IBM Plex Mono', ui-monospace, SFMono-Regular, Menlo, monospace;
    display: block;
    color: var(--ink);
    background: var(--page);
    font-family: 'IBM Plex Sans', system-ui, -apple-system, 'Segoe UI', sans-serif;
    font-size: 15px;
    line-height: 1.5;
  }
  /* Inside Microcks, the page is the host's: no background of its own. */
  :host([host='microcks']) {
    background: transparent;
  }
  .foundry {
    max-width: 76em;
    margin: 0 auto;
    padding: 1.25em 1.5em 2em;
  }
  .top-bar {
    display: flex;
    flex-wrap: wrap;
    gap: 0.75em;
    align-items: center;
  }
  .title {
    flex: 1 1 28em;
    display: grid;
    gap: 0.25em;
  }
  .tagline {
    margin: 0;
    max-width: 42em;
    color: var(--ink);
  }
  .space-label {
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
  }
  .space {
    font-weight: 600;
    padding: 0.35em 0.75em;
    border: 1px solid var(--line);
    border-radius: 6px;
    background: var(--surface);
  }
  .brand {
    margin: 0;
    font-weight: 700;
    font-size: 1.75em;
    font-variant: small-caps;
    letter-spacing: 0.04em;
    text-transform: lowercase;
  }
  .brand::first-letter {
    text-transform: uppercase;
  }
  .team-space {
    margin: 0;
    color: var(--muted);
    font-size: 0.85em;
  }
  .choice {
    font-size: 0.85em;
    color: var(--muted);
  }
  select {
    font: inherit;
    color: var(--ink);
    padding: 0.2em 0.4em;
    border: 1px solid var(--line);
    border-radius: 6px;
    background: var(--surface);
  }
  .tabs {
    display: flex;
    gap: 0.25em;
    border-bottom: 1px solid var(--line);
    margin: 1em 0 1.25em;
  }
  .tab {
    font: inherit;
    color: var(--ink);
    background: none;
    border: none;
    border-bottom: 3px solid transparent;
    padding: 0.6em 1em;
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
    margin-left: 0.3em;
    font-size: 0.8em;
    color: var(--muted);
    font-weight: 400;
  }
  .banner {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em 0.75em;
    align-items: baseline;
    margin: 0 0 1.25em;
    padding: 0.75em 1em;
    background: var(--banner);
    border: 1px solid var(--banner-line);
    border-radius: 6px;
    font-size: 0.9em;
  }
  .banner a {
    color: var(--primary);
    font-weight: 600;
  }
  .refusal {
    color: var(--rejected);
    font-weight: 500;
    min-height: 1.5em;
  }
  .refusal:empty {
    display: none;
  }
  @media (max-width: 640px) {
    .foundry {
      padding: 1em;
    }
  }
</style>
