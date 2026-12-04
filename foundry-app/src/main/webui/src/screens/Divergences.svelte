<script>
  // The Contract vs traffic screen (PRD §19), zone by zone: the header (1),
  // the filters of the field-level divergences, breaking or not (2), the
  // divergences, each with its finding, impact and level (3; E2.9, E2.11), the
  // secondary source of each contract compared with its primary, never
  // changed (4), and the traffic no contract claims, each flow with its host
  // and the line that would bind it (5; E2.4). Foundry never writes that line
  // itself: the person adds it to her team folder, or sets the label in
  // Microcks. Every figure comes from the HTTP resources.
  // « Review » opens the divergence detail of an operation (zones 1 to 4): the
  // field-level differences, what the contract declares, what the traffic
  // shows and the traces that prove it. Below the divergences, the coverage of
  // each contract by its traffic, in both directions (3; E2.18). Each
  // divergence shows its follow-up by the team's mode and rules, and the detail
  // asks « Who is right? » (zone 5; E2.6, E2.10, E2.13): the update of the
  // contract opens in the preview of the contract correction.
  import { onMount, tick } from 'svelte';
  import { FOLLOW_UPS, contractUpdatePullRequestPath, followUpOf, replaced, stateText } from '../lib/followUp.js';
  import FollowUp from './divergences/FollowUp.svelte';
  import AuditCorrection from './AuditCorrection.svelte';
  import { COVERAGE, windowText } from '../lib/contractCoverage.js';
  import ContractCoverage from './divergences/ContractCoverage.svelte';
  import { BINDINGS, CONTRACT_SOURCES, comparisonText, mappableApis, mappingSnippet, secondarySources,
    sourceText } from '../lib/flows.js';
  import { FIELD_DIVERGENCES, FILTERS, declaredText, divergenceRows, fieldOf, filterCounts, filtered, findingText,
    impactText, levelText, observedText, operationImpactText, operations, placeText,
    traceText } from '../lib/divergences.js';

  let { api, label, labels = {}, onRefusal } = $props();

  let sources = $state(null);
  let bindings = $state(null);
  let coverage = $state(null);
  let mapping = $state(null);
  let chosen = $state(0);
  let snippet = $state(null);
  let divergences = $state(null);
  let filter = $state('all');
  let reviewed = $state(null);
  let detailHeading = $state(null);
  let followUps = $state(null);
  let update = $state(null);
  let apis = $derived(mappableApis(bindings));
  let secondaries = $derived(secondarySources(sources));
  let rows = $derived(divergenceRows(divergences));
  let counts = $derived(filterCounts(rows));
  let shown = $derived(filtered(rows, filter));
  let detail = $derived(operations(divergences).find(operation => operation.key === reviewed) ?? null);

  // Each zone loads alone: one that fails says so and leaves the others shown.
  function load() {
    const refused = error => onRefusal(error.message);
    api.ask(CONTRACT_SOURCES).then(answer => { sources = answer; }).catch(refused);
    api.ask(BINDINGS).then(answer => { bindings = answer; }).catch(refused);
    api.ask(FIELD_DIVERGENCES).then(answer => { divergences = answer; }).catch(refused);
    api.ask(COVERAGE).then(answer => { coverage = answer; }).catch(refused);
    api.ask(FOLLOW_UPS).then(answer => { followUps = answer; }).catch(refused);
  }

  async function review(row) {
    reviewed = `${row.api} ${row.operation}`;
    await tick();
    detailHeading?.focus();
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

  {#if update}
    <AuditCorrection {api} {label} {labels} preview={update} crumb={label('ui.followUp.crumb')}
      pullRequestPath={contractUpdatePullRequestPath(update)} onBack={() => (update = null)} />
  {:else if detail}
    <section id="divergence-detail" class="zone card" aria-labelledby="divergence-detail-title">
      <button type="button" class="link back" onclick={() => (reviewed = null)}>← {label('ui.divergence.back')}</button>
      <div class="heading detail-heading">
        <h3 id="divergence-detail-title" tabindex="-1" bind:this={detailHeading}>
          <span class="api">{detail.api}</span> <code class="operation">{detail.operation}</code>
        </h3>
        <span class="impact {detail.impact}">{operationImpactText(label, detail)}</span>
      </div>
      <p class="chips">
        <span class="chip">{label('ui.divergence.title')}</span>
        <span class="chip">{detail.source}</span>
        <span class="chip">{label('ui.divergence.calls', detail.calls)}</span>
        {#if detail.unreadCalls > 0}<span class="chip">{label('ui.divergence.unread', detail.unreadCalls)}</span>{/if}
        {#if detail.unlisted > 0}<span class="chip">{label('ui.divergence.unlisted', detail.unlisted)}</span>{/if}
        {#if detail.unnamedFields > 0}<span class="chip">{label('ui.divergence.unnamed', detail.unnamedFields)}</span>{/if}
      </p>

      <h4>{label('ui.divergence.differences')}</h4>
      <p class="intro">{label('ui.divergence.differences.intro')}</p>
      <div class="scroll">
        <table id="field-differences">
          <thead>
            <tr>
              <th scope="col">{label('ui.divergence.field')}</th>
              <th scope="col">{label('ui.divergence.contract')}</th>
              <th scope="col">{label('ui.divergence.traffic')}</th>
              <th scope="col">{label('ui.divergences.impact')}</th>
              <th scope="col">{label('ui.divergences.level')}</th>
              <th scope="col">{label('ui.divergence.rule')}</th>
              <th scope="col">{label('ui.followUp.column')}</th>
            </tr>
          </thead>
          <tbody>
            {#each detail.divergences as divergence, index (index)}
              <tr class={divergence.impact}>
                <td><code class="field">{placeText(divergence)}</code></td>
                <td class="declared">{declaredText(label, divergence.declared)}</td>
                <td class="observed">{observedText(label, divergence)}</td>
                <td class="impact {divergence.impact}">{impactText(label, divergence)}</td>
                <td class="level {divergence.level}">{levelText(label, divergence)}</td>
                <td><code class="rule">{divergence.rule}</code></td>
                <td class="follow-up">{stateText(label, followUpOf(followUps, detail, divergence))}</td>
              </tr>
            {/each}
          </tbody>
        </table>
      </div>

      <div class="columns">
        <section id="declared-contract" aria-labelledby="declared-contract-title">
          <h4 id="declared-contract-title">{label('ui.divergence.declaredContract')}</h4>
          <p class="intro">{label('ui.divergence.declaredContract.intro')}</p>
          <dl>
            {#each detail.divergences as divergence, index (index)}
              <dt><code>{placeText(divergence)}</code></dt>
              <dd>{declaredText(label, divergence.declared)}</dd>
            {/each}
          </dl>
        </section>
        <section id="observed-traffic" aria-labelledby="observed-traffic-title">
          <h4 id="observed-traffic-title">{label('ui.divergence.observedTraffic')}</h4>
          <p class="intro">{label('ui.divergence.observedTraffic.intro')}</p>
          <ul>
            {#each detail.divergences as divergence, index (index)}
              <li data-field={fieldOf(divergence)}>
                <code>{placeText(divergence)}</code>
                <span class="observed">{observedText(label, divergence)}</span>
                <span class="traces">
                  {#each divergence.evidence as trace (trace)}
                    <code class="trace" title={trace}>{traceText(trace)}</code>
                  {:else}
                    <span class="muted">{label('ui.divergence.evidence.none')}</span>
                  {/each}
                  {#if divergence.evidence.length > 0 && divergence.unlistedEvidence > 0}
                    <span class="muted">{label('ui.divergence.evidence.more', divergence.unlistedEvidence)}</span>
                  {/if}
                </span>
              </li>
            {/each}
          </ul>
        </section>
      </div>

      <FollowUp {api} {label} operation={detail} {followUps} onRefusal={onRefusal}
        onAnswered={answered => (followUps = replaced(followUps, answered))} onPreview={preview => (update = preview)} />
    </section>
  {:else}
  <section id="field-divergences" class="zone card" aria-labelledby="field-divergences-title">
    <h3 id="field-divergences-title">{label('ui.divergences.fields')}</h3>
    <p class="intro">{label('ui.divergences.fields.intro', divergences?.algorithm ?? '')}</p>
    <div id="divergence-filters" class="filters" role="group" aria-label={label('ui.divergences.filters')}>
      {#each FILTERS as choice (choice)}
        <button type="button" class="filter" aria-pressed={filter === choice} onclick={() => (filter = choice)}>
          {label(`ui.divergences.filter.${choice}`)} <span class="count">{counts[choice]}</span>
        </button>
      {/each}
    </div>
    {#if shown.length > 0}
      <div class="scroll">
        <table id="divergence-list">
          <thead>
            <tr>
              <th scope="col">{label('ui.divergences.api')}</th>
              <th scope="col">{label('ui.divergences.operation')}</th>
              <th scope="col">{label('ui.divergences.finding')}</th>
              <th scope="col">{label('ui.divergences.impact')}</th>
              <th scope="col">{label('ui.divergences.level')}</th>
              <th scope="col">{label('ui.followUp.column')}</th>
              <th scope="col"><span class="hidden">{label('ui.divergences.review')}</span></th>
            </tr>
          </thead>
          <tbody>
            {#each shown as row (row.key)}
              <tr class="divergence {row.divergence.impact}">
                <td class="api">{row.api}</td>
                <td>
                  <code class="operation">{row.operation}</code>
                  {#if row.unreadCalls > 0}
                    <span class="unread">{label('ui.divergence.unread', row.unreadCalls)}</span>
                  {/if}
                </td>
                <td class="finding">{findingText(label, row.divergence)}</td>
                <td class="impact {row.divergence.impact}">{impactText(label, row.divergence)}</td>
                <td class="level {row.divergence.level}">{levelText(label, row.divergence)}</td>
                <td class="follow-up">{stateText(label, followUpOf(followUps, row, row.divergence))}</td>
                <td class="actions">
                  <button type="button" class="link" aria-label={label('ui.divergences.reviewOf', row.operation, row.api)}
                    onclick={() => review(row)}>{label('ui.divergences.review')}</button>
                </td>
              </tr>
            {/each}
          </tbody>
        </table>
      </div>
    {:else if divergences}
      <p class="muted">{label('ui.divergences.none')}</p>
    {/if}
    {#each divergences?.unreached ?? [] as source (source)}
      <p class="muted unreached">{label('ui.divergences.unreached', source)}</p>
    {/each}
  </section>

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
  {/if}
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
  h4 {
    margin: 1.25em 0 0;
    font-size: 1em;
  }
  .filters {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em;
    margin-bottom: 0.75em;
  }
  .filter {
    font: inherit;
    font-size: 0.85em;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 999px;
    padding: 0.25em 0.8em;
    cursor: pointer;
  }
  .filter[aria-pressed='true'] {
    border-color: var(--primary);
    color: var(--primary);
    font-weight: 600;
  }
  .count {
    font-family: var(--mono);
  }
  .impact.breaking {
    color: var(--refused, #c9190b);
    font-weight: 600;
  }
  .impact.non-breaking {
    color: var(--ai);
  }
  .level.error {
    font-weight: 600;
  }
  .detail-heading {
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    gap: 0.5em 1em;
    margin: 0.5em 0 0.25em;
  }
  .detail-heading h3:focus {
    outline: none;
  }
  .chips {
    display: flex;
    flex-wrap: wrap;
    gap: 0.4em;
    margin: 0.25em 0 0;
  }
  .back {
    padding-left: 0;
  }
  .columns {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(18em, 1fr));
    gap: 0 2em;
  }
  dl {
    display: grid;
    grid-template-columns: max-content 1fr;
    gap: 0.4em 1em;
    margin: 0;
  }
  dd {
    margin: 0;
  }
  #observed-traffic ul {
    list-style: none;
    margin: 0;
    padding: 0;
  }
  #observed-traffic li {
    display: grid;
    gap: 0.2em;
    padding: 0.5em 0;
    border-bottom: 1px solid var(--line);
  }
  .traces {
    display: flex;
    flex-wrap: wrap;
    gap: 0.4em;
    align-items: baseline;
  }
  .unread {
    display: block;
    margin-top: 0.25rem;
    color: var(--muted);
    font-size: 0.8em;
  }
  .trace {
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0 0.4em;
  }
  .hidden {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip: rect(0 0 0 0);
  }
</style>
