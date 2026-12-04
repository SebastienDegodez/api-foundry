<script>
  // The Contract vs traffic screen (PRD §19), zone by zone: the header (1),
  // the secondary source of each contract compared with its primary, never
  // changed (4), and the traffic no contract claims, each flow with its host
  // and the line that would bind it (5; E2.4). Foundry never writes that line
  // itself: the person adds it to her team folder, or sets the label in
  // Microcks. Below the divergences, the coverage of each contract by its
  // traffic, in both directions (3; E2.18). Every figure comes from the HTTP
  // resources.
  import { onMount, tick } from 'svelte';
  import { COVERAGE, windowText } from '../lib/contractCoverage.js';
  import ContractCoverage from './divergences/ContractCoverage.svelte';
  import { BINDINGS, CONTRACT_SOURCES, comparisonText, mappableApis, mappingSnippet, secondarySources,
    sourceText } from '../lib/flows.js';

  let { api, label, onRefusal } = $props();

  let sources = $state(null);
  let bindings = $state(null);
  let coverage = $state(null);
  let mapping = $state(null);
  let chosen = $state(0);
  let snippet = $state(null);
  let apis = $derived(mappableApis(bindings));
  let secondaries = $derived(secondarySources(sources));

  // Each zone loads alone: one that fails says so and leaves the others shown.
  function load() {
    const refused = error => onRefusal(error.message);
    api.ask(CONTRACT_SOURCES).then(answer => { sources = answer; }).catch(refused);
    api.ask(BINDINGS).then(answer => { bindings = answer; }).catch(refused);
    api.ask(COVERAGE).then(answer => { coverage = answer; }).catch(refused);
  }

  async function addMapping(service) {
    mapping = mapping === service ? null : service;
    chosen = 0;
    await tick();
    snippet?.focus();
  }

  onMount(load);
</script>

<section id="divergences" class="divergences" aria-label={label('ui.tab.divergences')}>
  <header class="zone heading">
    <h2>{label('ui.divergences.title')}</h2>
    <p>{label('ui.divergences.intro')}</p>
  </header>

  <section id="contract-coverage" class="zone card" aria-labelledby="contract-coverage-title">
    <h3 id="contract-coverage-title">{label('ui.coverage.traffic.title')}</h3>
    {#if coverage}<p class="intro">{label('ui.coverage.traffic.intro', windowText(label, coverage))}</p>{/if}
    <div class="scroll">
      <ContractCoverage {coverage} {label} />
    </div>
  </section>

  <section id="secondary-sources" class="zone card" aria-labelledby="secondary-sources-title">
    <h3 id="secondary-sources-title">{label('ui.divergences.secondary')}</h3>
    <p class="intro">{label('ui.divergences.secondary.intro')}</p>
    <ul class="secondaries">
      {#each secondaries as source (`${source.apiName} ${source.apiVersion}`)}
        <li data-api={`${source.apiName} ${source.apiVersion}`}>
          <span class="api">{source.apiName} {source.apiVersion}</span>
          <span class="chip">{sourceText(source.secondary)}</span>
          <span class="against">{label('ui.divergences.against', sourceText(source.primary))}</span>
          <span class="comparison {source.comparison}">{comparisonText(label, source)}</span>
        </li>
      {:else}
        {#if sources}<li class="muted">{label('ui.divergences.secondary.none')}</li>{/if}
      {/each}
    </ul>
  </section>

  <section id="unmatched-traffic" class="zone card" aria-labelledby="unmatched-traffic-title">
    <h3 id="unmatched-traffic-title">{label('ui.divergences.unmatched')}</h3>
    <p class="intro">{label('ui.divergences.unmatched.intro')}</p>
    {#if bindings && bindings.unmatched.length > 0}
      <div class="scroll">
        <table>
          <thead>
            <tr>
              <th scope="col">{label('ui.divergences.service')}</th>
              <th scope="col">{label('ui.divergences.host')}</th>
              <th scope="col" class="number">{label('ui.divergences.exchanges')}</th>
              <th scope="col"><span class="hidden">{label('ui.divergences.addMapping')}</span></th>
            </tr>
          </thead>
          <tbody>
            {#each bindings.unmatched as flow (flow.service)}
              <tr class="flow" data-service={flow.service}>
                <td>
                  <code class="service">{flow.service}</code>
                  {#if flow.unknownApi}
                    <span class="unknown-api">{label('ui.divergences.unknownApi', flow.unknownApi)}</span>
                  {/if}
                </td>
                <td><code class="host">{flow.host ?? '—'}</code></td>
                <td class="number">{flow.exchanges}</td>
                <td class="actions">
                  <button type="button" class="link" aria-expanded={mapping === flow.service}
                    aria-label={label('ui.divergences.addMappingOf', flow.service)} disabled={apis.length === 0}
                    onclick={() => addMapping(flow.service)}>{label('ui.divergences.addMapping')}</button>
                </td>
              </tr>
              {#if mapping === flow.service && apis.length > 0}
                <tr class="mapping">
                  <td colspan="4">
                    <label for="mapping-api">{label('ui.divergences.mappingFor', flow.service)}</label>
                    <select id="mapping-api" bind:value={chosen}>
                      {#each apis as candidate, index (`${candidate.name} ${candidate.version}`)}
                        <option value={index}>{candidate.name} {candidate.version}</option>
                      {/each}
                    </select>
                    <pre id="mapping-snippet" tabindex="-1" bind:this={snippet}><code>{mappingSnippet(flow.service,
                      apis[chosen])}</code></pre>
                    <p class="hint">{label('ui.divergences.mappingHint', flow.service)}</p>
                  </td>
                </tr>
              {/if}
            {/each}
          </tbody>
        </table>
      </div>
      {#if bindings.unlisted > 0}
        <p id="unmatched-unlisted" class="muted">{label('ui.divergences.unlisted', bindings.unlisted)}</p>
      {/if}
    {:else if bindings}
      <p class="muted">{label('ui.divergences.unmatched.none')}</p>
    {/if}
  </section>
</section>

<style>
  h2, h3 {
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
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1.25em 1.25em 1.5em;
    margin-bottom: 1em;
    min-width: 0;
  }
  .card h3 {
    font-size: 1.25em;
  }
  .intro {
    margin: 0.35em 0 0.75em;
    color: var(--muted);
    font-size: 0.9em;
  }
  .secondaries {
    list-style: none;
    margin: 0;
    padding: 0;
    display: grid;
    gap: 0.5em;
  }
  .secondaries li {
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    gap: 0.3em 0.8em;
    padding: 0.5em 0;
    border-bottom: 1px solid var(--line);
  }
  .api {
    font-weight: 600;
  }
  .chip {
    font-family: var(--mono);
    font-size: 0.8em;
    border: 1px solid var(--line);
    border-radius: 999px;
    padding: 0.1em 0.6em;
  }
  .against {
    color: var(--muted);
    font-size: 0.9em;
  }
  .comparison.differs {
    color: var(--ai);
    font-weight: 600;
  }
  .comparison.in-sync {
    color: var(--accepted);
  }
  .comparison.not-compared, .muted {
    color: var(--muted);
  }
  .scroll {
    overflow-x: auto;
  }
  table {
    width: 100%;
    border-collapse: collapse;
  }
  th {
    text-align: left;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0.6em 0.75em;
    border-bottom: 1px solid var(--line);
  }
  td {
    padding: 0.7em 0.75em;
    border-bottom: 1px solid var(--line);
    vertical-align: top;
  }
  .number {
    text-align: right;
  }
  .actions {
    text-align: right;
    white-space: nowrap;
  }
  .service {
    overflow-wrap: anywhere;
  }
  .unknown-api {
    display: block;
    margin-top: 0.25rem;
    color: var(--ai);
    font-size: 0.85em;
  }
  button.link {
    font: inherit;
    font-weight: 600;
    font-size: 0.85em;
    color: var(--primary);
    background: none;
    border: none;
    padding: 0.35em 0.5em;
    cursor: pointer;
  }
  button:disabled {
    cursor: not-allowed;
    opacity: 0.6;
  }
  .mapping label {
    display: block;
    font-size: 0.85em;
    font-weight: 600;
    margin-bottom: 0.3em;
  }
  .mapping select {
    font: inherit;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0.3em 0.5em;
  }
  .mapping pre {
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0.75em 1em;
    margin: 0.75em 0 0.4em;
    overflow-x: auto;
  }
  .hint {
    margin: 0;
    color: var(--muted);
    font-size: 0.85em;
  }
  .hidden {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip: rect(0 0 0 0);
  }
</style>
