<svelte:options customElement={{ tag: 'microcks-foundry', props: { base: { attribute: 'base', type: 'String' },
  host: { attribute: 'host', type: 'String', reflect: true } } }} />

<script>
  // The web component of Foundry (PRD E5.6): the Overview, Generate, Review,
  // Preview, Audit, Sources, Context and Administration screens of PRD §19, in the language its user chose
  // (E1.21). Standalone it opens on the Overview, its screens in a navigation
  // on its left with the Connections panel, and a search in its top bar (§19
  // « Foundry autonome », zones 1 and 2). Every decision is taken by the HTTP resources, through the same
  // use cases as the CLI (E5.4): the component holds no business rule. Inside a
  // host page (host "microcks") it opens on the overview, sends the host's
  // session and follows the host's theme and language. It offers no language
  // or colour choice: standalone, the Foundry shell around it (index.html)
  // chooses both and passes them as its lang and theme attributes
  // (lib/preferences.js).
  import { onDestroy, onMount } from 'svelte';
  import { foundry, proposalPath } from './lib/foundry.js';
  import { labelOf } from './lib/labels.js';
  import { tally } from './lib/review.js';
  import { offeredRegeneration } from './lib/aiRegeneration.js';
  import { bearerToken } from './lib/session.js';
  import { saveWithSession } from './lib/download.js';
  import { adoptTheme } from './lib/theme.js';
  import { inherits, languageOf, watchLanguage, latestOnly } from './lib/preferences.js';
  import theme from './theme/foundry-theme.css?inline';
  import lockup from './brand/lockup.svg?raw';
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
  import Navigation from './screens/shell/Navigation.svelte';
  import Search from './screens/shell/Search.svelte';
  import { HOME, connections, linkedScreen } from './lib/navigation.js';
  import { COVERAGE } from './lib/contractCoverage.js';
  import { FIELD_DIVERGENCES, divergenceRows } from './lib/divergences.js';

  let { base = '', host: hostPage = '', session = undefined } = $props();

  // « #admin » opens the Administration screen of the AI providers (E4.5): an
  // administrator may belong to no team space.
  const ADMINISTRATION = '#admin';
  const administration = window.location.hash === ADMINISTRATION;
  const host = $host();
  let language = $state('en');
  let labels = $state({});
  let settings = $state(null);
  // Standalone, « #<screen> » opens that screen (« #generate »).
  let screen = $state(administration ? 'admin' : hostPage === 'microcks' ? HOME : linkedScreen(window.location.hash));
  let proposal = $state(null);
  let open = $state(null);
  let decisions = $state([]);
  let merge = $state(null);
  // The repositories the team space reaches, where a pull request may be
  // opened (E1.5): null until asked, none when the team folder refuses.
  let targets = $state(null);
  // Why they could not be read, shown instead of « no repository ».
  let targetsRefused = $state('');
  let refusal = $state('');
  let focusItem = $state(null);
  let setup = $state(null);
  let audits = $state(null);
  // What the navigation shows standalone: undefined until asked, null when
  // the resource does not answer.
  let microcks = $state(undefined);
  let traffic = $state(undefined);
  let divergences = $state(undefined);
  let picked = $state(null);
  const standalone = hostPage !== 'microcks';
  let links = $derived(connections({ setup, microcks, traffic }));
  const api = foundry(base ?? '', () => language, () => bearerToken(session, hostPage));
  const label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  // The Review count is the team space's, the same figure as the overview's
  // « waiting for your decision »; the proposal's own until it is known.
  let pending = $derived(open?.pendingItems ?? (proposal ? tally(proposal.items).pending : 0));
  let counts = $derived({
    ...(proposal || open ? { review: pending } : {}),
    ...(audits?.contracts.length ? { audit: auditCount(audits) } : {}),
    ...(divergenceRows(divergences).length ? { divergences: divergenceRows(divergences).length } : {})
  });

  const page = host.ownerDocument.documentElement;

  // Its own lang attribute (the shell's, or a host's), else the page's, else
  // the browser's, else English.
  function givenLanguage() {
    return languageOf({ own: host.getAttribute('lang'), hostLanguage: page.lang, browserLanguage: navigator.language });
  }

  // What the element watches outside itself, stopped when it is removed
  // (each visit of Foundry in Microcks mounts a new element).
  const stops = [];
  onDestroy(() => stops.splice(0).forEach(stop => stop()));
  const nextAnswer = latestOnly();

  // The labels of the language given; a language already asked for is not
  // asked again. The element never writes its own lang attribute, which is
  // its host's to give: it marks the language on its content.
  let asked = null;
  async function speak(wanted) {
    if (wanted === asked) {
      return;
    }
    asked = wanted;
    const latest = nextAnswer();
    language = wanted;
    const body = await api.ask('/api/messages').catch(error => {
      asked = null;
      throw error;
    });
    if (!latest()) {
      return;
    }
    labels = body.messages;
    language = body.language;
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
    merge = await api.ask(proposalPath(shownProposal.proposalId, 'automatic-merge')).catch(() => null);
    if (targets === null) {
      targets = await api.ask('/api/team-folder').then(folder => folder.repositories).catch(error => {
        targetsRefused = error.message;
        return [];
      });
    }
  }

  // The pull request opened approved the proposal and journaled the opening:
  // both are read again (E1.5, E1.13).
  function pullRequestOpened() {
    return attempt(async () => show(await api.ask(proposalPath(proposal.proposalId))));
  }

  // How to send again the generation that created the proposal shown, asking
  // the AI again (E1.7); a proposal shown otherwise offers none.
  let regeneration = $state(null);

  function generated(created, regenerates = null) {
    return attempt(async () => {
      regeneration = regenerates;
      await show(created);
      screen = 'review';
    });
  }

  function regenerateAi() {
    const known = regeneration;
    return attempt(async () => {
      const created = await known.regenerate();
      regeneration = { ...known, proposalId: created.proposalId };
      await show(created);
    });
  }

  // The automatic acceptance of an item cancelled (E4.3): once approved, the
  // answer names the withdrawal proposal, which a person opens to deliver it.
  let withdrawal = $state(null);

  function cancelAcceptance(item) {
    return attempt(async () => {
      const answer = await api.post(proposalPath(proposal.proposalId, 'items/cancel-acceptance'),
        { operation: item.operation, itemName: item.itemName });
      await show(answer.proposal);
      withdrawal = answer.withdrawalProposalId;
    });
  }

  function openWithdrawal() {
    const shown = withdrawal;
    withdrawal = null;
    return attempt(async () => show(await api.ask(proposalPath(shown))));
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
    screen = HOME;
    await attempt(async () => (settings = await api.ask('/api/team-space')));
    if (standalone) {
      readConnections();
    }
  }

  // An API found by the search opens Generate with it chosen.
  function generateFrom(found) {
    picked = { ...found };
    screen = 'generate';
  }

  // What only the navigation standalone shows: whether Microcks answers,
  // whether traffic comes, how many divergences it found.
  function readConnections() {
    api.ask('/api/microcks/apis').then(() => { microcks = true; }).catch(() => { microcks = null; });
    api.ask(COVERAGE).then(body => { traffic = body; }).catch(() => { traffic = null; });
    api.ask(FIELD_DIVERGENCES).then(body => { divergences = body; }).catch(() => { divergences = null; });
  }

  onMount(async () => {
    adoptTheme(host.ownerDocument, theme);
    // A change of its lang attribute (the shell's picker) reaches the element;
    // inside Microcks, a change of the page's language too.
    stops.push(watchLanguage(host, () => attempt(() => speak(givenLanguage()))));
    if (inherits(hostPage)) {
      stops.push(watchLanguage(page, () => attempt(() => speak(givenLanguage()))));
    }
    if (administration) {
      await attempt(() => speak(givenLanguage()));
      settings = await api.ask('/api/team-space').catch(() => null);
      return;
    }
    await attempt(async () => {
      await speak(givenLanguage());
      settings = await api.ask('/api/team-space');
      setup = await api.ask('/api/team-space/setup');
      screen = setup.firstLaunch && hostPage !== 'microcks' ? 'onboarding' : screen;
    });
    await summarize();
    if (standalone) {
      readConnections();
    }
    audits = await api.ask(AUDITS).catch(() => null);
    await openLinkedProposal();
  });
</script>

<!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
<div class="foundry" class:standalone lang={language} onclick={download}>
  <header class="top-bar">
    {#if standalone}
      <!-- The API Foundry lockup (DESIGN.md): the marine parts follow the ink colour, the orange stays. -->
      <h1 class="brand logo">{@html lockup}</h1>
    {:else}
      <h1 class="brand">API Foundry</h1>
    {/if}
    <span class="space-label">{label('ui.overview.space')}</span>
    <span id="space" class="space">{settings?.teamSpace ?? '—'}</span>
    {#if standalone && screen !== 'onboarding' && !administration}
      <Search {api} {label} page={host.ownerDocument} disabled={{ review: !proposal }} onScreen={chosen => (screen = chosen)} onApi={generateFrom} />
    {/if}
  </header>
  <p id="team-space" class="team-space" role="status">
    {#if settings}{label('ui.teamSpace.settings', settings.teamSpace, settings.seed ?? '—',
      label(`ui.examplesMode.${settings.examples}`))}{/if}
  </p>

  {#if screen !== 'onboarding' && !administration}
    <div class="sidebar">
    <Navigation {label} {screen} {counts} {links} grouped={standalone} disabled={{ review: !proposal }}
      onScreen={chosen => (screen = chosen)} onConnect={() => (screen = 'onboarding')} />
    </div>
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
      <Onboarding {api} {label} {setup} onFinished={setUp} onSkip={() => (screen = HOME)}
        onRefusal={message => (refusal = message)} onClear={() => (refusal = '')} />
    {/if}
    <div hidden={screen !== 'generate'}>
      <Generate {api} {label} {labels} {settings} {picked} onGenerated={generated} onRefusal={message => (refusal = message)}
        onClear={() => (refusal = '')} />
    </div>
    {#if screen === 'overview'}
      <p class="tagline">{label('ui.overview.tagline')}</p>
      <Overview {api} {label} {labels} {proposal} {open} {language} onRefusal={message => (refusal = message)} />
    {/if}
    {#if proposal && screen === 'review'}
      <Review {proposal} {decisions} {label} {labels} {settings} {language} {focusItem}
        download={api.url(proposalPath(proposal.proposalId, 'archive'))}
        onDecide={decide} onValidate={validate} {merge} {withdrawal} onCancelAcceptance={cancelAcceptance}
        onOpenWithdrawal={openWithdrawal} onApprove={approve} {targets} {targetsRefused}
        onRegenerateAi={offeredRegeneration(regeneration, proposal) ? regenerateAi : null}
        onPreview={() => (screen = 'preview')} />
    {/if}
    {#if proposal && screen === 'preview'}
      <Preview {api} {label} {labels} proposalId={proposal.proposalId} approved={proposal.approved}
        counts={tally(proposal.items)} {targets} {targetsRefused} onOpened={pullRequestOpened}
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
    --graphql: var(--foundry-graphql, #b5007a);
    --event: var(--foundry-event, #a34b00);
    --grpc: var(--foundry-grpc, #176e6e);
    --a2a: var(--foundry-a2a, #3f4bc0);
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
    margin: 0 auto 0 0;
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
    margin: 0.25em 0 0;
    color: var(--muted);
    font-size: 0.85em;
  }
  .tagline {
    margin: 0 0 1em;
    max-width: 42em;
    color: var(--muted);
  }
  /* Standalone (§19 « Foundry autonome »): the top bar across the page, the
     navigation on its left, the screen on its right. The shell's language and
     colour pickers sit at the right of the top bar (--shell-room). */
  .standalone {
    max-width: none;
    margin: 0;
    padding: 0;
    min-height: 100vh;
    display: grid;
    grid-template-columns: 15.5em minmax(0, 1fr);
    grid-template-rows: auto auto 1fr;
    grid-template-areas: 'top top' 'nav status' 'nav main';
  }
  .standalone .top-bar {
    grid-area: top;
    box-sizing: border-box;
    min-height: 3.75em;
    padding: 0.6em calc(1.5em + var(--shell-room, 0em)) 0.6em 1.5em;
    border-bottom: 1px solid var(--line);
    background: var(--surface);
    flex-wrap: nowrap;
  }
  .standalone .brand {
    margin: 0 0.5em 0 0;
    font-size: 1.4em;
    white-space: nowrap;
    text-transform: none;
  }
  .brand.logo {
    display: flex;
    align-items: center;
    color: var(--ink);
    line-height: 0;
  }
  .brand.logo :global(svg) {
    display: block;
    height: 2.25rem;
    width: auto;
  }
  .standalone .team-space {
    grid-area: status;
    margin: 0;
    padding: 1em 1.5em 0;
  }
  .standalone .sidebar {
    grid-area: nav;
    border-right: 1px solid var(--line);
    background: var(--surface);
  }
  .standalone main {
    grid-area: main;
    min-width: 0;
    padding: 1em 1.5em 2em;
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
  @media (max-width: 760px) {
    .foundry {
      padding: 1em;
    }
    .standalone {
      padding: 0;
      grid-template-columns: minmax(0, 1fr);
      grid-template-rows: auto;
      grid-template-areas: 'top' 'nav' 'status' 'main';
      min-height: 0;
    }
    .standalone .top-bar {
      flex-wrap: wrap;
      padding: 0.6em 1em;
    }
    .standalone .sidebar {
      border-right: none;
      border-bottom: 1px solid var(--line);
    }
    .standalone .team-space,
    .standalone main {
      padding-left: 1em;
      padding-right: 1em;
    }
  }
</style>
