<script>
  // The Settings screen (PRD §19), zones 1 to 6. Zone 2 « Divergence handling »
  // (E2.6, E2.10, E2.13, §10, §14): how the team space follows its divergences
  // up, read from its team folder. Zone 3 « Outputs » (E1.5): a pull request on
  // each forge the space has a repository on, and the ZIP, always. Zone 4
  // « Language »: the language of the space's pull requests and reports (§10,
  // §11 Languages); the interface language stays the one each person picks in
  // the shell. Zone 5 « Retention » (§11 Données, H3). Zone 6 « Microcks »: the
  // instance's Microcks and whether it answers, asked on its own so that an
  // unreachable Microcks holds no other zone back (NFR-003). « Save » proposes
  // the changed language and retention as one pull request on
  // .foundry/config.yaml (E5.3): Foundry writes nothing until a person opens it.
  import { onMount } from 'svelte';
  import { FOLLOW_UPS, MODES } from '../lib/followUp.js';
  import { chosenRepository, diffKind, diffLine, forgeName, repositoryOption } from '../lib/context.js';
  import { LANGUAGES, MICROCKS_CONNECTION, SPACE_SETTINGS, TEAM_FOLDER, changedSettings, microcksStatus,
    outputs, refusedField } from '../lib/settings.js';

  let { api, label, teamSpace = '', onRefusal } = $props();

  let handling = $state(null);
  let folder = $state(null);
  let read = $state(null);
  let microcks = $state(undefined);
  let language = $state('en');
  let retention = $state('7');
  let preview = $state(null);
  let change = $state(null);
  let opened = $state(null);
  let refused = $state(null);
  let unchanged = $state(false);
  let target = $state('');
  let base = $state('main');

  let offered = $derived(outputs(folder?.repositories));
  let chosen = $derived(target ? chosenRepository(target) : null);
  let status = $derived(microcksStatus(microcks));

  onMount(() => {
    api.ask(FOLLOW_UPS).then(answer => { handling = answer; }).catch(error => onRefusal(error.message));
    api.ask(TEAM_FOLDER).then(answer => {
      folder = answer;
      target = answer.repositories.length ? repositoryOption(answer.repositories[0]) : '';
    }).catch(error => onRefusal(error.message));
    api.ask(SPACE_SETTINGS).then(answer => {
      read = answer;
      language = answer.languageValid ? answer.language : '';
      retention = answer.retentionDays;
    }).catch(error => onRefusal(error.message));
    api.ask(MICROCKS_CONNECTION).then(answer => { microcks = answer; }).catch(() => { microcks = null; });
  });

  function forget() {
    preview = null;
    change = null;
    opened = null;
    refused = null;
    unchanged = false;
  }

  // The refusal is shown by the shell, and again next to what was refused.
  function refuse(where, error) {
    refused = { where, message: error.message };
    onRefusal(error.message);
  }

  async function save() {
    forget();
    const changed = changedSettings(read, language, retention);
    if (!Object.keys(changed).length) {
      unchanged = true;
      return;
    }
    try {
      preview = await api.post(`${SPACE_SETTINGS}/preview`, changed);
      change = changed;
    } catch (error) {
      refuse(refusedField(error.reason, changed), error);
    }
  }

  async function open() {
    try {
      refused = null;
      opened = await api.post(`${SPACE_SETTINGS}/pull-request`, { ...change, forge: chosen.forge,
        repository: chosen.name, base });
    } catch (error) {
      refuse('open', error);
    }
  }
</script>

<section id="settings" class="settings" aria-labelledby="settings-title">
  <header class="heading">
    <div>
      <h2 id="settings-title">{label('ui.settings.heading')}</h2>
      <p>{label('ui.settings.intro', teamSpace || '—')}</p>
    </div>
    <div class="save">
      <button type="button" class="primary" onclick={save} disabled={!read}>{label('ui.settings.save')}</button>
      {#if unchanged}<p class="hint" role="status">{label('ui.settings.unchanged')}</p>{/if}
    </div>
  </header>

  <div class="zones">
    <section id="divergence-handling" class="card" aria-labelledby="divergence-handling-title">
      <h3 id="divergence-handling-title">{label('ui.settings.divergences')}</h3>
      <p class="intro">{label('ui.settings.divergences.intro')}</p>
      {#if handling}
        <fieldset>
          <legend class="hidden">{label('ui.settings.divergences')}</legend>
          {#each MODES as mode (mode)}
            <label class="mode">
              <input type="radio" name="divergence-mode" value={mode} checked={handling.mode === mode} disabled
                aria-describedby={`mode-${mode}-hint`} />
              <span><span class="name">{label(`ui.settings.mode.${mode}`)}</span>
                <span id={`mode-${mode}-hint`} class="hint">{label(`ui.settings.mode.${mode}.hint`)}</span></span>
            </label>
          {/each}
        </fieldset>

        <div class="scroll">
          <table id="divergence-overrides">
            <thead>
              <tr><th scope="col">{label('ui.settings.api')}</th><th scope="col">{label('ui.settings.override')}</th></tr>
            </thead>
            <tbody>
              {#each handling.apis as override (`${override.apiName} ${override.apiVersion}`)}
                <tr>
                  <td><code class="api">{override.apiName} {override.apiVersion}</code></td>
                  <td>{label(`ui.settings.mode.${override.mode}`)}</td>
                </tr>
              {:else}
                <tr><td colspan="2" class="muted">{label('ui.settings.noOverride')}</td></tr>
              {/each}
            </tbody>
          </table>
        </div>

        <p id="divergence-update"><span class="key">{label('ui.settings.update')}</span>
          {label(`ui.settings.update.${handling.update}`)}</p>

        <div class="scroll">
          <table id="divergence-rules">
            <thead>
              <tr><th scope="col">{label('ui.settings.rule')}</th><th scope="col">{label('ui.settings.treatment')}</th></tr>
            </thead>
            <tbody>
              {#each handling.rules as rule (rule.rule)}
                <tr class={rule.treatment}>
                  <td><code>{rule.rule}</code></td>
                  <td>{label(`ui.settings.treatment.${rule.treatment}`)}</td>
                </tr>
              {/each}
            </tbody>
          </table>
        </div>
      {/if}
      <p class="hint read-only">{label('ui.settings.readOnly')}</p>
    </section>

    <section id="outputs" class="card" aria-labelledby="outputs-title">
      <h3 id="outputs-title">{label('ui.settings.outputs')}</h3>
      <label class="option">
        <input type="checkbox" checked={offered.github} disabled aria-describedby="output-github-hint" />
        <span><span class="name">{label('ui.settings.outputs.github')}</span>
          <span id="output-github-hint" class="hint mono">{label('ui.settings.outputs.branch')}</span></span>
      </label>
      <label class="option">
        <input type="checkbox" checked={offered.zip} disabled aria-describedby="output-zip-hint" />
        <span><span class="name">{label('ui.settings.outputs.zip')}</span>
          <span id="output-zip-hint" class="hint">{label('ui.settings.outputs.zipHint')}</span></span>
      </label>
      <label class="option" class:off={!offered.azureDevOps}>
        <input type="checkbox" checked={offered.azureDevOps} disabled aria-describedby="output-azure-hint" />
        <span><span class="name">{label('ui.settings.outputs.azure')}</span>
          <span id="output-azure-hint" class="hint">{label(offered.azureDevOps ? 'ui.settings.outputs.branch'
            : 'ui.settings.outputs.notAllowed')}</span></span>
      </label>
      <label class="field" for="output-target">{label('ui.settings.outputs.target')}</label>
      <input id="output-target" class="mono" type="text" readonly value={offered.target}
        placeholder={label('ui.settings.outputs.noRepository')} />
      <p class="hint small">{label('ui.settings.outputs.hint')}</p>
    </section>

    <section id="space-language" class="card wide" aria-labelledby="space-language-title">
      <h3 id="space-language-title">{label('ui.settings.language')}</h3>
      <p class="intro">{label('ui.settings.language.intro')}</p>
      <label class="field" for="space-language-choice">{label('ui.settings.language.field')}</label>
      <select id="space-language-choice" class="narrow" bind:value={language} disabled={!read} onchange={forget}>
        {#if read && !read.languageValid}<option value="">—</option>{/if}
        {#each LANGUAGES as code (code)}<option value={code}>{label(`ui.settings.language.${code}`)}</option>{/each}
      </select>
      {#if read && !read.languageValid}
        <p class="refused" role="alert">{label('ui.settings.language.invalid', read.language)}</p>
      {/if}
      {#if refused?.where === 'language'}<p class="refused" role="alert">{refused.message}</p>{/if}
      <p class="hint small">{label('ui.settings.language.interface')}</p>
    </section>

    <section id="retention" class="card" aria-labelledby="retention-title">
      <h3 id="retention-title">{label('ui.settings.retention')}</h3>
      <span class="chip">{label('ui.settings.retention.default')}</span>
      <label class="field" for="retention-days">{label('ui.settings.retention.field')}</label>
      <span class="days narrow">
        <input id="retention-days" type="text" inputmode="numeric" bind:value={retention} disabled={!read} oninput={forget}
          aria-describedby="retention-unit retention-hint" />
        <span id="retention-unit">{label('ui.settings.retention.days')}</span>
      </span>
      {#if read && !read.retentionValid}
        <p class="refused" role="alert">{label('ui.settings.retention.invalid', read.retentionDays,
          read.retentionMinimum, read.retentionMaximum)}</p>
      {/if}
      {#if refused?.where === 'retention'}<p class="refused" role="alert">{refused.message}</p>{/if}
      <p id="retention-hint" class="hint small">{label('ui.settings.retention.hint', read?.retentionMinimum ?? 1,
        read?.retentionMaximum ?? 30)}</p>
    </section>

    <section id="microcks" class="card" aria-labelledby="microcks-title">
      <div class="title-line">
        <h3 id="microcks-title">{label('ui.settings.microcks')}</h3>
        <span id="microcks-status" class={`status ${status}`} role="status">{label(`ui.settings.microcks.${status}`)}</span>
      </div>
      <label class="field" for="microcks-url">{label('ui.settings.microcks.url')}</label>
      <input id="microcks-url" class="mono" type="text" readonly value={microcks?.url ?? ''}
        placeholder={label('ui.settings.microcks.none')} />
      <label class="field" for="microcks-account">{label('ui.settings.microcks.account')}</label>
      <input id="microcks-account" class="mono" type="text" readonly value={microcks?.serviceAccount ?? ''} />
      {#if status === 'unreachable'}<p class="warning">{label('ui.settings.microcks.unreachableHint')}</p>{/if}
      <p class="hint small">{label('ui.settings.microcks.hint')}</p>
    </section>
  </div>

  {#if preview}
    <section class="change" aria-labelledby="settings-change-heading">
      <h3 id="settings-change-heading">{label('ui.context.preview')}</h3>
      <p class="intro">{label('ui.context.previewIntro')}</p>
      <div class="chips">
        {#if chosen}<span class="chip">{label('ui.context.target')} <code>{chosen.name}</code></span>{/if}
        <span class="chip">{label('ui.context.base')} <code>{base}</code></span>
        <span class="chip">{label('ui.context.branch')} <code>{preview.branch}</code></span>
      </div>
      <div class="top">
        <section class="card" aria-labelledby="settings-files-heading">
          <h4 id="settings-files-heading">{label('ui.preview.files', 1)}</h4>
          <div class="file">
            <code>{preview.path}</code>
            <span class="file-line">
              <span class="file-status">{label('ui.preview.file.modified')}</span>
              <span class="lines"><span class="added-count">+{preview.addedLines}</span> <span
                class="removed-count">−{preview.removedLines}</span></span>
            </span>
          </div>
        </section>
        <section class="card" aria-labelledby="settings-diff-heading">
          <h4 id="settings-diff-heading"><code>{preview.path}</code></h4>
          <pre id="settings-diff">{#each preview.diff as line, index (index)}<div class={diffKind(line)}>{diffLine(line)}</div>{/each}</pre>
        </section>
      </div>
      <section class="card pull-request" aria-labelledby="settings-pull-request-heading">
        <h4 id="settings-pull-request-heading">{label('ui.preview.pullRequest')}</h4>
        <label class="field" for="settings-change-title">{label('ui.preview.title')}</label>
        <input id="settings-change-title" type="text" readonly value={preview.title}>
        <label class="field" for="settings-body">{label('ui.preview.description')}</label>
        <textarea id="settings-body" rows="3" readonly value={preview.body}></textarea>
        {#if folder?.repositories.length}
          <div class="target">
            <div>
              <label class="field" for="settings-target">{label('ui.context.target')}</label>
              <select id="settings-target" bind:value={target}>
                {#each folder.repositories as repository (repositoryOption(repository))}
                  <option value={repositoryOption(repository)}>{repository.name}</option>
                {/each}
              </select>
            </div>
            <div>
              <label class="field" for="settings-base">{label('ui.context.base')}</label>
              <input id="settings-base" type="text" bind:value={base}>
            </div>
            <button type="button" class="primary" onclick={open}>{label('ui.context.open', forgeName(chosen.forge))}</button>
          </div>
        {:else}
          <p class="hint">{label('ui.context.noRepository')}</p>
        {/if}
        {#if refused?.where === 'open'}<p class="refused" role="alert">{refused.message}</p>{/if}
        {#if opened}
          <p class="opened" role="status">{label('ui.context.opened')} <a href={opened.address}>{opened.address}</a></p>
        {/if}
      </section>
    </section>
  {/if}
</section>

<style>
  h2, h3, h4 {
    margin: 0;
  }
  .heading {
    display: flex;
    justify-content: space-between;
    align-items: flex-start;
    gap: 1em;
    margin-bottom: 1em;
  }
  .heading h2 {
    font-size: 1.3em;
  }
  .heading p {
    margin: 0.15em 0 0;
  }
  .save {
    text-align: right;
  }
  .save .hint {
    margin: 0.4em 0 0;
    font-size: 0.85em;
  }
  .zones {
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
    gap: 1em;
    align-items: start;
  }
  .wide {
    grid-column: 1 / -1;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1.25em 1.25em 1.5em;
    min-width: 0;
  }
  .card h3 {
    font-size: 1.15em;
  }
  .intro, .hint, .muted {
    color: var(--muted);
  }
  .intro {
    margin: 0.25em 0 0.75em;
  }
  .small {
    font-size: 0.85em;
    margin: 0.75em 0 0;
  }
  fieldset {
    border: 0;
    margin: 0 0 1em;
    padding: 0;
    display: grid;
    gap: 0.6em;
  }
  .hidden {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip: rect(0 0 0 0);
  }
  .mode, .option {
    display: flex;
    gap: 0.6em;
    align-items: flex-start;
  }
  .option {
    margin-top: 0.75em;
  }
  .mode .hint, .option .hint {
    display: block;
    font-size: 0.9em;
  }
  .option.off .name {
    color: var(--muted);
  }
  input[type='radio'], input[type='checkbox'] {
    margin-top: 0.25em;
    accent-color: var(--primary);
  }
  .field {
    display: block;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    margin: 1em 0 0.35em;
  }
  input[type='text'], select, textarea {
    display: block;
    width: 100%;
    box-sizing: border-box;
    font: inherit;
    color: var(--ink);
    padding: 0.5em 0.75em;
    border: 1px solid var(--line);
    border-radius: 4px;
    background: var(--soft);
  }
  .narrow {
    max-width: 16em;
  }
  .mono, code {
    font-family: var(--mono);
  }
  code {
    font-size: 0.9em;
  }
  .days {
    display: flex;
    align-items: center;
    gap: 0.5em;
  }
  .days input {
    width: 6em;
  }
  .chip {
    display: inline-block;
    margin-top: 0.5em;
    font-size: 0.8em;
    border: 1px dashed var(--ai);
    color: var(--ai);
    border-radius: 999px;
    padding: 0.1em 0.7em;
  }
  .chips .chip {
    border-style: solid;
    border-color: var(--muted);
    color: var(--ink);
    margin: 0 0.4em 0 0;
  }
  .title-line {
    display: flex;
    justify-content: space-between;
    align-items: center;
    gap: 0.5em;
  }
  .status {
    font-size: 0.8em;
    font-weight: 600;
    border-radius: 999px;
    padding: 0.1em 0.7em;
    border: 1px solid var(--muted);
    color: var(--muted);
  }
  .status.reachable {
    border-color: var(--accepted);
    color: var(--accepted);
  }
  .status.unreachable, .status.unknown {
    border-color: var(--rejected);
    color: var(--rejected);
  }
  .warning {
    margin: 0.75em 0 0;
    font-size: 0.9em;
    color: var(--rejected);
  }
  button {
    font: inherit;
    font-weight: 600;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--muted);
    border-radius: 4px;
    padding: 0.5em 1.1em;
    cursor: pointer;
  }
  button:disabled {
    cursor: default;
    opacity: 0.6;
  }
  .primary {
    color: var(--primary-ink);
    background: var(--primary);
    border-color: var(--primary);
  }
  .scroll {
    overflow-x: auto;
  }
  table {
    width: 100%;
    border-collapse: collapse;
    margin: 0.5em 0 1em;
  }
  th {
    text-align: left;
    font-size: 0.8em;
    letter-spacing: 0.04em;
    text-transform: uppercase;
    color: var(--muted);
    border-bottom: 1px solid var(--line);
    padding: 0.4em 0.5em;
  }
  td {
    border-bottom: 1px solid var(--line);
    padding: 0.5em;
  }
  .key {
    font-weight: 600;
    margin-right: 0.5em;
  }
  tr.ignore td {
    color: var(--muted);
  }
  .read-only {
    margin: 0;
    font-size: 0.9em;
  }
  .refused {
    font-size: 0.85em;
    color: var(--rejected);
    margin: 0.6em 0 0;
  }
  .change {
    margin-top: 1.5em;
  }
  .chips {
    margin: 0.5em 0 1em;
  }
  .top {
    display: grid;
    grid-template-columns: minmax(14em, 1fr) minmax(0, 2.2fr);
    gap: 1em;
    align-items: start;
  }
  .file {
    display: grid;
    gap: 0.3em;
    margin-top: 0.5em;
    padding: 0.6em 0.9em;
    border: 1px solid var(--primary);
    border-radius: 4px;
    background: var(--selected);
    overflow-wrap: anywhere;
  }
  .file-line {
    display: flex;
    gap: 0.5em;
    font-size: 0.85em;
  }
  .file-status {
    font-weight: 600;
    color: var(--ai);
  }
  .lines {
    font-family: var(--mono);
  }
  .added-count {
    color: var(--accepted);
  }
  .removed-count {
    color: var(--rejected);
  }
  #settings-diff {
    max-height: 28em;
    overflow: auto;
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.5em 0;
    font-family: var(--mono);
    font-size: 0.8em;
    margin: 0.5em 0 0;
  }
  #settings-diff div {
    padding: 0 0.75em;
    white-space: pre;
  }
  #settings-diff .added {
    background: var(--added);
    color: var(--accepted);
  }
  #settings-diff .removed {
    background: var(--removed);
    color: var(--rejected);
  }
  .pull-request {
    margin-top: 1em;
  }
  .target {
    display: grid;
    grid-template-columns: minmax(0, 2fr) minmax(0, 1fr) auto;
    gap: 0.75em;
    align-items: end;
    margin-top: 0.5em;
  }
  .opened {
    margin: 0.75em 0 0;
    font-weight: 600;
    color: var(--accepted);
  }
  .opened a {
    color: var(--primary);
  }
  @media (max-width: 960px) {
    .zones, .top, .target {
      grid-template-columns: 1fr;
    }
  }
</style>
