<script>
  // The Sources screen (PRD §19, Sources), zone by zone: the header (1), the
  // traffic listener with its protocols, the team token masked, the body
  // attributes it reads, its reception report and the candidate examples each
  // API received (3; E2.1, E2.2, E2.3, E2.7), and the configuration of a
  // standard Collector (4), and the import of a HAR file a browser recorded
  // (3; E2.17), its credentials masked by the person first, and the contracts
  // with their primary and secondary source and their traffic mapping (2;
  // E2.4), and the repositories of the team space with their forge and the
  // access Foundry has to them (5): the ones its settings name and an
  // administrator bound to it, nothing else (E5.3, §11 Isolation).
  // Every figure comes from the HTTP resources.
  import { onMount } from 'svelte';
  import { forgeName, repositoryOption } from '../lib/context.js';
  import { MINE, filtered, filters, ownership } from '../lib/ownership.js';
  import { CANDIDATES, TRAFFIC, aliases, candidatesText, collectorConfiguration, harReport, importHar,
    receptionReport, receptionStatus } from '../lib/sources.js';

  let { api, label, onOpened, onRefusal, onClear } = $props();
  import PathPatterns from './PathPatterns.svelte';
  import SourceContracts from './SourceContracts.svelte';

  let listener = $state(null);
  let candidates = $state(null);
  let opening = $state(null);
  let filter = $state(MINE);
  let shown = $derived(filtered(candidates?.apis ?? [], filter));
  let status = $derived(receptionStatus(label, listener));
  let harFile = $state(null);
  let harImporting = $state(false);
  let harImported = $state(null);
  let repositories = $state(null);

  async function load() {
    listener = await api.ask(TRAFFIC);
    candidates = await api.ask(CANDIDATES);
  }

  async function loadRepositories() {
    try {
      repositories = (await api.ask('/api/team-folder')).repositories;
    } catch (error) {
      onRefusal(error.message);
    }
  }

  async function open(candidate) {
    opening = `${candidate.apiName} ${candidate.apiVersion}`;
    try {
      onOpened(await api.post(CANDIDATES, { apiName: candidate.apiName, apiVersion: candidate.apiVersion }));
      onClear();
    } catch (error) {
      onRefusal(error.message);
    } finally {
      opening = null;
    }
  }

  async function importFile(event) {
    event.preventDefault();
    harImporting = true;
    harImported = null;
    try {
      harImported = await importHar(api, harFile);
      onClear();
      await load();
    } catch (error) {
      onRefusal(error.message);
    } finally {
      harImporting = false;
    }
  }

  onMount(() => {
    loadRepositories();
    return load().catch(error => onRefusal(error.message));
  });
</script>

<section id="sources" class="sources" aria-label={label('ui.tab.sources')}>
  <header class="zone heading">
    <h2>{label('ui.sources.title')}</h2>
    <p>{label('ui.sources.intro')}</p>
  </header>

  <SourceContracts {api} {label} {onRefusal} />

  <PathPatterns {api} {label} {onRefusal} {onClear} />

  <div class="columns">
    <section id="traffic-listener" class="zone card" aria-labelledby="traffic-listener-title">
      <h3 id="traffic-listener-title">{label('ui.sources.listener')}</h3>
      <p id="reception-status" class="status {status.kind}" role="status"><span class="dot" aria-hidden="true"></span>
        {status.text}</p>
      <ul class="protocols">
        {#each listener?.protocols ?? [] as protocol (protocol.name)}
          <li>
            <label>
              <input type="checkbox" checked={protocol.received} disabled />
              <span class="protocol-name">{label(`ui.sources.protocol.${protocol.name}`)}</span>
            </label>
            <code class="address">{protocol.address}</code>
          </li>
        {/each}
      </ul>

      <h4>{label('ui.sources.token')}</h4>
      <p class="token">
        <code id="team-token">{listener?.maskedToken ?? label('ui.sources.noToken')}</code>
        <button type="button" class="secondary" disabled title={label('ui.sources.rotateByAdministrator')}>
          {label('ui.sources.rotate')}</button>
      </p>

      <h4>{label('ui.sources.bodyAttributes')}</h4>
      <p class="attributes"><code>http.request.body.content</code>, <code>http.response.body.content</code></p>
      {#if listener && aliases(listener).length > 0}
        <p id="aliases" class="aliases">{label('ui.sources.aliases')}
          {#each aliases(listener) as alias, index (alias)}{#if index > 0}, {/if}<code>{alias}</code>{/each}</p>
      {/if}

      <h4>{label('ui.sources.reception')}</h4>
      <p id="reception-report" class="report">{listener ? receptionReport(label, listener) : '—'}</p>

      <h4>{label('ui.sources.har')}</h4>
      <form id="har-import" class="har" onsubmit={importFile}>
        <p class="har-intro">{label('ui.sources.har.intro')}</p>
        <p id="har-masking" class="masking" role="note">{label('ui.sources.har.masking')}</p>
        <span class="har-file">{label('ui.sources.har.file')}</span>
        <span class="har-pick">
          <label class="secondary pick">{label('ui.sources.har.choose')}
            <input id="har-file" type="file" accept=".har,.json,.gz,application/json"
              onchange={event => { harFile = event.currentTarget.files?.[0] ?? null; harImported = null; }} />
          </label>
          <code id="har-name">{harFile?.name ?? label('ui.sources.har.none')}</code>
        </span>
        <button type="submit" class="primary" disabled={!harFile || harImporting}>
          {harImporting ? label('ui.sources.har.importing') : label('ui.sources.har.import')}</button>
        {#if harImported}
          <p id="har-report" class="report" role="status">{harReport(label, harImported)}</p>
        {/if}
      </form>

      <h4>{label('ui.sources.candidates')}</h4>
      {#if candidates}
      <label class="filter">{label('ui.ownership.filter')}
        <select id="candidates-filter" bind:value={filter}>
          {#each filters(label, candidates.apis) as option (option.value)}
            <option value={option.value}>{option.text}</option>
          {/each}
        </select>
      </label>
      <ul id="traffic-candidates" class="candidates">
        {#each shown as candidate (`${candidate.apiName} ${candidate.apiVersion}`)}
          {@const owned = ownership(label, candidate)}
          <li class="candidate">
            <span class="api-cell"><span class="chip">REST</span><span class="api">{candidate.apiName}
              {candidate.apiVersion}</span></span>
            <span class="count">{candidatesText(label, candidate)}</span>
            {#if owned.chip}
              <span class="{owned.kind === 'common' ? 'common' : 'other'} ownership" role="note"
                title={owned.title}>{owned.chip}</span>
            {/if}
            <button type="button" class="primary" disabled={opening !== null || !candidate.changeable}
              title={owned.kind === 'other' || owned.kind === 'unknown' ? owned.title : ''}
              aria-label={label('ui.sources.openCandidatesOf', `${candidate.apiName} ${candidate.apiVersion}`)}
              onclick={() => open(candidate)}>{label('ui.sources.openCandidates')}</button>
          </li>
        {:else}
          <li class="empty">{candidates.apis.length > 0 ? label('ui.ownership.none')
            : label('ui.sources.noCandidate')}</li>
        {/each}
      </ul>
      {/if}
    </section>

    <section id="collector-configuration" class="zone card" aria-labelledby="collector-title">
      <h3 id="collector-title">{label('ui.sources.collector')}</h3>
      <p>{label('ui.sources.collector.intro')}</p>
      <pre class="configuration"><code>{collectorConfiguration(listener?.endpoint ?? '')}</code></pre>
      <h4>{label('ui.sources.guardrails')}</h4>
      <label class="guardrail">
        <input type="checkbox" checked disabled />
        {label('ui.sources.guardrail.serverSpans')}
      </label>
    </section>
  </div>

  <section id="repositories" class="zone card repositories" aria-labelledby="repositories-title">
    <h3 id="repositories-title">{label('ui.sources.repositories')}</h3>
    <p class="intro">{label('ui.sources.repositories.intro')}</p>
    {#if repositories}
      <table aria-labelledby="repositories-title">
        <thead>
          <tr>
            <th scope="col">{label('ui.sources.repositories.provider')}</th>
            <th scope="col">{label('ui.sources.repositories.access')}</th>
            <th scope="col">{label('ui.sources.repositories.repository')}</th>
          </tr>
        </thead>
        <tbody>
          {#each repositories as repository (repositoryOption(repository))}
            <tr class="repository">
              <td class="provider">{forgeName(repository.forge)}</td>
              <td class="access"><span class="granted">&#10003; {label('ui.sources.repositories.readWrite')}</span></td>
              <td><code>{repository.name}</code></td>
            </tr>
          {:else}
            <tr><td colspan="3" class="empty">{label('ui.sources.repositories.none')}</td></tr>
          {/each}
        </tbody>
      </table>
    {/if}
  </section>
</section>

<style>
  h2, h3, h4 {
    margin: 0;
  }
  code, pre {
    font-family: var(--mono);
    font-size: 0.9em;
  }
  .heading {
    margin-bottom: 1em;
  }
  .heading h2 {
    font-size: 1.3em;
  }
  .heading p {
    margin: 0.15em 0 0;
  }
  .columns {
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(0, 1.1fr);
    gap: 1em;
    align-items: start;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1.25em 1.25em 1.5em;
    min-width: 0;
  }
  .card h3 {
    font-size: 1.25em;
    margin-bottom: 0.5em;
  }
  .card h4 {
    margin: 1.25em 0 0.4em;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--muted);
  }
  .status {
    margin: 0 0 0.75em;
    font-weight: 600;
    display: flex;
    align-items: center;
    gap: 0.5em;
  }
  .status .dot {
    width: 0.5em;
    height: 0.5em;
    border-radius: 50%;
    background: currentColor;
  }
  .status.receiving {
    color: var(--rejected);
  }
  .status.waiting {
    color: var(--muted);
  }
  .status.off {
    color: var(--muted);
  }
  .status.off .dot {
    background: transparent;
    border: 0.125em solid currentColor;
  }
  .protocols {
    list-style: none;
    margin: 0;
    padding: 0;
    display: grid;
    gap: 0.6em;
  }
  .protocols label, .guardrail {
    display: flex;
    align-items: center;
    gap: 0.6em;
  }
  input[type='checkbox'] {
    width: 1em;
    height: 1em;
    margin: 0;
    accent-color: var(--primary);
  }
  .address {
    display: block;
    margin-left: 1.6em;
    color: var(--muted);
  }
  .token {
    display: flex;
    align-items: center;
    gap: 0.6em;
    margin: 0;
  }
  button {
    font: inherit;
    font-weight: 600;
    border-radius: 4px;
    padding: 0.4em 0.9em;
    cursor: pointer;
  }
  .secondary {
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--line);
    font-size: 0.85em;
  }
  .secondary:disabled {
    color: var(--muted);
    cursor: default;
  }
  .primary {
    color: var(--primary-ink);
    background: var(--primary);
    border: 1px solid var(--primary);
    font-size: 0.85em;
  }
  .primary:disabled {
    opacity: 0.7;
    cursor: default;
  }
  .attributes, .aliases, .report {
    margin: 0 0 0.3em;
  }
  .aliases {
    font-size: 0.85em;
    color: var(--muted);
  }
  .aliases code {
    color: var(--ink);
  }
  .candidates {
    list-style: none;
    margin: 0;
    padding: 0;
    display: grid;
    gap: 0.6em;
  }
  .candidate {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.4em 0.75em;
  }
  .candidate .count {
    color: var(--muted);
    font-size: 0.9em;
  }
  .api-cell {
    white-space: nowrap;
  }
  .chip {
    background: var(--rest);
    color: var(--on-chip);
    font-family: var(--mono);
    font-size: 0.8em;
    font-weight: 600;
    padding: 0.3em 0.45em;
    border-radius: 3px 0 0 3px;
  }
  .api {
    background: var(--soft);
    font-family: var(--mono);
    font-size: 0.8em;
    padding: 0.3em 0.45em;
    border-radius: 0 3px 3px 0;
  }
  .filter {
    display: block;
    margin: 0.3em 0 0.5em;
    font-size: 0.9em;
  }
  .other {
    font-size: 0.8em;
    color: var(--muted);
    border: 1px solid var(--line);
    border-radius: 999px;
    padding: 0.1em 0.6em;
  }
  .common {
    font-size: 0.8em;
    color: var(--ai);
    border: 1px dashed var(--ai);
    border-radius: 999px;
    padding: 0.1em 0.6em;
  }
  .empty {
    color: var(--muted);
  }
  .har {
    display: grid;
    gap: 0.5em;
    justify-items: start;
  }
  .har p {
    margin: 0;
  }
  .har-intro {
    font-size: 0.9em;
  }
  .masking {
    font-size: 0.85em;
    color: var(--ai);
    border-left: 0.2em solid var(--ai);
    padding-left: 0.6em;
  }
  .har-file {
    font-size: 0.9em;
  }
  .har-pick {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.6em;
    max-width: 100%;
  }
  .pick {
    display: inline-block;
    font-weight: 600;
    border-radius: 4px;
    padding: 0.4em 0.9em;
    cursor: pointer;
  }
  .pick:focus-within {
    outline: 2px solid var(--primary);
    outline-offset: 2px;
  }
  .pick input {
    position: absolute;
    width: 1px;
    height: 1px;
    opacity: 0;
    overflow: hidden;
  }
  #har-name {
    color: var(--muted);
    overflow-wrap: anywhere;
  }
  .configuration {
    margin: 0.75em 0 0;
    padding: 0.9em 1em;
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 6px;
    overflow-x: auto;
    line-height: 1.55;
  }
  .repositories {
    margin-top: 1em;
  }
  .repositories .intro {
    margin: 0 0 0.75em;
    color: var(--muted);
    font-size: 0.95em;
  }
  .repositories table {
    width: 100%;
    border-collapse: collapse;
  }
  .repositories th {
    text-align: left;
    padding: 0.5em 0.75em;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--muted);
    border-bottom: 1px solid var(--line);
  }
  .repositories td {
    padding: 0.7em 0.75em;
    border-bottom: 1px solid var(--line);
    overflow-wrap: anywhere;
  }
  .granted {
    color: var(--accepted);
    font-weight: 600;
  }
  @media (max-width: 760px) {
    .columns {
      grid-template-columns: minmax(0, 1fr);
    }
  }
</style>
