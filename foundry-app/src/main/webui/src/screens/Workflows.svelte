<script>
  // The Workflows screen (PRD §19, Workflows), zone by zone: the header and
  // its two ways to build (1), the documents built, each with what it is built
  // from, its steps and its status (2), the workflow chosen, each step with its
  // operation, example, the identifiers it gives and takes and its success
  // criteria, or why it is flagged, and where a link the contract does not
  // write comes from (3; E3.1 to E3.4); its preview proposes the links deduced
  // from traffic as an addition to the contract, downloaded only as previewed
  // (E3.7); and the correlation of the traffic (4): the header that groups the
  // calls of a journey in sessions, and trace_id when it is missing (§14 H9).
  // « Build from Gherkin » sends the contract and the feature files, optional:
  // the lifecycles of the contract give a workflow per path (E3.5); « Build
  // from traffic » the contract and the correlation of zone 4; a workflow from
  // traffic shows its sessions, its variants and « Needs review » when trace_id
  // alone correlates it. The document is previewed with the checks of E1.10,
  // then downloaded as previewed: Foundry builds it again and refuses a
  // document that changed. « Complete an Arazzo » sends the contract and an
  // existing Arazzo document: each step gets an example, reused from the
  // contract or new and proposed for review, the identifiers propagated from
  // step to step (E3.8); zones 2 and 3 then show that document's workflows and
  // steps.
  import { ARAZZO_EXAMPLES, CORRELATION_HEADER, SCENARIO_WORKFLOWS, SCENARIO_WORKFLOW_CONTRACT,
    SCENARIO_WORKFLOW_FILE, TRAFFIC_WORKFLOWS, TRAFFIC_WORKFLOW_FILE, arazzoForm, buildForm, checkRows,
    completionRows, completionSteps, completionUnread, contractForm, delivery, documentRows, fileForm,
    linksProposal, stepRows, trafficFileForm, trafficForm, trafficKey, trafficRows, trafficWorkflow, unreadRows,
    validated, variantRows } from '../lib/workflows.js';

  let { api, label, save, onGenerated, onRefusal, onClear } = $props();

  let building = $state(false);
  let completing = $state(false);
  let arazzoContractInput = $state(null);
  let arazzoInput = $state(null);
  let arazzoContract = $state(null);
  let arazzo = $state(null);
  let completion = $state(null);
  let fromTraffic = $state(false);
  let trafficContractInput = $state(null);
  let trafficContract = $state(null);
  let header = $state(CORRELATION_HEADER);
  let traceFallback = $state(true);
  let trafficPreview = $state(null);
  let correlation = $state(null);
  let contractInput = $state(null);
  let featuresInput = $state(null);
  let contract = $state(null);
  let features = $state([]);
  let preview = $state(null);
  let chosen = $state('');
  let previewed = $state(false);
  let documents = $derived(completion ? completionRows(label, completion, chosen)
    : [...documentRows(label, preview, chosen), ...trafficRows(label, trafficPreview, chosen)]);
  let journey = $derived(completion ? null : trafficWorkflow(trafficPreview, chosen));
  let workflow = $derived(completion
    ? completion.examples.workflows.find(shown => shown.workflowId === chosen) ?? null
    : journey?.workflow ?? (preview?.workflows?.workflows ?? []).find(shown => shown.workflowId === chosen) ?? null);
  let shownPreview = $derived(journey ? trafficPreview : preview);
  let steps = $derived(completion ? completionSteps(label, workflow) : stepRows(label, workflow));
  let shippable = $derived(delivery(shownPreview, workflow));
  let checks = $derived(checkRows(label, shippable?.checks));
  let unread = $derived(completion ? completionUnread(label, completion)
    : [...unreadRows(label, preview), ...unreadRows(label, trafficPreview)]);
  let proposal = $derived(journey ? null : linksProposal(label, preview));
  let variants = $derived(variantRows(label, journey?.journey));

  function pick() {
    contract = contractInput.files[0] ?? null;
    features = [...featuresInput.files];
  }

  function pickArazzo() {
    arazzoContract = arazzoContractInput.files[0] ?? null;
    arazzo = arazzoInput.files[0] ?? null;
  }

  async function complete() {
    try {
      completion = await api.form(ARAZZO_EXAMPLES, arazzoForm(arazzoContract, arazzo));
      preview = null;
      trafficPreview = null;
      chosen = completion.examples.workflows[0]?.workflowId ?? '';
      previewed = false;
      completing = false;
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }

  async function build() {
    try {
      preview = await api.form(SCENARIO_WORKFLOWS, buildForm(contract, features));
      completion = null;
      chosen = preview.workflows.workflows[0]?.workflowId ?? '';
      previewed = false;
      building = false;
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }

  function pickTraffic() {
    trafficContract = trafficContractInput.files[0] ?? null;
  }

  async function buildFromTraffic() {
    try {
      const chosenCorrelation = { header: header.trim() || CORRELATION_HEADER, traceFallback };
      trafficPreview = await api.form(TRAFFIC_WORKFLOWS, trafficForm(trafficContract, chosenCorrelation));
      correlation = chosenCorrelation;
      completion = null;
      const first = trafficPreview.workflows.workflows[0]?.workflow.workflowId;
      chosen = first ? trafficKey(first) : chosen;
      previewed = false;
      fromTraffic = false;
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }

  function choose(workflowId) {
    chosen = workflowId;
    previewed = false;
  }

  async function downloadContract() {
    try {
      await save(SCENARIO_WORKFLOW_CONTRACT, contractForm(contract, features, proposal.digest));
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }

  async function download() {
    try {
      await (journey
        ? save(TRAFFIC_WORKFLOW_FILE, trafficFileForm(trafficContract, correlation, workflow.workflowId,
          shippable.digest))
        : save(SCENARIO_WORKFLOW_FILE, fileForm(contract, features, workflow.workflowId, shippable.digest)));
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }
</script>

<section id="workflows" class="workflows" aria-label={label('ui.tab.workflows')}>
  <header class="zone heading">
    <div>
      <h2>{label('ui.workflows.title')}</h2>
      <p>{label('ui.workflows.intro')}</p>
    </div>
    <div class="ways">
      <button type="button" id="build-from-gherkin" class="secondary" aria-expanded={building}
        onclick={() => { building = !building; completing = false; fromTraffic = false; }}>{label('ui.workflows.fromGherkin')}</button>
      <button type="button" id="complete-arazzo" class="secondary" aria-expanded={completing}
        onclick={() => { completing = !completing; building = false; fromTraffic = false; }}>{label('ui.workflows.fromArazzo')}</button>
      <button type="button" id="build-from-traffic" class="primary" aria-expanded={fromTraffic}
        onclick={() => { fromTraffic = !fromTraffic; building = false; completing = false; }}>{label('ui.workflows.fromTraffic')}</button>
    </div>
  </header>

  {#if building}
    <section id="gherkin-sources" class="card" aria-labelledby="gherkin-sources-title">
      <h3 id="gherkin-sources-title">{label('ui.workflows.fromGherkin')}</h3>
      <p class="intro">{label('ui.workflows.sources.intro')}</p>
      <label for="workflow-contract">{label('ui.workflows.contract')}</label>
      <input id="workflow-contract" type="file" accept=".yaml,.yml,.json" bind:this={contractInput} onchange={pick} />
      <label for="workflow-features">{label('ui.workflows.features')}</label>
      <input id="workflow-features" type="file" accept=".feature" multiple bind:this={featuresInput} onchange={pick} />
      <p>
        <button type="button" id="build-workflows" class="primary" disabled={!contract}
          onclick={build}>{label('ui.workflows.build')}</button>
      </p>
    </section>
  {/if}

  {#if completing}
    <section id="arazzo-sources" class="card" aria-labelledby="arazzo-sources-title">
      <h3 id="arazzo-sources-title">{label('ui.workflows.fromArazzo')}</h3>
      <p class="intro">{label('ui.workflows.arazzo.intro')}</p>
      <label for="arazzo-contract">{label('ui.workflows.contract')}</label>
      <input id="arazzo-contract" type="file" accept=".yaml,.yml,.json" bind:this={arazzoContractInput}
        onchange={pickArazzo} />
      <label for="arazzo-document">{label('ui.workflows.arazzo.file')}</label>
      <input id="arazzo-document" type="file" accept=".yaml,.yml,.json" bind:this={arazzoInput}
        onchange={pickArazzo} />
      <p>
        <button type="button" id="complete-examples" class="primary" disabled={!arazzoContract || !arazzo}
          onclick={complete}>{label('ui.workflows.arazzo.complete')}</button>
      </p>
    </section>
  {/if}

  {#if fromTraffic}
    <section id="traffic-sources" class="card" aria-labelledby="traffic-sources-title">
      <h3 id="traffic-sources-title">{label('ui.workflows.fromTraffic')}</h3>
      <p class="intro">{label('ui.workflows.traffic.intro')}</p>
      <label for="traffic-contract">{label('ui.workflows.contract')}</label>
      <input id="traffic-contract" type="file" accept=".yaml,.yml,.json" bind:this={trafficContractInput}
        onchange={pickTraffic} />
      <p>
        <button type="button" id="build-traffic-workflows" class="primary" disabled={!trafficContract}
          onclick={buildFromTraffic}>{label('ui.workflows.traffic.build')}</button>
      </p>
    </section>
  {/if}

  <div class="zones">
    <section id="workflow-documents" class="card" aria-labelledby="workflow-documents-title">
      <h3 id="workflow-documents-title">{label('ui.workflows.documents')}</h3>
      {#if documents.length === 0}
        <p class="intro">{label('ui.workflows.none')}</p>
      {:else}
        <div class="scroll">
          <table>
            <thead>
              <tr>
                <th>{label('ui.workflows.workflow')}</th>
                <th>{label('ui.workflows.builtFromHeader')}</th>
                <th class="number">{label('ui.workflows.steps')}</th>
                <th>{label('ui.workflows.status')}</th>
              </tr>
            </thead>
            <tbody>
              {#each documents as document (document.key ?? document.workflowId)}
                <tr data-scenario={document.scenario} data-workflow={document.workflowId}
                  aria-selected={document.selected}>
                  <td>
                    <button type="button" class="document" onclick={() => choose(document.key ?? document.workflowId)}>
                      <span class="badge">ARAZZO</span> <span class="name">{document.name}</span>
                    </button>
                    {#if document.selected}<span class="selected">{label('ui.workflows.selected')}</span>{/if}
                  </td>
                  <td class="built-from">{document.builtFrom}</td>
                  <td class="number">{document.steps}</td>
                  <td class="status {document.status}">{document.statusText}</td>
                </tr>
              {/each}
            </tbody>
          </table>
        </div>
      {/if}
      {#each unread as line}
        <p class="unread">{line}</p>
      {/each}
    </section>

    {#if workflow}
      <section id="workflow-detail" class="card" aria-labelledby="workflow-detail-title">
        <h3 id="workflow-detail-title">{workflow.name ?? workflow.workflowId}</h3>
        <p class="chips">
          {#if !completion && validated(shownPreview, workflow)}
            <span class="chip" id="structure-validated">{label('ui.workflows.validated')}</span>
          {/if}
          <span class="chip warning">{label('ui.workflows.notInMicrocks')}</span>
          {#if journey?.journey.review}
            <span class="chip warning" id="needs-review">{label('ui.workflows.needsReview')}</span>
          {/if}
        </p>
        <ol class="steps">
          {#each steps as step (step.position)}
            <li class="step" class:flagged={step.flag}>
              <span class="position">{step.position}</span>
              <div>
                {#if step.flag}
                  <p class="text">{step.text}</p>
                  <p class="flag" data-flag={step.flag}>! {step.flagText}</p>
                {:else}
                  <code class="operation">{step.method} {step.path}</code>
                  <p class="example">{step.example}
                    {#if step.reuse}<span class="chip reuse {step.reuse}">{step.reuseText}</span>{/if}</p>
                  {#each step.values ?? [] as value}<p class="value">{value}</p>{/each}
                  {#each step.inputs ?? [] as input}<p class="input">{input}</p>{/each}
                  {#each step.outputs ?? [] as output}<code class="output">{output}</code>{/each}
                  {#if step.criteria}<p class="criteria">{step.criteria}</p>{/if}
                {/if}
              </div>
            </li>
          {/each}
        </ol>
        {#if variants.length}
          <section id="workflow-variants" aria-labelledby="workflow-variants-title">
            <h4 id="workflow-variants-title">{label('ui.workflows.variants')}</h4>
            <ul>
              {#each variants as variant, index (index)}<li>{variant}</li>{/each}
            </ul>
          </section>
        {/if}
        {#if completion}
          {#if completion.proposal}
            <p class="actions">
              <button type="button" id="review-arazzo-examples" class="primary"
                onclick={() => onGenerated(completion.proposal)}>{label('ui.workflows.arazzo.review')}</button>
            </p>
          {:else}
            <p class="intro" id="nothing-new">{label('ui.workflows.arazzo.nothingNew')}</p>
          {/if}
        {:else if workflow.built}
          <p class="actions">
            <button type="button" id="preview-workflow" class="primary" aria-expanded={previewed}
              onclick={() => (previewed = !previewed)}>{label('ui.workflows.preview')}</button>
            <button type="button" id="download-workflow" class="secondary"
              disabled={!previewed || !shippable?.checks?.deliverable} onclick={download}>
              {label('ui.workflows.download')}</button>
          </p>
          {#if previewed}
            <section id="workflow-preview" aria-labelledby="workflow-preview-title">
              <h4 id="workflow-preview-title">{label('ui.workflows.file', workflow.file)}</h4>
              <table id="workflow-checks">
                <tbody>
                  {#each checks as check (check.check)}
                    <tr data-check={check.check}>
                      <td>{check.name}</td>
                      <td class="outcome {check.outcome}">{check.result}</td>
                    </tr>
                  {/each}
                </tbody>
              </table>
              <pre id="workflow-document">{workflow.document}</pre>
              {#if proposal}
                <section id="contract-links" aria-labelledby="contract-links-title">
                  <h4 id="contract-links-title">{label('ui.workflows.links.title', proposal.file)}
                    <span class="lines"><span class="added-count">+{proposal.added}</span>
                      <span class="removed-count">−{proposal.removed}</span></span></h4>
                  <p class="intro">{label('ui.workflows.links.intro')}</p>
                  <ul id="contract-links-added">
                    {#each proposal.links as link, index (index)}<li>{link}</li>{/each}
                  </ul>
                  {#if proposal.refused.length}
                    <p class="unread">{label('ui.workflows.links.refused')}</p>
                    <ul id="contract-links-refused">
                      {#each proposal.refused as link, index (index)}<li>{link}</li>{/each}
                    </ul>
                  {/if}
                  {#if proposal.hunks.length}
                    <pre id="contract-links-diff">{#each proposal.hunks as hunk, at (at)}<div class="hunk">{hunk.header}</div>{#each hunk.lines as line, index (index)}<div
                      class={line.kind}>{line.text}</div>{/each}{/each}</pre>
                    <p class="actions">
                      <button type="button" id="download-contract-links" class="secondary"
                        onclick={downloadContract}>{label('ui.workflows.links.download')}</button>
                    </p>
                  {/if}
                </section>
              {/if}
            </section>
          {/if}
        {:else}
          <p class="status not-built">{label('ui.workflows.notBuilt')}</p>
        {/if}
      </section>
    {/if}
  </div>

  <section id="workflow-correlation" class="card" aria-labelledby="workflow-correlation-title">
    <h3 id="workflow-correlation-title">{label('ui.workflows.correlation')}</h3>
    <p class="chips"><span class="chip warning">{label('ui.workflows.correlation.proposed')}</span></p>
    <p class="intro">{label('ui.workflows.correlation.intro')}</p>
    <label for="correlation-header" class="caps">{label('ui.workflows.correlation.header')}</label>
    <input id="correlation-header" type="text" class="field" spellcheck="false" autocomplete="off"
      placeholder={CORRELATION_HEADER} bind:value={header} />
    <div class="fallback">
      <input id="trace-fallback" type="checkbox" bind:checked={traceFallback} />
      <div>
        <label for="trace-fallback" class="plain">{label('ui.workflows.correlation.fallback')}</label>
        <p class="hint">{label('ui.workflows.correlation.fallbackHint')}</p>
      </div>
    </div>
  </section>
</section>

<style>
  .workflows {
    display: block;
  }
  .heading {
    display: flex;
    flex-wrap: wrap;
    justify-content: space-between;
    align-items: flex-start;
    gap: 1em;
    margin-bottom: 1em;
  }
  .heading h2 {
    font-size: 1.3em;
    margin: 0;
  }
  .heading p {
    margin: 0.15em 0 0;
    color: var(--muted);
  }
  .ways, .actions {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em;
  }
  .zones {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(22em, 1fr));
    gap: 0 1em;
    align-items: start;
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
    margin: 0 0 0.5em;
  }
  .intro, .unread {
    margin: 0.35em 0 0.75em;
    color: var(--muted);
    font-size: 0.9em;
  }
  label {
    display: block;
    font-size: 0.85em;
    font-weight: 600;
    margin: 0.75em 0 0.3em;
  }
  button.primary, button.secondary {
    font: inherit;
    font-weight: 600;
    border-radius: 4px;
    padding: 0.55em 1em;
    cursor: pointer;
  }
  button.primary {
    color: var(--primary-ink);
    background: var(--primary);
    border: 1px solid var(--primary);
  }
  button.secondary {
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--ink);
  }
  button:disabled {
    cursor: not-allowed;
    opacity: 0.6;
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
  button.document {
    font: inherit;
    color: var(--ink);
    background: var(--soft);
    border: none;
    border-radius: 4px;
    padding: 0;
    cursor: pointer;
    text-align: left;
  }
  .badge {
    font-family: var(--mono);
    font-size: 0.8em;
    color: var(--primary-ink);
    background: var(--ink);
    border-radius: 4px 0 0 4px;
    padding: 0.2em 0.4em;
  }
  .name {
    font-family: var(--mono);
    font-size: 0.85em;
    padding: 0 0.4em;
  }
  .selected {
    display: block;
    margin-top: 0.3em;
    color: var(--muted);
    font-size: 0.85em;
  }
  .built-from {
    overflow-wrap: anywhere;
  }
  .status.review {
    color: var(--ai);
    font-weight: 600;
  }
  label.caps {
    font-size: 0.75em;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--muted);
  }
  .field {
    display: block;
    box-sizing: border-box;
    width: 100%;
    font: inherit;
    font-family: var(--mono);
    color: var(--ink);
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0.6em 0.75em;
  }
  .fallback {
    display: flex;
    gap: 0.75em;
    align-items: flex-start;
    margin-top: 0.75em;
  }
  .fallback input {
    margin-top: 0.25em;
    accent-color: var(--primary);
  }
  label.plain {
    font-size: 1em;
    font-weight: 400;
    margin: 0;
  }
  .hint {
    margin: 0.2em 0 0;
    color: var(--muted);
    font-size: 0.85em;
  }
  #workflow-variants ul {
    margin: 0 0 1em;
    padding-left: 1.2em;
    font-family: var(--mono);
    font-size: 0.85em;
    overflow-wrap: anywhere;
  }
  .status.valid, .outcome.passed {
    color: var(--accepted);
    font-weight: 600;
  }
  .status.not-built, .status.blocked, .outcome.failed {
    color: var(--ai);
    font-weight: 600;
  }
  .chips {
    display: flex;
    flex-wrap: wrap;
    gap: 0.4em;
    margin: 0 0 0.75em;
  }
  .chip {
    font-size: 0.8em;
    border: 1px solid var(--muted);
    border-radius: 999px;
    padding: 0.15em 0.7em;
  }
  .chip.warning {
    color: var(--ai);
    border: 1px dashed var(--ai);
  }
  .steps {
    list-style: none;
    margin: 0 0 1em;
    padding: 0;
    display: grid;
    gap: 0.6em;
  }
  .step {
    display: grid;
    grid-template-columns: 2em 1fr;
    gap: 0.75em;
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.8em 1em;
  }
  .step.flagged {
    border-color: var(--ai);
  }
  .position {
    display: inline-grid;
    place-items: center;
    width: 1.8em;
    height: 1.8em;
    border-radius: 50%;
    background: var(--surface);
    font-size: 0.85em;
  }
  .step p {
    margin: 0.2em 0 0;
    font-size: 0.9em;
  }
  .operation {
    font-family: var(--mono);
  }
  .output {
    display: block;
    margin-top: 0.4em;
    font-family: var(--mono);
    font-size: 0.9em;
    color: var(--primary);
  }
  .flag {
    color: var(--ai);
    font-weight: 600;
  }
  .chip.reuse {
    margin-left: 0.4em;
    font-size: 0.75em;
  }
  .chip.reused {
    color: var(--accepted);
    border-color: var(--accepted);
  }
  .chip.designed {
    color: var(--primary);
    border-color: var(--primary);
  }
  .value {
    font-family: var(--mono);
    color: var(--primary);
  }
  h4 {
    margin: 0.5em 0;
  }
  #contract-links {
    margin-top: 1em;
    border-top: 1px solid var(--line);
    padding-top: 0.5em;
  }
  #contract-links ul {
    margin: 0 0 0.75em;
    padding-left: 1.2em;
    font-family: var(--mono);
    font-size: 0.85em;
    overflow-wrap: anywhere;
  }
  .lines {
    font-family: var(--mono);
    font-size: 0.85em;
    margin-left: 0.5em;
  }
  .added-count, .added {
    color: var(--accepted);
  }
  .removed-count, .removed {
    color: var(--ai);
  }
  .hunk {
    color: var(--muted);
  }
  pre {
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0.75em 1em;
    overflow-x: auto;
    font-size: 0.85em;
  }
</style>
