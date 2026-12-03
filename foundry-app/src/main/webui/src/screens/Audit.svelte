<script>
  // The Audit screen (PRD §19, Audit des contrats; E1.9, E1.19), zone by zone:
  // the header with the ruleset the last audit ran — before any audit, the one
  // the team chose —, how many rules it disabled (E1.18) and
  // « Run audit » (1), the contracts audited
  // in Microcks and in git with their errors and warnings (2), the findings of
  // the contract selected, each explained with its rule and version, and its
  // SARIF report (3), and « Fix it » (4): the corrected version of that
  // contract as a minimal patch (E1.9, E1.15), previewed before its pull
  // request. Every figure comes from the HTTP resources.
  import { onMount } from 'svelte';
  import { AUDITS, RULES, disabledText, explanation, findingsPath, lastAudit, messageParts, sarifPath, sourceFile, sourceText, tally,
    where } from '../lib/audit.js';
  import { correctionPath, fixSummary } from '../lib/correction.js';
  import AuditCorrection from './AuditCorrection.svelte';

  let { api, label, labels, onAudited, onRefusal, onClear } = $props();

  let overview = $state(null);
  let selected = $state(null);
  let audit = $state(null);
  let running = $state(false);
  let chosen = $state(null);
  let ruleset = $derived(overview?.ruleset || chosen || '—');
  let selectedRuleset = $derived(overview?.contracts.find(contract => contract.key === selected)?.ruleset ?? ruleset);
  let correction = $state(null);
  let uncorrectable = $state('');
  let correcting = $state(false);

  async function show(key) {
    selected = key;
    audit = key ? await api.ask(findingsPath(key)) : null;
    correction = null;
    uncorrectable = '';
    if (key) {
      api.ask(correctionPath(key)).then(answer => {
        correction = selected === key ? answer : correction;
      }).catch(error => {
        uncorrectable = selected === key ? error.message : uncorrectable;
      });
    }
  }

  async function listed(answer) {
    overview = answer;
    if (!answer.ruleset) {
      api.ask(RULES).then(rules => { chosen = rules.ruleset; }).catch(() => { chosen = null; });
    }
    onAudited(answer);
    const kept = answer.contracts.find(contract => contract.key === selected) ?? answer.contracts[0];
    await show(kept?.key ?? null);
  }

  async function run() {
    running = true;
    try {
      await listed(await api.ask(AUDITS, { method: 'POST' }));
      onClear();
    } catch (error) {
      onRefusal(error.message);
    } finally {
      running = false;
    }
  }

  async function open(key) {
    try {
      await show(key);
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }

  onMount(() => api.ask(AUDITS).then(listed).catch(error => onRefusal(error.message)));
</script>

{#if correcting && correction}
<AuditCorrection {api} {label} {labels} preview={correction} onBack={() => (correcting = false)} />
{:else}
<section id="audit" class="audit" aria-label={label('ui.tab.audit')}>
  <header class="zone heading">
    <div class="intro">
      <h2>{label('ui.audit.title')}</h2>
      <p>{label('ui.audit.intro')}</p>
    </div>
    <div class="actions">
      <span id="ruleset" class="ruleset">{label('ui.audit.ruleset', ruleset)}</span>
      {#if disabledText(label, overview)}
        <span id="disabled-rules" class="disabled-rules"
          title={label('ui.audit.disabledList', overview.disabledRules.join(', '))}>{disabledText(label, overview)}</span>
      {/if}
      <button type="button" class="primary" onclick={run} disabled={running}>
        {running ? label('ui.audit.running') : label('ui.audit.run')}</button>
    </div>
  </header>

  <section class="zone card" aria-label={label('ui.audit.contracts')}>
    {#each overview?.unreached ?? [] as source (source)}
      <p class="unreached" role="status">{label(`ui.audit.unreached.${source}`)}</p>
    {/each}
    {#if overview?.unreadable?.length}
      <p id="unreadable" class="unreached" role="status">{label('ui.audit.unreadable',
        overview.unreadable.join(', '))}</p>
    {/if}
    <table id="audited-contracts">
      <thead>
        <tr>
          <th scope="col">{label('ui.audit.column.api')}</th>
          <th scope="col">{label('ui.audit.column.source')}</th>
          <th scope="col">{label('ui.audit.column.errors')}</th>
          <th scope="col">{label('ui.audit.column.warnings')}</th>
          <th scope="col">{label('ui.audit.column.lastAudit')}</th>
          <th scope="col"><span class="hidden">{label('ui.audit.column.action')}</span></th>
        </tr>
      </thead>
      <tbody>
        {#each overview?.contracts ?? [] as contract (contract.key)}
          {@const errors = tally(contract.errors, 'error')}
          {@const warnings = tally(contract.warnings, 'warning')}
          <tr class:selected={contract.key === selected}>
            <td class="api-cell"><span class="protocol">REST</span><span class="api">{contract.apiName}
              {contract.apiVersion}</span>{#if contract.common}<span class="common" role="note"
                title={label('ui.ownership.commonWarning', `${contract.apiName} ${contract.apiVersion}`)}>
                {label('ui.ownership.commonChip')}</span>{/if}</td>
            <td class="source" title={sourceFile(contract) ? label('ui.audit.sourceFile', sourceFile(contract))
              : undefined}>{sourceText(label, contract, overview.contracts)}</td>
            <td class="errors"><span class="tally {errors.kind}">{errors.mark} {errors.count}</span></td>
            <td class="warnings"><span class="tally {warnings.kind}">{warnings.mark} {warnings.count}</span></td>
            <td class="when">{lastAudit(label, contract.auditedAt)}</td>
            <td class="action">
              {#if contract.key === selected}
                <strong>{label('ui.audit.selected')}</strong>
              {:else}
                <a href={`#${encodeURIComponent(contract.key)}`}
                  aria-label={label('ui.audit.openContract', `${contract.apiName} ${contract.apiVersion}`,
                    sourceText(label, contract, overview.contracts))}
                  onclick={event => { event.preventDefault(); open(contract.key); }}>{label('ui.audit.open')}</a>
              {/if}
            </td>
          </tr>
        {:else}
          <tr><td colspan="6" class="empty">{label('ui.audit.none')}</td></tr>
        {/each}
      </tbody>
    </table>
    {#each (overview?.contracts ?? []).filter(contract => contract.common) as contract (contract.key)}
      <p class="common-note" role="note"><span class="common">{label('ui.ownership.commonChip')}</span>
        {label('ui.ownership.commonWarning', `${contract.apiName} ${contract.apiVersion}`)}</p>
    {/each}
  </section>

  {#if audit}
    <div class="columns" class:alone={audit.findings.length === 0}>
      <section id="findings" class="zone card findings" aria-labelledby="findings-title">
        <div class="findings-header">
          <h3 id="findings-title">{label('ui.audit.findings', `${audit.apiName} ${audit.apiVersion}`)}</h3>
          <a class="sarif" href={api.url(sarifPath(audit.key))} data-download download>{label('ui.audit.sarif')}</a>
        </div>
        <table>
          <thead>
            <tr>
              <th scope="col">{label('ui.audit.column.rule')}</th>
              <th scope="col">{label('ui.audit.column.where')}</th>
              <th scope="col">{label('ui.audit.column.level')}</th>
            </tr>
          </thead>
          <tbody>
            {#each audit.findings as finding, index (index)}
              {@const place = where(label, finding)}
              <tr class="finding {finding.level}">
                <td class="rule">
                  <span class="message">{#each messageParts(labels, finding) as part, at (at)}{#if part.code}<code
                    >{part.text}</code>{:else}{part.text}{/if}{/each}</span>
                  <span class="why">{explanation(label, finding)}</span>
                </td>
                <td class="where">{#if place.code}<code>{place.text}</code>{:else}{place.text}{/if}</td>
                <td class="level"><span class="tally {finding.level}">{finding.level === 'error' ? '✕' : '!'}
                  {label(`ui.audit.level.${finding.level}`)}</span></td>
              </tr>
            {:else}
              <tr><td colspan="3" class="empty">{label('ui.audit.clean', selectedRuleset)}</td></tr>
            {/each}
          </tbody>
        </table>
      </section>

      {#if audit.findings.length}
      <section id="fix" class="zone card fix" aria-labelledby="fix-title">
        <h3 id="fix-title">{label('ui.correction.title')}</h3>
        <p class="intro">{label('ui.correction.intro')}</p>
        <fieldset>
          <legend class="hidden">{label('ui.correction.title')}</legend>
          <label class="option">
            <input type="radio" name="fix" value="propose" checked>
            <span><span class="choice">{label('ui.correction.propose')}</span>
              <span class="detail">{fixSummary(label, correction)}</span></span>
          </label>
          <label class="option unavailable">
            <input type="radio" name="fix" value="recreate" disabled>
            <span><span class="choice">{label('ui.correction.recreate')}</span>
              <span class="detail">{label('ui.correction.recreate.detail')}</span></span>
          </label>
        </fieldset>
        <button type="button" class="primary" disabled={!correction || correction.corrected === 0}
          onclick={() => (correcting = true)}>{label('ui.correction.preview')}</button>
        {#if correction && correction.corrected === 0}
          <p class="hint" role="status">{label('ui.correction.nothing')}</p>
        {/if}
        {#if uncorrectable}<p class="hint" role="status">{uncorrectable}</p>{/if}
      </section>
      {/if}
    </div>
  {/if}
</section>
{/if}

<style>
  h2, h3 {
    margin: 0;
  }
  code {
    font-family: var(--mono);
    font-size: 0.9em;
  }
  .hidden {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip: rect(0 0 0 0);
    white-space: nowrap;
  }
  .heading {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: space-between;
    gap: 0.75em 1.5em;
    margin-bottom: 0.75em;
  }
  .heading h2 {
    font-size: 1.3em;
  }
  .heading p {
    margin: 0.15em 0 0;
  }
  .actions {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.75em;
  }
  .ruleset {
    font-size: 0.85em;
    padding: 0.3em 0.75em;
    border: 1px solid var(--muted);
    border-radius: 999px;
    background: var(--surface);
  }
  .disabled-rules {
    font-size: 0.85em;
    color: var(--muted);
  }
  button {
    font: inherit;
    font-weight: 600;
    border-radius: 4px;
    padding: 0.55em 1.1em;
    cursor: pointer;
  }
  .primary {
    color: var(--primary-ink);
    background: var(--primary);
    border: 1px solid var(--primary);
  }
  .primary:disabled {
    opacity: 0.7;
    cursor: default;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1.25em 1em;
    min-width: 0;
    margin-bottom: 1em;
    overflow-x: auto;
  }
  table {
    width: 100%;
    border-collapse: collapse;
    font-size: 0.95em;
  }
  th {
    text-align: left;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0.5em 0.75em 0.75em;
    border-bottom: 1px solid var(--line);
  }
  td {
    padding: 0.8em 0.75em;
    border-bottom: 1px solid var(--line);
    vertical-align: middle;
  }
  tbody tr:last-child td {
    border-bottom: none;
  }
  .api-cell {
    white-space: nowrap;
  }
  .protocol {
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
  .common {
    margin-left: 0.5em;
    font-size: 0.8em;
    color: var(--ai);
    border: 1px dashed var(--ai);
    border-radius: 999px;
    padding: 0.1em 0.6em;
    white-space: nowrap;
  }
  .tally {
    font-weight: 600;
    white-space: nowrap;
  }
  .tally.error {
    color: var(--rejected);
  }
  .tally.warning {
    color: var(--ai);
  }
  .tally.none {
    color: var(--accepted);
  }
  .action {
    text-align: left;
    white-space: nowrap;
  }
  .action a, .sarif {
    color: var(--primary);
    font-weight: 600;
  }
  .unreached {
    margin: 0 0 0.75em;
    padding: 0.5em 0.75em;
    background: var(--banner);
    border: 1px solid var(--banner-line);
    border-radius: 6px;
    font-size: 0.9em;
  }
  .empty {
    color: var(--muted);
  }
  .columns {
    display: grid;
    grid-template-columns: minmax(0, 1.6fr) minmax(0, 1fr);
    gap: 1em;
    align-items: start;
  }
  .columns.alone {
    grid-template-columns: minmax(0, 1fr);
  }
  .common-note {
    margin: 0.75em 0.75em 0;
    font-size: 0.85em;
    color: var(--muted);
  }
  .common-note .common {
    margin: 0 0.4em 0 0;
  }
  .findings-header {
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    justify-content: space-between;
    gap: 0.5em 1em;
    margin: 0 0.75em 0.75em 0;
  }
  .findings-header h3 {
    font-size: 1.25em;
    padding-left: 0.1em;
  }
  .sarif {
    font-size: 0.9em;
  }
  .rule .message {
    display: block;
  }
  .rule .why {
    display: block;
    margin-top: 0.2em;
    font-size: 0.85em;
    color: var(--muted);
  }
  .where {
    white-space: nowrap;
  }
  .level {
    white-space: nowrap;
  }
  .fix h3 {
    font-size: 1.25em;
    margin-bottom: 0.6em;
  }
  .fix .intro {
    margin: 0 0 0.9em;
  }
  fieldset {
    border: none;
    margin: 0 0 1.1em;
    padding: 0;
    display: grid;
    gap: 0.9em;
  }
  .option {
    display: flex;
    gap: 0.75em;
    align-items: flex-start;
    cursor: pointer;
  }
  .option input {
    margin: 0.3em 0 0;
    accent-color: var(--primary);
  }
  .option.unavailable {
    cursor: default;
  }
  .choice {
    display: block;
  }
  .detail {
    display: block;
    margin-top: 0.2em;
    font-size: 0.85em;
    color: var(--muted);
  }
  .hint {
    margin: 0.75em 0 0;
    font-size: 0.85em;
    color: var(--muted);
  }
  @media (max-width: 760px) {
    .columns {
      grid-template-columns: minmax(0, 1fr);
    }
  }
</style>
