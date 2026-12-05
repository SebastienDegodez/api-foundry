<script>
  // The first launch of a stand-alone team space (PRD E5.6, §19 Premier
  // lancement): header (zone 1), space (2), contracts (3), delivery (4),
  // Microcks (5), traffic (6), AI (7), and what changes with and without
  // Microcks (8). Foundry records the choices; this screen holds no rule.
  import { CAPABILITIES, CONTRACT_FILES, FORGES, collectorConfig, contractsQuery, setupChoices } from '../lib/setup.js';

  let { api, label, setup, onFinished, onSkip, onRefusal, onClear } = $props();

  let forge = $state(setup?.forge ?? 'github');
  let repository = $state(setup?.repository ?? '');
  let contractFiles = $state(setup?.contractFiles ?? CONTRACT_FILES);
  let found = $state(null);
  let truncated = $state(false);
  let delivery = $state(setup?.delivery ?? 'pull-requests');
  let microcks = $state(setup?.microcksUrl ? 'connected' : 'undecided');
  let microcksUrl = $state(setup?.microcksUrl ?? '');
  let serviceAccount = $state('foundry-reader');
  let trafficSkipped = $state(false);

  let collector = $derived(collectorConfig(window.location, label('ui.setup.traffic.token')));

  async function countContracts() {
    const query = contractsQuery(repository, contractFiles, forge);
    found = null;
    truncated = false;
    if (!query) {
      return;
    }
    try {
      const answer = await api.ask(query);
      found = answer.count;
      truncated = answer.truncated === true;
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }

  function connect() {
    if (microcksUrl.trim() && serviceAccount.trim()) {
      microcks = 'connected';
    }
  }

  async function finish() {
    try {
      const recorded = await api.put('/api/team-space/setup',
        setupChoices({ forge, repository, contractFiles, delivery, microcks, microcksUrl, serviceAccount }));
      onClear();
      onFinished(recorded);
    } catch (error) {
      onRefusal(error.message);
    }
  }
</script>

<section class="onboarding" aria-labelledby="setup-title">
  <div class="heading">
    <div class="intro">
      <h2 id="setup-title">{label('ui.setup.title')}</h2>
      <p>{label('ui.setup.intro')}</p>
    </div>
    <div class="actions">
      <button type="button" class="secondary" onclick={onSkip}>{label('ui.setup.skipForNow')}</button>
      <button type="button" class="primary" onclick={finish}>{label('ui.setup.finish')}</button>
    </div>
  </div>

  <div class="steps">
    <section class="step" aria-labelledby="step-space">
      <header>
        <span class="number">1</span><h3 id="step-space">{label('ui.setup.space')}</h3>
        <span class="done found">{label('ui.setup.done')}</span>
      </header>
      <label class="field" for="space-name">{label('ui.setup.space.name')}</label>
      <input id="space-name" value={setup?.teamSpace ?? ''} readonly />
      <p class="hint">{label('ui.setup.space.hint')}</p>
    </section>

    <section class="step" aria-labelledby="step-contracts">
      <header>
        <span class="number">2</span><h3 id="step-contracts">{label('ui.setup.contracts')}</h3>
        <span class="chip">{label('ui.setup.required')}</span>
      </header>
      <label class="field" for="forge">{label('ui.setup.contracts.forge')}</label>
      <select id="forge" bind:value={forge} onchange={countContracts}>
        {#each FORGES as each (each)}<option value={each}>{label(`ui.setup.forge.${each}`)}</option>{/each}
      </select>
      <label class="field" for="repository">{label('ui.setup.contracts.repository')}</label>
      <input id="repository" class="mono" bind:value={repository}
        placeholder={forge === 'azure-devops' ? 'contoso/Payments/order-api' : 'payments/order-api'}
        onchange={countContracts} />
      <label class="field" for="contract-files">{label('ui.setup.contracts.files')}</label>
      <input id="contract-files" class="mono" bind:value={contractFiles} onchange={countContracts} />
      {#if found !== null}
        <p id="contracts-found" class:found={found > 0} role="status">
          {found > 0 ? label('ui.setup.contracts.found', found) : label('ui.setup.contracts.none')}
        </p>
      {/if}
      {#if truncated}
        <p id="contracts-truncated" class="hint">{label('ui.setup.contracts.truncated', label(`ui.setup.forge.${forge}`))}</p>
      {/if}
    </section>

    <section class="step wide" aria-labelledby="step-delivery">
      <header>
        <span class="number">3</span><h3 id="step-delivery">{label('ui.setup.delivery')}</h3>
        <span class="chip">{label('ui.setup.required')}</span>
      </header>
      <label class="choice">
        <input type="radio" name="delivery" value="pull-requests" bind:group={delivery} />
        <span>{label('ui.setup.delivery.pullRequests', label(`ui.setup.forge.${forge}`))}<small>{label(
          forge === 'github' ? 'ui.setup.delivery.pullRequests.hint' : 'ui.setup.delivery.pullRequests.token')}</small></span>
      </label>
      <label class="choice">
        <input type="radio" name="delivery" value="zip" bind:group={delivery} />
        <span>{label('ui.setup.delivery.zip')}<small>{label('ui.setup.delivery.zip.hint')}</small></span>
      </label>
      {#if delivery === 'pull-requests' && forge !== 'github'}
        <!-- Azure DevOps: Foundry opens pull requests with the token an administrator configured. -->
      {:else if delivery === 'pull-requests' && setup?.gitHubAppInstallation}
        <a class="primary button" href={setup.gitHubAppInstallation} target="_blank" rel="noopener">
          {label('ui.setup.delivery.install')}</a>
      {:else if delivery === 'pull-requests'}
        <p id="ask-administrator" class="hint">{label('ui.setup.delivery.askAdministrator')}</p>
      {/if}
    </section>

    <section class="step" aria-labelledby="step-microcks">
      <header>
        <span class="number">4</span><h3 id="step-microcks">{label('ui.setup.microcks')}</h3>
        <span class="chip optional">{label('ui.setup.optional')}</span>
      </header>
      <label class="field" for="microcks-url">{label('ui.setup.microcks.url')}</label>
      <input id="microcks-url" class="mono" bind:value={microcksUrl} placeholder="https://microcks.preprod.local" />
      <label class="field" for="service-account">{label('ui.setup.microcks.account')}</label>
      <input id="service-account" class="mono" bind:value={serviceAccount} />
      <div class="row">
        <button type="button" class="secondary" onclick={connect}>{label('ui.setup.microcks.connect')}</button>
        <button type="button" class="secondary" onclick={() => (microcks = 'skipped')}>{label('ui.setup.skip')}</button>
      </div>
      {#if microcks === 'connected'}
        <p id="microcks-connected" class="recorded">{label('ui.setup.microcks.connected', microcksUrl.trim())}</p>
      {:else}
        <p id="microcks-skipped" class="hint">{label('ui.setup.microcks.skipped')}</p>
      {/if}
    </section>

    <section class="step" aria-labelledby="step-traffic">
      <header>
        <span class="number">5</span><h3 id="step-traffic">{label('ui.setup.traffic')}</h3>
        <span class="chip optional">{label('ui.setup.optional')}</span>
      </header>
      <p class="text">{label('ui.setup.traffic.hint')}</p>
      <pre class="collector">{collector}</pre>
      <button type="button" class="secondary" onclick={() => (trafficSkipped = true)}>{label('ui.setup.skip')}</button>
      {#if trafficSkipped}<p class="hint">{label('ui.setup.traffic.skipped')}</p>{/if}
    </section>

    <section class="step wide" aria-labelledby="step-ai">
      <header>
        <span class="number">6</span><h3 id="step-ai">{label('ui.setup.ai')}</h3>
        <span class="chip optional">{label('ui.setup.optional')}</span>
      </header>
      <p id="ai-choice" class="text">{label('ui.setup.ai.none')} <span class="muted">· {label('ui.setup.ai.default')}</span></p>
      <p class="hint">{label('ui.setup.ai.hint')}</p>
    </section>

    <section class="step wide" aria-labelledby="step-compare">
      <h3 id="step-compare">{label('ui.setup.compare')}</h3>
      <table>
        <thead>
          <tr>
            <th>{label('ui.setup.compare.capability')}</th>
            <th>{label('ui.setup.compare.without')}</th>
            <th>{label('ui.setup.compare.with')}</th>
          </tr>
        </thead>
        <tbody>
          {#each CAPABILITIES as capability (capability)}
            <tr>
              <td>{label(`ui.setup.compare.${capability}`)}</td>
              <td class:muted={capability === 'mocks'}>{label(`ui.setup.compare.${capability}.without`)}</td>
              <td>{label(`ui.setup.compare.${capability}.with`)}</td>
            </tr>
          {/each}
        </tbody>
      </table>
    </section>
  </div>
</section>

<style>
  h2, h3 {
    margin: 0;
  }
  .heading {
    display: flex;
    flex-wrap: wrap;
    gap: 1em;
    align-items: flex-start;
    justify-content: space-between;
    margin-bottom: 1em;
  }
  .intro h2 {
    font-size: 1.25em;
  }
  .intro p {
    margin: 0.3em 0 0;
  }
  .actions {
    display: flex;
    gap: 0.6em;
  }
  button, .button {
    font: inherit;
    font-weight: 600;
    font-size: 0.9em;
    padding: 0.5em 1em;
    border-radius: 4px;
    cursor: pointer;
    text-decoration: none;
    display: inline-block;
  }
  .primary {
    background: var(--primary);
    color: var(--primary-ink);
    border: 1px solid var(--primary);
  }
  .secondary {
    background: var(--surface);
    color: var(--ink);
    border: 1px solid var(--ink);
  }
  .steps {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 1em;
    align-items: start;
  }
  .step {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1em 1.25em 1.25em;
  }
  .step.wide {
    grid-column: 1 / -1;
  }
  .step header {
    display: flex;
    align-items: center;
    gap: 0.75em;
    margin-bottom: 0.75em;
  }
  .step h3 {
    font-size: 1.15em;
    margin-right: auto;
  }
  .number {
    display: inline-grid;
    place-items: center;
    width: 1.7em;
    height: 1.7em;
    border-radius: 50%;
    background: var(--soft);
    font-size: 0.85em;
    font-weight: 600;
  }
  .chip {
    font-size: 0.75em;
    color: var(--muted);
    border: 1px solid var(--muted);
    border-radius: 999px;
    padding: 0.15em 0.6em;
  }
  .chip.optional {
    border-style: dashed;
  }
  .done, .found {
    color: var(--accepted);
    font-weight: 600;
  }
  .found::before {
    content: '✓ ';
  }
  .recorded {
    margin: 0.6em 0 0;
    font-size: 0.9em;
    color: var(--ink);
  }
  .field {
    display: block;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    margin: 0.6em 0 0.35em;
  }
  input:not([type='radio']) {
    font: inherit;
    width: 100%;
    box-sizing: border-box;
    padding: 0.55em 0.75em;
    border: 1px solid var(--muted);
    border-radius: 4px;
    background: var(--soft);
    color: var(--ink);
  }
  .mono, .collector, input.mono {
    font-family: var(--mono);
  }
  .hint {
    font-size: 0.85em;
    color: var(--muted);
    margin: 0.6em 0 0;
  }
  .text {
    margin: 0.2em 0 0.5em;
  }
  .muted {
    color: var(--muted);
  }
  #contracts-found {
    margin: 0.6em 0 0;
    font-size: 0.9em;
  }
  .choice {
    display: flex;
    gap: 0.75em;
    align-items: flex-start;
    margin: 0.5em 0 0.75em;
    cursor: pointer;
  }
  .choice small {
    display: block;
    color: var(--muted);
    font-size: 0.82em;
  }
  .row {
    display: flex;
    gap: 0.5em;
    margin-top: 0.9em;
  }
  .collector {
    background: var(--soft);
    border: 1px solid var(--line);
    border-radius: 4px;
    padding: 0.75em 1em;
    font-size: 0.85em;
    margin: 0 0 0.75em;
    white-space: pre-wrap;
  }
  table {
    width: 100%;
    border-collapse: collapse;
    margin-top: 0.75em;
    font-size: 0.9em;
  }
  th {
    text-align: left;
    font-size: 0.75em;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0.75em;
    border-bottom: 1px solid var(--line);
  }
  td {
    padding: 0.75em;
    border-bottom: 1px solid var(--line);
  }
  @media (max-width: 760px) {
    .steps {
      grid-template-columns: 1fr;
    }
  }
</style>
