<script>
  // The Settings screen (PRD §19), zone 1 and zone 2 « Divergence handling »
  // (E2.6, E2.10, E2.13, §10, §14): how the team space follows its divergences
  // up — its mode, checked, with what each one does, the APIs that override it,
  // how its contracts are updated and how each rule is treated — read from its
  // team folder. The page changes nothing: the person changes
  // .foundry/config.yaml in her team folder, by a pull request.
  import { onMount } from 'svelte';
  import { FOLLOW_UPS, MODES } from '../lib/followUp.js';

  let { api, label, teamSpace = '', onRefusal } = $props();

  let handling = $state(null);

  onMount(() => {
    api.ask(FOLLOW_UPS).then(answer => { handling = answer; }).catch(error => onRefusal(error.message));
  });
</script>

<section id="settings" class="settings" aria-labelledby="settings-title">
  <header class="heading">
    <h2 id="settings-title">{label('ui.settings.heading')}</h2>
    <p>{label('ui.settings.intro', teamSpace || '—')}</p>
  </header>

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
</section>

<style>
  h2, h3 {
    margin: 0;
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
    max-width: 44em;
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
  .mode {
    display: flex;
    gap: 0.6em;
    align-items: flex-start;
  }
  .mode .hint {
    display: block;
    font-size: 0.9em;
  }
  input[type='radio'] {
    margin-top: 0.25em;
    accent-color: var(--primary);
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
  code {
    font-family: var(--mono);
    font-size: 0.9em;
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
</style>
