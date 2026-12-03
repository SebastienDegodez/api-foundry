<script>
  // The Generate screen (PRD §19, Générer): pick a contract from a file or
  // among the APIs imported in Microcks (zone 4), the techniques (zone 6), see
  // the same run as a pipeline command (zone 7) and generate the proposal.
  // Every API of Microcks is listed, each with its owner (API ownership rule):
  // the filter shows the team's own first; another team's API is read only.
  import { MINE, filtered, filters, ownership } from '../lib/ownership.js';

  let { api, label, labels, settings, onGenerated, onRefusal, onClear } = $props();

  const TECHNIQUES = [
    { code: 'nominal', checked: true },
    { code: 'declared-error', checked: true },
    { code: 'boundary-values', checked: false },
    { code: 'equivalence-partitions', checked: false }
  ];

  let contractInput = $state(null);
  let contractFile = $state(null);
  let microcksApis = $state([]);
  let microcksStatus = $state('');
  let chosenApi = $state(null);
  let chosenIndex = $state('');
  let filter = $state(MINE);
  let shownApis = $derived(filtered(microcksApis, filter));
  let chosenOwnership = $derived(chosenApi ? ownership(label, chosenApi) : null);
  let changeable = $derived(!chosenApi || chosenApi.changeable);
  let overview = $state('');
  let ready = $state(false);
  let techniques = $state(TECHNIQUES.map(technique => ({ ...technique })));

  let pipelineCommand = $derived([
    'foundry generate',
    `  --contract ${chosenApi ? `microcks:"${chosenApi.name}:${chosenApi.version}"` : (contractFile?.name ?? '<file>')}`,
    ...techniques.filter(technique => technique.checked).map(technique => `  --technique ${technique.code}`),
    '  --out zip'
  ].join(' \\\n'));

  function describe(contract) {
    overview = label('ui.overview', contract.apiName, contract.apiVersion, contract.operations.length);
    ready = true;
    onClear();
  }

  function refuse(error) {
    overview = '';
    onRefusal(error.message);
  }

  async function loadFile() {
    ready = false;
    chosenApi = null;
    chosenIndex = '';
    contractFile = contractInput.files[0] ?? null;
    if (!contractFile) {
      overview = '';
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
      microcksStatus = '';
    } catch (unavailable) {
      microcksStatus = unavailable.message || label('ui.microcks.unavailable');
    }
  }

  async function chooseMicrocksApi() {
    ready = false;
    chosenApi = shownApis[Number(chosenIndex)] ?? null;
    if (chosenIndex === '' || !chosenApi) {
      chosenApi = null;
      overview = '';
      return;
    }
    contractInput.value = '';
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

  async function generate() {
    try {
      onGenerated(await api.form(chosenApi ? '/api/proposals/microcks' : '/api/proposals', generationForm()));
    } catch (error) {
      onRefusal(error.message);
    }
  }

  $effect(() => {
    if (Object.keys(labels).length > 0) {
      listMicrocksApis();
    }
  });
</script>

<section class="generate" aria-labelledby="generate-heading">
  <header class="intro">
    <h2 id="generate-heading">{label('ui.generate.heading')}</h2>
    <p>{label('ui.generate.intro')}</p>
  </header>

  <div class="kinds">
    <div class="kind selected">
      <p class="kind-name"><span class="dot" aria-hidden="true"></span>{label('ui.generate.contractExamples')}</p>
      <p><strong>{label('ui.generate.from')}</strong> {label('ui.generate.contractExamples.from')}</p>
      <p><strong>{label('ui.generate.gives')}</strong> {label('ui.generate.contractExamples.gives')}</p>
      <span class="chip">{label('ui.generate.noAi')}</span>
    </div>
  </div>

  <section class="card later-zone">
    <h3>{label('ui.generate.needs')} <span class="coming">{label('ui.comingNext')}</span></h3>
    <p class="zone-hint">{label('ui.generate.needs.hint')}</p>
  </section>

  <section class="card later-zone">
    <h3>{label('ui.generate.protocols')} <span class="coming">{label('ui.comingNext')}</span></h3>
    <p class="zone-hint">{label('ui.generate.protocols.hint')}</p>
  </section>

  <div class="settings-heading">
    <h3>{label('ui.generate.settings')}</h3>
    <button id="generate" type="button" class="primary" disabled={!ready || !changeable}
      title={changeable ? '' : chosenOwnership?.title} onclick={generate}>
      {label('ui.generate')}
    </button>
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
      {:else if chosenOwnership?.kind === 'other'}
        <p id="api-ownership" class="ownership other" role="note">{chosenOwnership.title}</p>
      {/if}
      <p id="microcks-status" class="status" role="status">{microcksStatus}</p>
      <p id="overview" class="overview" role="status">{overview}</p>
    </section>

    <section class="card later-zone">
      <h4>{label('ui.generate.step.scenarios')} <span class="coming">{label('ui.comingNext')}</span></h4>
      <p class="zone-hint">{label('ui.generate.step.scenarios.hint')}</p>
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
  .kind p {
    margin: 0.2em 0;
    font-size: 0.85em;
  }
  .kind .kind-name {
    font-weight: 600;
    font-size: 1em;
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
  .zone-hint {
    margin: 0.4em 0 0;
    font-size: 0.85em;
  }
  .later-zone {
    margin-top: 1em;
    border-style: dashed;
    color: var(--muted);
  }
  .steps .later-zone {
    margin-top: 0;
  }
  .later-zone h3 {
    font-size: 1.1em;
    color: var(--ink);
  }
  .coming {
    font-size: 0.75em;
    font-weight: 400;
    color: var(--muted);
    border: 1px dashed var(--muted);
    border-radius: 999px;
    padding: 0.05em 0.5em;
    margin-left: 0.4em;
    vertical-align: middle;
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
