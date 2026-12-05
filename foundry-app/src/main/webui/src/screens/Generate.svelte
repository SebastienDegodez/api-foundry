<script>
  // The Generate screen (PRD §19, Générer): what each kind of result needs
  // (zone 2) and the protocols (zone 3, E1.11); pick a contract from a file or
  // among the APIs imported in Microcks (zone 4), attach Gherkin scenarios,
  // each read against that contract before it is sent (zone 5, E1.3), the
  // techniques (zone 6), see the same run as a pipeline command (zone 7) and
  // generate the proposal: from the scenarios when some are sent.
  // Every API of Microcks is listed, each with its owner (API ownership rule):
  // the filter shows the team's own first; another team's API is read only.
  // « Contract from traffic » (zone 1, E2.4) consolidates an OpenAPI from the
  // traffic of a flow without contract: previewed with its checks, then
  // downloaded as previewed. An API the search of the top bar found (picked)
  // is chosen as soon as Microcks listed it, among all its APIs.
  // « Regenerate AI » sends the same generation asking the AI again about every
  // gap instead of taking again what it already wrote (E1.7, 2nd sentence); the
  // proposal created carries how to send it again, for the Review screen.
  import { untrack } from 'svelte';
  import { ALL, MINE, filtered, filters, ownership } from '../lib/ownership.js';
  import { BINDINGS } from '../lib/flows.js';
  import { checkRows, downloadable, filePath, operationRows, previewPath, toConfirmRows, unmatchedFlows, unreadRows }
    from '../lib/trafficContract.js';
  import { contractSummary } from '../lib/contractSummary.js';
  import { needRows, protocolRows } from '../lib/generationNeeds.js';
  import { SCENARIO_CHECK, SCENARIO_GENERATION, accepted, attach, checkForm, describeFile, generationForm as scenarioForm,
    refused, sent } from '../lib/scenarioFiles.js';
  import { regeneration, withAiRegeneration } from '../lib/aiRegeneration.js';

  let { api, label, labels, settings, picked = null, onGenerated, onRefusal, onClear } = $props();

  const TECHNIQUES = [
    { code: 'nominal', checked: true },
    { code: 'declared-error', checked: true },
    { code: 'boundary-values', checked: false },
    { code: 'equivalence-partitions', checked: false },
    { code: 'state-transitions', checked: false }
  ];

  let contractInput = $state(null);
  let contractFile = $state(null);
  let microcksApis = $state([]);
  let microcksRefusal = $state(null);
  let microcksStatus = $derived(microcksRefusal === null ? '' : (microcksRefusal || label('ui.microcks.unavailable')));
  let chosenApi = $state(null);
  let chosenIndex = $state('');
  let filter = $state(MINE);
  let shownApis = $derived(filtered(microcksApis, filter));
  let chosenOwnership = $derived(chosenApi ? ownership(label, chosenApi) : null);
  let changeable = $derived(!chosenApi || chosenApi.changeable);
  let described = $state(null);
  let overview = $derived(contractSummary(label, described));
  let ready = $state(false);
  let techniques = $state(TECHNIQUES.map(technique => ({ ...technique })));
  let kind = $state('contract-examples');
  let flows = $state([]);
  let flowsRead = $state(false);
  let flow = $state('');
  let trafficPreview = $state(null);
  let operations = $derived(operationRows(label, trafficPreview?.contract));
  let pending = $derived(toConfirmRows(label, trafficPreview?.contract));
  let trafficChecks = $derived(checkRows(label, trafficPreview?.checks));
  let unread = $derived(unreadRows(label, trafficPreview?.contract));
  let needs = $derived(needRows(label));
  let protocols = $derived(protocolRows(label));
  let featuresInput = $state(null);
  let scenarioFiles = $state([]);
  let scenariosSent = $derived(sent(scenarioFiles));
  let checking = $derived(scenarioFiles.some(entry => entry.state === 'checking'));

  let pipelineCommand = $derived([
    'foundry generate',
    `  --contract ${chosenApi ? `microcks:"${chosenApi.name}:${chosenApi.version}"` : (contractFile?.name ?? '<file>')}`,
    ...techniques.filter(technique => technique.checked).map(technique => `  --technique ${technique.code}`),
    '  --out zip'
  ].join(' \\\n'));

  function describe(contract) {
    described = contract;
    ready = true;
    onClear();
    scenarioFiles = scenarioFiles.map(entry => (entry.reason === 'TooManyScenarioFiles' ? entry
      : { ...entry, state: 'checking' }));
    startChecks();
  }

  // Each check carries its own number: only the answer of the latest check of
  // a file replaces it, never one sent for an earlier contract.
  let checks = 0;
  function startChecks() {
    scenarioFiles = scenarioFiles.map(entry => (entry.state === 'checking' ? { ...entry, check: ++checks } : entry));
    scenarioFiles.filter(entry => entry.state === 'checking').forEach(checkScenarioFile);
  }

  // Each file read against the chosen contract.
  async function checkScenarioFile(entry) {
    let checked;
    try {
      checked = accepted(entry, await api.form(SCENARIO_CHECK, checkForm(chosenApi, contractFile, entry)));
    } catch (error) {
      checked = refused(entry, error);
    }
    scenarioFiles = scenarioFiles.map(current => (current.check === entry.check ? checked : current));
  }

  function attachScenarioFiles() {
    scenarioFiles = attach(scenarioFiles, featuresInput.files);
    featuresInput.value = '';
    startChecks();
  }

  function refuse(error) {
    described = null;
    onRefusal(error.message);
  }

  async function loadFile() {
    ready = false;
    chosenApi = null;
    chosenIndex = '';
    contractFile = contractInput.files[0] ?? null;
    if (!contractFile) {
      described = null;
      return;
    }
    const form = new FormData();
    form.append('contract', contractFile);
    try {
      describe(await api.form('/api/contracts', form));
    } catch (error) {
      refuse(error);
    }
  }

  // Its own status line, never the refusal line: a Microcks that does not
  // answer leaves the file usable and hides no other message.
  async function listMicrocksApis() {
    try {
      microcksApis = await api.ask('/api/microcks/apis');
      microcksRefusal = null;
    } catch (unavailable) {
      microcksRefusal = unavailable.message ?? '';
    }
  }

  async function chooseMicrocksApi() {
    ready = false;
    chosenApi = shownApis[Number(chosenIndex)] ?? null;
    if (chosenIndex === '' || !chosenApi) {
      chosenApi = null;
      described = null;
      return;
    }
    if (contractInput) {
      contractInput.value = '';
    }
    contractFile = null;
    try {
      describe(await api.ask(
        `/api/microcks/apis/${encodeURIComponent(chosenApi.name)}/${encodeURIComponent(chosenApi.version)}`));
    } catch (error) {
      refuse(error);
    }
  }

  function generationForm() {
    const form = new FormData();
    if (chosenApi) {
      form.append('name', chosenApi.name);
      form.append('version', chosenApi.version);
    } else {
      form.append('contract', contractFile);
    }
    techniques.filter(technique => technique.checked).forEach(technique => form.append('technique', technique.code));
    return form;
  }

  // Both buttons wait for the answer: a double click never sends two
  // generations, nor pays the AI twice.
  let generating = $state(false);

  async function generate(regenerateAi = false) {
    if (generating) {
      return;
    }
    generating = true;
    try {
      if (scenariosSent.length > 0) {
        onGenerated((await api.form(SCENARIO_GENERATION, scenarioForm(chosenApi, contractFile, scenarioFiles))).proposal);
        return;
      }
      const path = chosenApi ? '/api/proposals/microcks' : '/api/proposals';
      const form = generationForm();
      const created = await api.form(path, regenerateAi ? withAiRegeneration(form) : form);
      onGenerated(created, regeneration(created.proposalId, api.form, path, form));
    } catch (error) {
      onRefusal(error.message);
    } finally {
      generating = false;
    }
  }

  // Each kind is a card holding a radio named by the title of the card.
  async function chooseKind(chosen) {
    if (kind === chosen && (chosen !== 'traffic-contract' || flowsRead)) {
      return;
    }
    kind = chosen;
    if (kind !== 'traffic-contract' || flowsRead) {
      return;
    }
    try {
      flows = unmatchedFlows(await api.ask(BINDINGS));
      flowsRead = true;
    } catch (error) {
      onRefusal(error.message);
    }
  }

  async function previewTrafficContract() {
    trafficPreview = null;
    try {
      trafficPreview = await api.ask(previewPath(flow));
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }

  $effect(() => {
    if (Object.keys(labels).length > 0) {
      listMicrocksApis();
    }
  });

  let handled = null;
  $effect(() => {
    const wanted = picked;
    const listed = microcksApis;
    if (!wanted || wanted === handled || listed.length === 0) {
      return;
    }
    handled = wanted;
    untrack(() => {
      const index = filtered(listed, ALL)
        .findIndex(found => found.name === wanted.name && found.version === wanted.version);
      if (index >= 0) {
        kind = 'contract-examples';
        filter = ALL;
        chosenIndex = String(index);
        chooseMicrocksApi();
      }
    });
  });
</script>

<section class="generate" aria-labelledby="generate-heading">
  <header class="intro">
    <h2 id="generate-heading">{label('ui.generate.heading')}</h2>
    <p>{label('ui.generate.intro')}</p>
  </header>

  <div class="kinds" role="radiogroup" aria-label={label('ui.generate.kinds')}>
    <!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
    <div class="kind" class:selected={kind === 'contract-examples'} onclick={() => chooseKind('contract-examples')}>
      <span class="kind-name">
        <input type="radio" name="kind" value="contract-examples" checked={kind === 'contract-examples'} aria-labelledby="kind-contract-examples"
          onchange={() => chooseKind('contract-examples')}>
        <span id="kind-contract-examples">{label('ui.generate.contractExamples')}</span>
      </span>
      <span class="line"><strong>{label('ui.generate.from')}</strong> {label('ui.generate.contractExamples.from')}</span>
      <span class="line"><strong>{label('ui.generate.gives')}</strong> {label('ui.generate.contractExamples.gives')}</span>
      <span class="chip">{label('ui.generate.noAi')}</span>
    </div>
    <!-- svelte-ignore a11y_click_events_have_key_events, a11y_no_static_element_interactions -->
    <div class="kind" class:selected={kind === 'traffic-contract'} onclick={() => chooseKind('traffic-contract')}>
      <span class="kind-name">
        <input type="radio" name="kind" value="traffic-contract" checked={kind === 'traffic-contract'} aria-labelledby="kind-traffic-contract"
          onchange={() => chooseKind('traffic-contract')}>
        <span id="kind-traffic-contract">{label('ui.generate.trafficContract')}</span>
      </span>
      <span class="line"><strong>{label('ui.generate.from')}</strong> {label('ui.generate.trafficContract.from')}</span>
      <span class="line"><strong>{label('ui.generate.gives')}</strong> {label('ui.generate.trafficContract.gives')}</span>
      <span class="chip">{label('ui.generate.noAi')}</span>
    </div>
  </div>

  <section id="generation-needs" class="card zone" aria-labelledby="generation-needs-title">
    <h3 id="generation-needs-title">{label('ui.generate.needs')}</h3>
    <div class="table-scroll">
      <table class="zone-table">
        <thead>
          <tr>
            <th>{label('ui.generate.needs.result')}</th>
            <th>{label('ui.generate.needs.contract')}</th>
            <th>{label('ui.generate.needs.gherkin')}</th>
            <th>{label('ui.generate.needs.traffic')}</th>
            <th>{label('ui.generate.needs.ai')}</th>
            <th>{label('ui.generate.needs.where')}</th>
          </tr>
        </thead>
        <tbody>
          {#each needs as need (need.key)}
            <tr data-result={need.key}>
              <td>{need.result}</td>
              {#each need.cells as cell, index (index)}
                <td>{cell}</td>
              {/each}
              <td>{need.goes}</td>
            </tr>
          {/each}
        </tbody>
      </table>
    </div>
  </section>

  <section id="protocols" class="protocols" aria-labelledby="protocols-title">
    <h3 id="protocols-title">{label('ui.generate.protocols')}</h3>
    <p class="rule">{label('ui.generate.protocols.rule')}</p>
    <div class="card zone table-scroll">
      <table class="zone-table">
        <thead>
          <tr>
            <th>{label('ui.generate.protocols.protocol')}</th>
            <th>{label('ui.generate.protocols.contract')}</th>
            <th>{label('ui.generate.protocols.fromContract')}</th>
            <th>{label('ui.generate.protocols.fromTraffic')}</th>
            <th>{label('ui.generate.protocols.workflows')}</th>
            <th>{label('ui.generate.protocols.phase')}</th>
          </tr>
        </thead>
        <tbody>
          {#each protocols as row (row.protocol)}
            <tr data-protocol={row.tone}>
              <td class="protocol-cell"><span class="protocol {row.tone}">{row.protocol}</span>
                <code class="api">{row.api}</code></td>
              <td>{row.contract}</td>
              {#each [row.fromContract, row.fromTraffic] as capacity, index (index)}
                <td>
                  <span class:yes={capacity.yes} class:aside={!capacity.yes}>{capacity.yes ? `✓\u00a0${capacity.text}` : capacity.text}</span>
                  {#if capacity.detail}<span class="detail">{capacity.detail}</span>{/if}
                </td>
              {/each}
              <td>{row.workflows}</td>
              <td><span class="phase" class:later={row.later}>{row.phase}</span></td>
            </tr>
          {/each}
        </tbody>
      </table>
    </div>
    <p class="footnote">{label('ui.generate.protocols.mcp')}</p>
  </section>

  {#if kind === 'traffic-contract'}
  <div class="settings-heading">
    <h3>{label('ui.trafficContract.settings')}</h3>
    <div class="actions">
      <button id="traffic-preview" type="button" class="secondary" disabled={!flow} onclick={previewTrafficContract}>
        {label('ui.trafficContract.preview')}
      </button>
      {#if downloadable(trafficPreview)}
        <a id="traffic-download" class="primary" data-download
          href={api.url(filePath(trafficPreview.contract.flow, trafficPreview.digest))}>
          {label('ui.trafficContract.download')}
        </a>
      {/if}
    </div>
  </div>

  <section class="card">
    <h4>{label('ui.trafficContract.step.flow')}</h4>
    <label for="traffic-flow">{label('ui.trafficContract.flow')}</label>
    <select id="traffic-flow" bind:value={flow} onchange={() => (trafficPreview = null)}>
      <option value="">{label('ui.trafficContract.chooseFlow')}</option>
      {#each flows as name (name)}
        <option value={name}>{name}</option>
      {/each}
    </select>
    {#if flowsRead && flows.length === 0}
      <p id="traffic-no-flow" class="status">{label('ui.trafficContract.noFlow')}</p>
    {/if}
    <p class="zone-hint">{label('ui.trafficContract.hint')}</p>
  </section>

  {#if trafficPreview}
    <section id="traffic-contract" class="card preview" aria-labelledby="traffic-contract-title">
      <h4 id="traffic-contract-title">{label('ui.trafficContract.file', trafficPreview.file)}</h4>
      <p class="caption">{label('ui.trafficContract.algorithms', trafficPreview.contract.algorithms.join(', '))}</p>
      {#if operations.length === 0}
        <p id="traffic-contract-empty" class="status">{label('ui.trafficContract.empty')}</p>
      {/if}
      {#each operations as operation (operation.key)}
        <article class="operation" data-operation={operation.key}>
          <p class="operation-name">
            <span class="method">{operation.method}</span> <code class="path">{operation.path}</code>
            <span class="calls">{operation.calls}</span>
          </p>
          {#if operation.fields.length > 0}
            <table>
              <thead>
                <tr>
                  <th>{label('ui.trafficContract.field')}</th>
                  <th>{label('ui.trafficContract.place')}</th>
                  <th>{label('ui.trafficContract.presence')}</th>
                  <th>{label('ui.trafficContract.types')}</th>
                </tr>
              </thead>
              <tbody>
                {#each operation.fields as field (field.key)}
                  <tr data-field={field.key}>
                    <td><code>{field.path}</code></td>
                    <td>{field.place}</td>
                    <td class="presence">{field.presence}</td>
                    <td>
                      {#if field.conflict}
                        <span class="conflict">{field.conflict}</span>
                      {:else}
                        <span class="types">{field.types}</span>
                      {/if}
                    </td>
                  </tr>
                {/each}
              </tbody>
            </table>
          {/if}
        </article>
      {/each}
      {#if pending.length > 0}
        <p class="caption">{label('ui.trafficContract.toConfirm')}</p>
        <ul id="traffic-contract-to-confirm">
          {#each pending as pattern (pattern.key)}
            <li><code>{pattern.text}</code> · {pattern.calls}</li>
          {/each}
        </ul>
      {/if}
      {#if trafficPreview.contract.leftOut > 0}
        <p class="status">{label('ui.trafficContract.leftOut', trafficPreview.contract.leftOut)}</p>
      {/if}
      {#if unread.length > 0}
        <ul id="traffic-contract-unread" class="unread">
          {#each unread as omission (omission.kind)}
            <li data-unread={omission.kind}>{omission.text}</li>
          {/each}
        </ul>
      {/if}
      <p class="caption">{label('ui.trafficContract.checks')}</p>
      <ul id="traffic-contract-checks" class="checks">
        {#each trafficChecks as check (check.check)}
          <li data-check={check.check} class={check.outcome}>
            <span>{check.name}</span> <strong>{check.result}</strong>
            {#each check.findings as finding, index (index)}
              <span class="finding">{finding}</span>
            {/each}
          </li>
        {/each}
      </ul>
      <p class="caption">{label('ui.trafficContract.document')}</p>
      <pre id="traffic-contract-document" class="command">{trafficPreview.contract.document}</pre>
    </section>
  {/if}
  {:else}
  <div class="settings-heading">
    <h3>{label('ui.generate.settings')}</h3>
    <div class="actions">
      <button id="regenerate-ai" type="button" class="secondary"
        disabled={!ready || !changeable || checking || generating || scenariosSent.length > 0}
        title={changeable ? label('ui.generate.regenerateAi.hint') : chosenOwnership?.title}
        onclick={() => generate(true)}>
        {label('ui.generate.regenerateAi')}
      </button>
      <button id="generate" type="button" class="primary" disabled={!ready || !changeable || checking || generating}
        title={changeable ? '' : chosenOwnership?.title} onclick={() => generate()}>
        {label('ui.generate')}
      </button>
    </div>
  </div>

  <div class="steps">
    <section class="card">
      <h4 id="step-contract">{label('ui.generate.step.contract')}</h4>
      <label for="contract">{label('ui.contract')}</label>
      <input id="contract" bind:this={contractInput} type="file" accept=".yaml,.yml,.json" onchange={loadFile}>
      <label for="microcks-filter">{label('ui.ownership.filter')}</label>
      <select id="microcks-filter" bind:value={filter}
        onchange={() => { chosenIndex = ''; chooseMicrocksApi(); }}>
        {#each filters(label, microcksApis) as option (option.value)}
          <option value={option.value}>{option.text}</option>
        {/each}
      </select>
      <label for="microcks-api">{label('ui.microcks.api')}</label>
      <select id="microcks-api" bind:value={chosenIndex} onchange={chooseMicrocksApi}>
        <option value="">{label('ui.microcks.choose')}</option>
        {#each shownApis as importedApi, index (`${importedApi.name} ${importedApi.version}`)}
          {@const owned = ownership(label, importedApi)}
          <option value={String(index)}>{importedApi.name} {importedApi.version}{owned.chip ? ` · ${owned.chip}` : ''}</option>
        {/each}
      </select>
      {#if microcksApis.length > 0 && shownApis.length === 0}
        <p id="microcks-empty" class="status">{label('ui.ownership.none')}</p>
      {/if}
      {#if chosenOwnership?.kind === 'common'}
        <p id="api-ownership" class="ownership common" role="note">{chosenOwnership.title}</p>
      {:else if chosenOwnership?.kind === 'other' || chosenOwnership?.kind === 'unknown'}
        <p id="api-ownership" class="ownership other" role="note">{chosenOwnership.title}</p>
      {/if}
      <p id="microcks-status" class="status" role="status">{microcksStatus}</p>
      <p id="overview" class="overview" role="status">{overview}</p>
    </section>

    <section class="card" aria-labelledby="step-scenarios">
      <h4 id="step-scenarios">{label('ui.generate.step.scenarios')}</h4>
      <ul id="scenario-files" class="scenario-files">
        {#each scenarioFiles as entry (entry.file)}
          <li class="feature {entry.state}" data-feature={entry.path}>
            {#if entry.state === 'accepted'}
              <label class="check">
                <input type="checkbox" bind:checked={entry.chosen}>
                <code>{entry.path}</code>
              </label>
              <p class="feature-summary">{describeFile(label, entry)}</p>
            {:else}
              <code class="feature-path">{entry.path}</code>
              <p class={entry.state === 'refused' ? 'feature-refusal' : 'feature-summary'}
                role={entry.state === 'refused' ? 'alert' : null}>{describeFile(label, entry)}</p>
            {/if}
          </li>
        {/each}
      </ul>
      <label class="drop" class:disabled={!ready}>
        <span>{label('ui.generate.scenarios.drop')}</span>
        <input id="features" bind:this={featuresInput} type="file" accept=".feature" multiple disabled={!ready}
          aria-label={label('ui.generate.scenarios.files')} onchange={attachScenarioFiles}>
      </label>
      {#if !ready}
        <p class="zone-hint">{label('ui.generate.scenarios.chooseContract')}</p>
      {:else if scenariosSent.length > 0}
        <p id="scenarios-techniques" class="zone-hint">{label('ui.generate.scenarios.techniques')}</p>
      {/if}
    </section>

    <section class="card">
      <h4 id="step-techniques">{label('ui.generate.step.techniques')}</h4>
      <fieldset id="techniques">
        <legend>{label('ui.techniques')}</legend>
        {#each techniques as technique (technique.code)}
          <label class="check">
            <input type="checkbox" name="technique" value={technique.code} bind:checked={technique.checked}>
            <span>{label(`ui.technique.${technique.code}`)}</span>
          </label>
        {/each}
      </fieldset>
      <p class="caption">{label('ui.generate.valueSources')}</p>
      <p class="sources">{label('ui.generate.valueSources.order')}</p>
      <p class="caption">{label('ui.generate.seed')}</p>
      <p class="seed">{settings?.seed ?? '—'}</p>
    </section>

    <section class="card">
      <h4 id="step-output">{label('ui.generate.step.output')}</h4>
      <p class="option chosen"><span class="dot" aria-hidden="true"></span>{label('ui.generate.output.zip')}</p>
      <p class="hint">{label('ui.generate.output.zip.hint')}</p>
      <p class="option later"><span class="ring" aria-hidden="true"></span>{label('ui.generate.output.pullRequest')}</p>
      <p class="hint">{label('ui.generate.output.pullRequest.hint')}</p>
      <p class="caption">{label('ui.generate.pipeline')}</p>
      <pre class="command">{pipelineCommand}</pre>
    </section>
  </div>
  {/if}
</section>

<style>
  .ownership {
    margin: 0.4em 0;
    padding: 0.4em 0.6em;
    border-radius: 4px;
    font-size: 0.9em;
  }
  .ownership.common {
    color: var(--ai);
    border: 1px dashed var(--ai);
  }
  .ownership.other {
    color: var(--muted);
    border: 1px solid var(--line);
    background: var(--soft);
  }
  h2, h3, h4 {
    margin: 0;
  }
  .intro h2 {
    font-size: 1.4em;
  }
  .intro p {
    margin: 0.25em 0 1em;
    color: var(--muted);
  }
  .kinds {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(18em, 1fr));
    gap: 1em;
  }
  .kind {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1em 1.25em;
  }
  .kind.selected {
    background: var(--selected);
    border: 2px solid var(--primary);
  }
  .kind {
    display: block;
    cursor: pointer;
  }
  .kind .line {
    display: block;
    margin: 0.2em 0 0.2em 1.6em;
    font-size: 0.85em;
  }
  .kind .chip {
    margin-left: 2em;
  }
  .kind input {
    accent-color: var(--primary);
    margin: 0;
  }
  .actions {
    display: flex;
    gap: 0.5em;
    align-items: center;
  }
  .secondary {
    font: inherit;
    font-weight: 600;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0.45em 1em;
    cursor: pointer;
  }
  .secondary:disabled {
    opacity: 0.45;
    cursor: default;
  }
  a.primary {
    text-decoration: none;
  }
  .preview {
    margin-top: 1em;
  }
  .operation {
    border-top: 1px solid var(--line);
    padding: 0.75em 0;
  }
  .operation-name {
    margin: 0 0 0.5em;
    display: flex;
    gap: 0.6em;
    align-items: baseline;
    flex-wrap: wrap;
  }
  .method {
    font-weight: 700;
    font-family: var(--mono);
  }
  .path {
    font-family: var(--mono);
  }
  .calls {
    color: var(--muted);
    font-size: 0.85em;
  }
  table {
    width: 100%;
    border-collapse: collapse;
    font-size: 0.85em;
  }
  th {
    text-align: left;
    font-size: 0.8em;
    text-transform: uppercase;
    letter-spacing: 0.05em;
    color: var(--muted);
    border-bottom: 1px solid var(--line);
    padding: 0.3em 0.5em;
  }
  td {
    border-bottom: 1px solid var(--line);
    padding: 0.3em 0.5em;
    overflow-wrap: anywhere;
  }
  .conflict {
    color: var(--ai);
    font-weight: 600;
  }
  .checks {
    list-style: none;
    margin: 0;
    padding: 0;
  }
  .checks li {
    display: flex;
    gap: 0.6em;
    flex-wrap: wrap;
    padding: 0.2em 0;
  }
  .checks .failed strong {
    color: var(--ai);
  }
  .unread {
    margin: 0.25em 0 0;
    padding-left: 1.2em;
    color: var(--muted);
    font-size: 0.85em;
  }
  .finding {
    flex-basis: 100%;
    font-size: 0.85em;
    color: var(--muted);
  }
  #traffic-contract-document {
    max-height: 24em;
  }
  .kind .kind-name {
    font-weight: 600;
    font-size: 1em;
    margin-bottom: 0.3em;
    display: flex;
    gap: 0.6em;
    align-items: center;
  }
  .dot, .ring {
    display: inline-block;
    width: 0.8em;
    height: 0.8em;
    border-radius: 50%;
    border: 2px solid var(--primary);
    box-shadow: inset 0 0 0 2px var(--surface);
    background: var(--primary);
    flex: none;
  }
  .ring {
    background: var(--surface);
    border-color: var(--line);
  }
  .chip {
    display: inline-block;
    margin-top: 0.5em;
    padding: 0 0.6em;
    border: 1px solid var(--muted);
    border-radius: 999px;
    font-size: 0.75em;
    background: var(--surface);
  }
  .settings-heading {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin: 1.75em 0 0.75em;
  }
  .settings-heading h3 {
    font-size: 1.15em;
  }
  .steps {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 1em;
  }
  @media (max-width: 720px) {
    .steps {
      grid-template-columns: minmax(0, 1fr);
    }
  }
  .zone {
    margin-top: 1em;
  }
  .zone h3 {
    font-size: 1.1em;
    margin-bottom: 0.75em;
  }
  .table-scroll {
    overflow-x: auto;
  }
  .zone-table th {
    font-size: 0.7em;
    padding: 0.6em 0.5em;
  }
  .zone-table td {
    padding: 0.65em 0.5em;
    vertical-align: top;
    overflow-wrap: normal;
  }
  .zone-table tbody tr:last-child td {
    border-bottom: none;
  }
  .protocols {
    margin-top: 1.25em;
  }
  .protocols h3 {
    font-size: 1.15em;
  }
  .rule {
    margin: 0.25em 0 0;
    font-size: 0.9em;
  }
  .footnote {
    margin: 0.4em 0 0;
    font-size: 0.75em;
    color: var(--muted);
  }
  .protocol-cell {
    white-space: nowrap;
  }
  .protocol {
    display: inline-block;
    padding: 0.1em 0.4em;
    border-radius: 3px;
    font-family: var(--mono);
    font-size: 0.85em;
    font-weight: 700;
    color: var(--on-chip);
    background: var(--rest);
  }
  .protocol.graphql {
    background: var(--graphql);
  }
  .protocol.event {
    background: var(--event);
  }
  .protocol.grpc {
    background: var(--grpc);
  }
  .protocol.a2a {
    background: var(--a2a);
  }
  .api {
    font-family: var(--mono);
    font-size: 0.85em;
    background: var(--soft);
    border-radius: 3px;
    padding: 0.1em 0.4em;
    margin-left: 0.3em;
  }
  .yes {
    color: var(--accepted);
    font-weight: 600;
  }
  .aside {
    color: var(--muted);
  }
  .detail {
    display: block;
    font-size: 0.9em;
    color: var(--muted);
  }
  .phase {
    display: inline-block;
    padding: 0 0.6em;
    border: 1px solid var(--muted);
    border-radius: 999px;
    font-size: 0.85em;
  }
  .phase.later {
    border-style: dashed;
  }
  .zone-hint {
    margin: 0.4em 0 0;
    font-size: 0.85em;
    color: var(--muted);
  }
  .scenario-files {
    list-style: none;
    margin: 0;
    padding: 0;
    display: grid;
    gap: 0.75em;
  }
  .feature code {
    font-family: var(--mono);
    font-size: 0.9em;
  }
  .feature-summary, .feature-refusal {
    margin: 0.2em 0 0 1.5em;
    font-size: 0.8em;
    color: var(--muted);
  }
  .feature.refused .feature-path {
    text-decoration: line-through;
    color: var(--muted);
  }
  .feature-refusal {
    margin-left: 0;
    color: var(--rejected);
  }
  .card > .drop {
    position: relative;
    display: flex;
    justify-content: center;
    align-items: center;
    min-height: 3.5em;
    margin-top: 1em;
    margin-bottom: 0;
    border: 1px dashed var(--muted);
    border-radius: 8px;
    color: var(--ink);
    font-size: 0.9em;
    font-weight: 400;
    cursor: pointer;
  }
  .card > .drop.disabled {
    color: var(--muted);
    cursor: default;
  }
  .drop input {
    position: absolute;
    inset: 0;
    opacity: 0;
    cursor: inherit;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1em 1.25em;
  }
  .card h4 {
    font-size: 1.1em;
    margin-bottom: 0.75em;
  }
  .card > label {
    display: block;
    font-size: 0.85em;
    font-weight: 600;
    margin: 0.75em 0 0.25em;
  }
  input[type='file'], select {
    font: inherit;
    width: 100%;
    box-sizing: border-box;
  }
  select {
    padding: 0.35em;
    border: 1px solid var(--line);
    border-radius: 6px;
    background: var(--surface);
  }
  fieldset {
    border: none;
    padding: 0;
    margin: 0;
    display: grid;
    gap: 0.5em;
  }
  legend {
    font-size: 0.75em;
    font-weight: 600;
    text-transform: uppercase;
    letter-spacing: 0.06em;
    color: var(--muted);
    margin-bottom: 0.4em;
  }
  .check {
    display: flex;
    gap: 0.5em;
    align-items: center;
  }
  .check input {
    accent-color: var(--primary);
    width: 1em;
    height: 1em;
  }
  .caption {
    font-size: 0.75em;
    font-weight: 600;
    text-transform: uppercase;
    letter-spacing: 0.06em;
    color: var(--muted);
    margin: 1em 0 0.25em;
  }
  .sources {
    margin: 0;
    font-size: 0.9em;
  }
  .seed {
    margin: 0;
    padding: 0.4em 0.6em;
    border: 1px solid var(--line);
    border-radius: 6px;
    background: var(--soft);
    font-family: var(--mono);
  }
  .status {
    color: var(--ai);
    font-size: 0.85em;
    margin: 0.25em 0 0;
  }
  .overview {
    font-weight: 600;
    margin: 0.5em 0 0;
  }
  .status:empty, .overview:empty {
    display: none;
  }
  .option {
    display: flex;
    gap: 0.6em;
    align-items: center;
    margin: 0.4em 0 0;
  }
  .option.later {
    color: var(--muted);
  }
  .hint {
    margin: 0 0 0 1.4em;
    font-size: 0.8em;
    color: var(--muted);
  }
  .command {
    font-family: var(--mono);
    font-size: 0.8em;
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.75em;
    overflow-x: auto;
    margin: 0;
  }
  .primary {
    font: inherit;
    font-weight: 600;
    color: var(--primary-ink);
    background: var(--primary);
    border: 1px solid var(--primary);
    border-radius: 4px;
    padding: 0.45em 1em;
    cursor: pointer;
  }
  .primary:disabled {
    opacity: 0.45;
    cursor: default;
  }
</style>
