<script>
  // The Context screen (PRD §19, Contexte; E5.3): the header (zone 1), the
  // algorithms of the catalogue with their version and whether the team keeps
  // each one on (zone 2, E1.12, read only), under them the audit rules of the
  // team with their levels (E1.18), the
  // dictionaries of the team (zone 3), its memory (zone 4, E4.2: the values the
  // team confirmed by correcting proposals, promoted by pull request or
  // discarded for good; and the values seen in the team's traffic that its
  // dictionaries lack, E4.7, promoted into their dictionary by pull request
  // or discarded for good), in zone 5 the skills and agents of the company and of
  // the team with where each comes from and its effect, the refused files with
  // their reason (E4.1, read only: they act only through the AI and change by
  // pull request), and in zone 6 the AI engines the
  // instance enables for this space with the one the space uses (E4.5, read
  // only), a link to their Administration, and its confidence threshold.
  // An edit is never written by Foundry: it is previewed as the pull request
  // it would open (the zones 2 to 4 of Prévisualisation avant PR), then opened
  // by the person onto a repository their team space allows. Foundry refuses
  // an edit a generation could not read; the screen shows its refusal.
  import { onMount } from 'svelte';
  import { aiEngineRows, algorithmDescription, algorithmKey, algorithmState, algorithmVersion, chosenRepository, diffKind, diffLine, engineName, forgeName, repositoryOption, thresholdText,
    valueCount, memoryKey, seenTimes, skillCommit, skillOrigin, skillRefusal, trafficValueKey, usesAi, flagMessages, editorFlags } from '../lib/context.js';
  import { RULES, ruleTitle, settingMark } from '../lib/audit.js';

  let { api, label, onRefusal, onClear, onAdministration = () => {} } = $props();

  let folder = $state(null);
  let editing = $state(null);
  let text = $state('');
  let threshold = $state('0.80');
  let change = $state(null);
  let preview = $state(null);
  // What the preview was made from ('dictionary', 'threshold', 'memory'…), like
  // refused.where: the editor shows the flags of its own preview only.
  let previewFrom = $state(null);
  let target = $state('');
  let base = $state('main');
  let opened = $state(null);
  let refused = $state(null);
  let rules = $state(null);
  let algorithms = $state(null);
  let aiEngines = $state(null);
  let memory = $state(null);
  let memoryNote = $state(null);
  let trafficValues = $state(null);
  let skills = $state(null);

  let chosen = $derived(target ? chosenRepository(target) : null);
  // A value of a team dictionary that looks like a credential is only flagged
  // (E1.10): the change still leaves, the screen shows Foundry's warning.
  let flags = $derived(flagMessages(preview));

  async function load() {
    try {
      folder = await api.ask('/api/team-folder');
      threshold = folder.confidenceThresholdValid ? folder.confidenceThreshold : '0.80';
      target = folder.repositories.length ? repositoryOption(folder.repositories[0]) : '';
      onClear();
    } catch (error) {
      onRefusal(error.message);
    }
  }

  function edit(dictionary) {
    editing = dictionary.name;
    text = dictionary.text;
    forget();
  }

  function cancel() {
    editing = null;
    forget();
  }

  function forget() {
    change = null;
    preview = null;
    previewFrom = null;
    opened = null;
    refused = null;
  }

  // The refusal is shown by the shell, and again next to what was refused.
  function refuse(where, error) {
    refused = { where, message: error.message };
    onRefusal(error.message);
  }

  function dictionaryPath(name, action) {
    return `/api/team-folder/dictionaries/${encodeURIComponent(name)}/${action}`;
  }

  async function previewChange(where, path, body) {
    forget();
    try {
      preview = await api.post(path.preview, body);
      previewFrom = where;
      change = { path: path.open, body };
      onClear();
    } catch (error) {
      refuse(where, error);
    }
  }

  function previewDictionary() {
    return previewChange('dictionary', { preview: dictionaryPath(editing, 'preview'), open: dictionaryPath(editing, 'pull-request') },
      { text });
  }

  function previewThreshold() {
    return previewChange('threshold', { preview: '/api/team-folder/confidence-threshold/preview',
      open: '/api/team-folder/confidence-threshold/pull-request' }, { threshold: thresholdText(threshold) });
  }

  async function open() {
    try {
      refused = null;
      opened = await api.post(change.path, { ...change.body, forge: chosen.forge, repository: chosen.name, base });
      onClear();
    } catch (error) {
      refuse('open', error);
    }
  }

  async function loadMemory() {
    try {
      memory = await api.ask('/api/team-memory');
    } catch (error) {
      onRefusal(error.message);
    }
  }

  function promote(learned) {
    memoryNote = null;
    return previewChange('memory', { preview: '/api/team-folder/memory/preview',
      open: '/api/team-folder/memory/pull-request' }, { field: learned.field, value: learned.value });
  }

  async function discard(learned) {
    forget();
    memoryNote = null;
    try {
      memory = await api.post('/api/team-memory/discard', { field: learned.field, value: learned.value });
      memoryNote = label('ui.context.memory.discarded', learned.field, learned.value);
      onClear();
    } catch (error) {
      refuse('memory', error);
    }
  }

  async function loadTrafficValues() {
    try {
      trafficValues = await api.ask('/api/dictionary-proposals');
    } catch (error) {
      refuse('memory', error);
    }
  }

  function promoteObserved(observed) {
    memoryNote = null;
    return previewChange('memory', { preview: '/api/team-folder/dictionary-value/preview',
      open: '/api/team-folder/dictionary-value/pull-request' }, { field: observed.field, value: observed.value });
  }

  async function discardObserved(observed) {
    forget();
    memoryNote = null;
    try {
      trafficValues = await api.post('/api/dictionary-proposals/discard', { field: observed.field, value: observed.value });
      memoryNote = label('ui.context.memory.discarded', observed.field, observed.value);
      onClear();
    } catch (error) {
      refuse('memory', error);
    }
  }

  async function loadRules() {
    try {
      rules = await api.ask(RULES);
    } catch (error) {
      onRefusal(error.message);
    }
  }

  async function loadAlgorithms() {
    try {
      algorithms = await api.ask('/api/algorithms');
    } catch (error) {
      onRefusal(error.message);
    }
  }

  async function loadAiEngines() {
    try {
      aiEngines = await api.ask('/api/ai-engines');
    } catch (error) {
      onRefusal(error.message);
    }
  }

  async function loadSkills() {
    try {
      skills = await api.ask('/api/skills');
    } catch (error) {
      onRefusal(error.message);
    }
  }

  onMount(() => {
    load();
    loadMemory();
    loadTrafficValues();
    loadSkills();
    loadAlgorithms();
    loadRules();
    loadAiEngines();
  });
</script>

<section id="context" class="context" aria-labelledby="context-heading">
  <div class="zone-header">
    <h2 id="context-heading">{label('ui.context')}</h2>
    <p>{label('ui.context.intro')}</p>
  </div>

  {#if algorithms}
    <section id="algorithms" class="card algorithms" aria-labelledby="algorithms-heading">
      <h3 id="algorithms-heading">{label('ui.context.algorithms.title')}</h3>
      <p class="intro">{label('ui.context.algorithms.intro')}</p>
      <table aria-labelledby="algorithms-heading">
        <thead>
          <tr>
            <th scope="col">{label('ui.context.algorithms.column.algorithm')}</th>
            <th scope="col">{label('ui.context.algorithms.column.what')}</th>
            <th scope="col">{label('ui.context.algorithms.column.version')}</th>
            <th scope="col">{label('ui.context.algorithms.column.on')}</th>
          </tr>
        </thead>
        <tbody>
          {#each algorithms.algorithms as row (algorithmKey(row))}
            <tr class="algorithm" class:disabled={row.state === 'OFF'}>
              <td class="rule-name"><code>{row.algorithm}</code></td>
              <td>{algorithmDescription(label, row.algorithm)}</td>
              <td class="version">{algorithmVersion(row)}</td>
              <td class="level">
                <input type="checkbox" checked={row.state !== 'OFF'} disabled
                  aria-label={label(`ui.context.algorithms.aria.${row.state}`, `${row.algorithm} ${algorithmVersion(row)}`)} />
                <span class="state {algorithmState(row)}">{label(`ui.context.algorithms.state.${row.state}`)}</span>
              </td>
            </tr>
          {:else}
            <tr><td colspan="4" class="empty">{label('ui.context.algorithms.none')}</td></tr>
          {/each}
        </tbody>
      </table>
      {#if algorithms.ignored.length > 0}
        <ul id="algorithm-warnings" class="warnings" role="status">
          {#each algorithms.ignored as ignored (ignored.name)}
            <li class="warning">{label(`ui.context.algorithms.ignored.${ignored.reason}`, ignored.name)}</li>
          {/each}
        </ul>
      {/if}
    </section>
  {/if}

  {#if rules}
    <section id="audit-rules" class="card rules" aria-labelledby="rules-heading">
      <div class="rules-header">
        <h3 id="rules-heading">{label('ui.context.rules.title')}</h3>
        <span class="ruleset">{label('ui.context.rules.ruleset', rules.ruleset)}</span>
      </div>
      <p class="intro">{label('ui.context.rules.intro')}</p>
      <table aria-labelledby="rules-heading">
        <thead>
          <tr>
            <th scope="col">{label('ui.context.rules.column.rule')}</th>
            <th scope="col">{label('ui.context.rules.column.what')}</th>
            <th scope="col">{label('ui.context.rules.column.version')}</th>
            <th scope="col">{label('ui.context.rules.column.level')}</th>
          </tr>
        </thead>
        <tbody>
          {#each rules.rules as rule (rule.rule)}
            <tr class="rule {rule.setting}">
              <td class="rule-name"><code>{rule.rule}</code></td>
              <td>{ruleTitle(label, rule)}</td>
              <td class="version">v{rule.version}</td>
              <td class="level"><span class="setting {rule.setting}">{settingMark(rule.setting)}
                {label(`ui.context.rules.level.${rule.setting}`)}</span></td>
            </tr>
          {/each}
        </tbody>
      </table>
    </section>
  {/if}

  {#if folder}
    <div class="columns">
      <section class="card" aria-labelledby="dictionaries-heading">
        <h3 id="dictionaries-heading">{label('ui.context.dictionaries')}</h3>
        <table id="dictionaries" aria-labelledby="dictionaries-heading">
          <thead>
            <tr>
              <th scope="col">{label('ui.context.dictionary')}</th>
              <th scope="col">{label('ui.context.fields')}</th>
              <th scope="col">{label('ui.context.values')}</th>
              <th scope="col"><span class="hidden">{label('ui.context.edit')}</span></th>
            </tr>
          </thead>
          <tbody>
            {#each folder.dictionaries as dictionary (dictionary.name)}
              <tr class:selected={editing === dictionary.name}>
                <td class="name"><code>{dictionary.name}</code></td>
                <td class="field"><code>{dictionary.field}</code></td>
                <td class="values">{valueCount(label, dictionary.values)}</td>
                <td class="edit">
                  <button type="button" aria-label={label('ui.context.editDictionary', dictionary.name)}
                    aria-pressed={editing === dictionary.name} onclick={() => edit(dictionary)}>{label('ui.context.edit')}</button>
                </td>
              </tr>
            {/each}
          </tbody>
        </table>
        {#if editing}
          <div class="editor">
            <label for="dictionary-text">{label('ui.context.content', editing)}</label>
            <textarea id="dictionary-text" rows="10" spellcheck="false" bind:value={text}></textarea>
            <p class="hint">{label('ui.context.contentHint')}</p>
            <div class="buttons">
              <button type="button" class="primary" onclick={previewDictionary}>{label('ui.context.previewPullRequest')}</button>
              <button type="button" onclick={cancel}>{label('ui.context.cancel')}</button>
            </div>
            {#if refused?.where === 'dictionary'}<p class="refused" role="alert">{refused.message}</p>{/if}
            {#if editorFlags(preview, previewFrom).length}
              <ul class="flags" role="status" aria-label={label('ui.context.flags')}>
                {#each editorFlags(preview, previewFrom) as message, index (index)}<li>{message}</li>{/each}
              </ul>
            {/if}
          </div>
        {/if}
      </section>

      <section id="memory" class="card" aria-labelledby="memory-heading">
        <h3 id="memory-heading">{label('ui.context.memory')}</h3>
        <span class="hybrid">{label('ui.context.memory.hybrid')}</span>
        <p class="hint">{label('ui.context.memory.intro')}</p>
        {#if memory}
          {#if memory.proposed.length}
            <table id="memory-values" aria-labelledby="memory-heading">
              <thead>
                <tr>
                  <th scope="col">{label('ui.context.memory.field')}</th>
                  <th scope="col">{label('ui.context.memory.value')}</th>
                  <th scope="col">{label('ui.context.memory.seen')}</th>
                  <th scope="col"><span class="hidden">{label('ui.context.memory.promote')}</span></th>
                </tr>
              </thead>
              <tbody>
                {#each memory.proposed as learned (memoryKey(learned))}
                  <tr>
                    <td class="field"><code>{learned.field}</code></td>
                    <td class="learned"><code>{learned.value}</code></td>
                    <td class="seen">{seenTimes(label, learned.confirmations)}</td>
                    <td class="actions">
                      <button type="button" aria-label={label('ui.context.memory.promoteValue', learned.field, learned.value)}
                        onclick={() => promote(learned)}>{label('ui.context.memory.promote')}</button>
                      <button type="button" aria-label={label('ui.context.memory.discardValue', learned.field, learned.value)}
                        onclick={() => discard(learned)}>{label('ui.context.memory.discard')}</button>
                    </td>
                  </tr>
                {/each}
              </tbody>
            </table>
          {:else}
            <p class="hint">{label('ui.context.memory.none', memory.threshold)}</p>
          {/if}
          {#if memory.promoted.length}
            <p class="hint promoted">{label('ui.context.memory.promoted', memory.promoted.map(file => file.file).join(', '),
              memory.promoted.map(file => file.field).join(', '))}</p>
          {/if}
        {/if}
        {#if trafficValues}
          <h4 id="traffic-heading">{label('ui.context.traffic')}</h4>
          {#if trafficValues.proposed.length}
            <table id="traffic-values" aria-labelledby="traffic-heading">
              <thead>
                <tr>
                  <th scope="col">{label('ui.context.memory.field')}</th>
                  <th scope="col">{label('ui.context.traffic.value')}</th>
                  <th scope="col">{label('ui.context.memory.seen')}</th>
                  <th scope="col">{label('ui.context.traffic.dictionary')}</th>
                  <th scope="col"><span class="hidden">{label('ui.context.memory.promote')}</span></th>
                </tr>
              </thead>
              <tbody>
                {#each trafficValues.proposed as observed (trafficValueKey(observed))}
                  <tr>
                    <td class="field"><code>{observed.field}</code></td>
                    <td class="learned"><code>{observed.value}</code></td>
                    <td class="seen">{seenTimes(label, observed.observations)}</td>
                    <td class="dictionary"><code>{observed.dictionary}</code></td>
                    <td class="actions">
                      <button type="button"
                        aria-label={label('ui.context.traffic.promoteValue', observed.field, observed.value, observed.dictionary)}
                        onclick={() => promoteObserved(observed)}>{label('ui.context.memory.promote')}</button>
                      <button type="button" aria-label={label('ui.context.memory.discardValue', observed.field, observed.value)}
                        onclick={() => discardObserved(observed)}>{label('ui.context.memory.discard')}</button>
                    </td>
                  </tr>
                {/each}
              </tbody>
            </table>
          {:else}
            <p class="hint">{label('ui.context.traffic.none', trafficValues.threshold)}</p>
          {/if}
        {/if}
        {#if memoryNote}<p class="noted" role="status">{memoryNote}</p>{/if}
        {#if refused?.where === 'memory'}<p class="refused" role="alert">{refused.message}</p>{/if}
      </section>

      <section id="skills" class="card" aria-labelledby="skills-heading">
        <h3 id="skills-heading">{label('ui.context.skills')}</h3>
        <p class="hint">{label('ui.context.skills.intro')} {label('ui.context.skills.throughAi')}{#if aiEngines && !usesAi(aiEngines)}
          {' '}<strong>{label('ui.context.skills.noAi')}</strong>{/if}</p>
        {#if skills}
          {#if skills.skills.length}
            <table id="team-skills" aria-labelledby="skills-heading">
              <thead>
                <tr>
                  <th scope="col">{label('ui.context.skills.skill')}</th>
                  <th scope="col">{label('ui.context.skills.from')}</th>
                  <th scope="col">{label('ui.context.skills.effect')}</th>
                </tr>
              </thead>
              <tbody>
                {#each skills.skills as skill (skill.from + ':' + skill.file)}
                  <tr>
                    <td class="skill-name"><code>{skill.name}</code>{#if skill.kind === 'agent'} <span
                      class="kind">{label('ui.context.skills.agent')}</span>{/if}</td>
                    <td>{skillOrigin(label, skill)}{#if skillCommit(skill)}<br><code class="commit"
                      title={skill.commit}>{label('ui.context.skills.commit', skillCommit(skill))}</code>{/if}</td>
                    <td>{skill.description}</td>
                  </tr>
                {/each}
              </tbody>
            </table>
          {:else}
            <p class="hint">{label('ui.context.skills.none')}</p>
          {/if}
          {#if skills.refused.length}
            <h4 class="refused-heading">{label('ui.context.skills.refused')}</h4>
            <ul id="refused-skills" class="refused-skills">
              {#each skills.refused as refused (refused.from + ':' + refused.file)}
                <li><span class="origin">{skillOrigin(label, refused)}</span> <code>{refused.file}</code> <span class="reason">{skillRefusal(label, refused)}</span></li>
              {/each}
            </ul>
          {/if}
        {/if}
      </section>

      <section id="ai-optional" class="card" aria-labelledby="ai-heading">
        <h3 id="ai-heading">{label('ui.context.ai')}</h3>
        <p class="hint">{label('ui.context.ai.intro')} {label('ui.context.ai.administered')} <a href="#admin"
          onclick={event => { event.preventDefault(); onAdministration(); }}>{label('ui.context.ai.administration')}</a>{label('ui.context.ai.administeredAfter')}</p>
        {#if aiEngines}
          <table id="ai-engines" aria-labelledby="ai-heading">
            <thead>
              <tr>
                <th scope="col">{label('ui.context.ai.engine')}</th>
                <th scope="col">{label('ui.context.ai.forThisSpace')}</th>
              </tr>
            </thead>
            <tbody>
              {#each aiEngineRows(aiEngines) as row (row.provider ?? 'none')}
                <tr class:used={row.used}>
                  <td>{engineName(label, row.provider)}{#if row.model}<br><code class="model">{row.model}</code>{/if}</td>
                  <td>
                    <label class="use"><input type="radio" name="ai-engine" checked={row.used} disabled>
                      {label(row.used ? 'ui.context.ai.used' : 'ui.context.ai.use')}</label>
                    {#if row.provider === null}<span class="hint">{label('ui.context.ai.noneHint')}</span>{/if}
                  </td>
                </tr>
              {/each}
            </tbody>
          </table>
          <p class="hint">{label('ui.context.ai.choose')}</p>
        {/if}
        <section class="threshold" aria-labelledby="threshold-heading">
        <h4 id="threshold-heading">{label('ui.context.threshold')}</h4>
        <div class="slider">
          <label class="hidden" for="threshold">{label('ui.context.threshold')}</label>
          <input id="threshold" type="range" min="0" max="1" step="0.01" bind:value={threshold}>
          <output for="threshold">{thresholdText(threshold)}</output>
        </div>
        {#if !folder.confidenceThresholdValid}
          <p class="refused" role="alert">{label('ui.context.thresholdInvalid', folder.confidenceThreshold)}</p>
        {/if}
        <p class="hint">{label('ui.context.thresholdHint')}</p>
        <button type="button" class="primary" onclick={previewThreshold}>{label('ui.context.previewPullRequest')}</button>
        {#if refused?.where === 'threshold'}<p class="refused" role="alert">{refused.message}</p>{/if}
        </section>
      </section>
    </div>
  {/if}

  {#if preview}
    <section class="change" aria-labelledby="change-heading">
      <div class="zone-header">
        <h3 id="change-heading">{label('ui.context.preview')}</h3>
        <p>{label('ui.context.previewIntro')}</p>
      </div>
      <div class="chips">
        {#if chosen}<span class="chip">{label('ui.context.target')} <code>{chosen.name}</code></span>{/if}
        <span class="chip">{label('ui.context.base')} <code>{base}</code></span>
        <span class="chip">{label('ui.context.branch')} <code>{preview.branch}</code></span>
      </div>
      <div class="top">
        <section class="card" aria-labelledby="change-files-heading">
          <h4 id="change-files-heading">{label('ui.preview.files', 1)}</h4>
          <div class="file">
            <code>{preview.path}</code>
            <span class="file-line">
              <span class="status">{label('ui.preview.file.modified')}</span>
              <span class="lines"><span class="added-count">+{preview.addedLines}</span> <span
                class="removed-count">−{preview.removedLines}</span></span>
            </span>
          </div>
        </section>
        <section class="card diff" aria-labelledby="change-diff-heading">
          <h4 id="change-diff-heading"><code>{preview.path}</code></h4>
          <pre id="change-diff">{#each preview.diff as line, index (index)}<div class={diffKind(line)}>{diffLine(line)}</div>{/each}</pre>
        </section>
      </div>
      <section class="card pull-request" aria-labelledby="change-pull-request-heading">
        <h4 id="change-pull-request-heading">{label('ui.preview.pullRequest')}</h4>
        <label for="change-title">{label('ui.preview.title')}</label>
        <input id="change-title" type="text" readonly value={preview.title}>
        <label for="change-body">{label('ui.preview.description')}</label>
        <textarea id="change-body" rows={flags.length ? 6 : 3} readonly value={preview.body}></textarea>
        {#if flags.length}
          <ul id="change-flags" class="flags" aria-label={label('ui.context.flags')}>
            {#each flags as message, index (index)}<li>{message}</li>{/each}
          </ul>
        {/if}
        {#if folder.repositories.length}
          <div class="target">
            <div>
              <label for="change-target">{label('ui.context.target')}</label>
              <select id="change-target" bind:value={target}>
                {#each folder.repositories as repository (repositoryOption(repository))}
                  <option value={repositoryOption(repository)}>{repository.name}</option>
                {/each}
              </select>
            </div>
            <div>
              <label for="change-base">{label('ui.context.base')}</label>
              <input id="change-base" type="text" bind:value={base}>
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
  code {
    font-family: var(--mono);
    font-size: 0.85em;
  }
  .hidden {
    position: absolute;
    width: 1px;
    height: 1px;
    overflow: hidden;
    clip: rect(0 0 0 0);
    white-space: nowrap;
  }
  .zone-header {
    margin-bottom: 1em;
  }
  .zone-header h2 {
    font-size: 1.3em;
  }
  .zone-header h3 {
    font-size: 1.2em;
  }
  .zone-header p {
    margin: 0.2em 0 0;
  }
  .algorithms, .rules {
    margin-bottom: 1em;
  }
  .empty {
    color: var(--muted);
  }
  .state {
    margin-left: 0.4em;
    font-weight: 600;
  }
  .state.on {
    color: var(--accepted);
  }
  .state.always {
    color: var(--muted);
  }
  .warnings {
    list-style: none;
    margin: 0.75em 0 0;
    padding: 0;
    display: grid;
    gap: 0.4em;
  }
  .warning {
    font-size: 0.9em;
    color: var(--ai);
    border-left: 0.2em solid var(--ai);
    padding-left: 0.6em;
  }
  .state.off {
    color: var(--muted);
  }
  tr.algorithm.disabled td:not(.level) {
    color: var(--muted);
  }
  td.level input {
    accent-color: var(--primary);
    vertical-align: middle;
  }
  .rules-header {
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    justify-content: space-between;
    gap: 0.5em 1em;
  }
  .rules-header h3 {
    margin-bottom: 0.4em;
  }
  .ruleset {
    font-size: 0.85em;
    padding: 0.2em 0.7em;
    border: 1px solid var(--muted);
    border-radius: 999px;
  }
  .intro {
    margin: 0 0 0.75em;
    color: var(--muted);
    font-size: 0.95em;
  }
  .rule-name code {
    font-size: 0.9em;
  }
  .version {
    color: var(--muted);
  }
  .level {
    white-space: nowrap;
  }
  .setting {
    font-weight: 600;
  }
  .setting.error {
    color: var(--rejected);
  }
  .setting.warning {
    color: var(--ai);
  }
  .setting.disabled {
    color: var(--muted);
  }
  tr.disabled td:not(.level) {
    color: var(--muted);
  }
  .columns {
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
    gap: 1em;
    align-items: start;
  }
  .card {
    background: var(--surface);
    border: 1px solid var(--line);
    border-radius: 8px;
    padding: 1em 1.25em;
    min-width: 0;
  }
  .card h3 {
    font-size: 1.15em;
    margin-bottom: 0.75em;
  }
  .card h4 {
    font-size: 1.05em;
    margin-bottom: 0.75em;
  }
  table {
    width: 100%;
    border-collapse: collapse;
    font-size: 0.9em;
  }
  th {
    text-align: left;
    font-size: 0.75em;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    padding: 0.4em 0.75em;
    border-bottom: 1px solid var(--line);
  }
  td {
    padding: 0.7em 0.75em;
    border-bottom: 1px solid var(--line);
    vertical-align: middle;
  }
  tr.selected td {
    background: var(--selected);
  }
  .field code {
    color: var(--primary);
  }
  .hybrid {
    display: inline-block;
    font-size: 0.75em;
    padding: 0.1em 0.7em;
    border: 1px dashed var(--ai);
    border-radius: 999px;
    color: var(--ai);
    background: var(--soft);
  }
  .seen {
    white-space: nowrap;
    font-family: var(--mono);
  }
  #traffic-heading {
    margin-top: 1.25em;
  }
  .actions {
    text-align: right;
    white-space: nowrap;
  }
  .actions button + button {
    margin-left: 0.3em;
  }
  .noted {
    font-size: 0.85em;
    margin: 0.6em 0 0;
  }
  #ai-optional {
    grid-column: 2;
  }
  .skill-name code {
    overflow-wrap: anywhere;
  }
  .kind {
    font-size: 0.75em;
    padding: 0 0.5em;
    border: 1px solid var(--muted);
    border-radius: 999px;
    color: var(--muted);
  }
  .commit {
    font-size: 0.8em;
    color: var(--muted);
  }
  .card .refused-heading {
    font-size: 0.75em;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--rejected);
    margin: 1em 0 0.4em;
  }
  .refused-skills {
    margin: 0;
    padding: 0;
    list-style: none;
    font-size: 0.85em;
  }
  .refused-skills li {
    padding: 0.35em 0;
    border-bottom: 1px solid var(--line);
    overflow-wrap: anywhere;
  }
  .refused-skills .origin {
    color: var(--muted);
  }
  .refused-skills .reason {
    color: var(--rejected);
  }
  .edit {
    text-align: right;
  }
  button {
    font: inherit;
    font-weight: 600;
    color: var(--ink);
    background: var(--surface);
    border: 1px solid var(--muted);
    border-radius: 4px;
    padding: 0.4em 0.9em;
    cursor: pointer;
  }
  .primary {
    color: var(--primary-ink);
    background: var(--primary);
    border-color: var(--primary);
  }
  .editor {
    margin-top: 1em;
  }
  label {
    display: block;
    font-size: 0.75em;
    font-weight: 600;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    margin: 0.75em 0 0.3em;
  }
  textarea, input[type='text'], select {
    display: block;
    width: 100%;
    box-sizing: border-box;
    font: inherit;
    padding: 0.5em 0.75em;
    border: 1px solid var(--line);
    border-radius: 4px;
    background: var(--soft);
  }
  textarea {
    font-family: var(--mono);
    font-size: 0.85em;
  }
  .threshold {
    margin-top: 1.25em;
  }
  .threshold h4 {
    font-size: 0.75em;
    letter-spacing: 0.06em;
    text-transform: uppercase;
    color: var(--muted);
    margin: 0 0 0.5em;
  }
  label.use {
    display: inline-flex;
    gap: 0.4em;
    align-items: center;
    font-size: 1em;
    font-weight: 400;
    letter-spacing: normal;
    text-transform: none;
    color: var(--ink);
    margin: 0;
  }
  tr.used label.use {
    font-weight: 600;
  }
  .model {
    font-size: 0.85em;
    color: var(--muted);
  }
  #ai-engines .hint {
    display: block;
    margin: 0.2em 0 0;
  }
  .hint a {
    color: var(--primary);
    font-weight: 600;
  }
  .hint {
    font-size: 0.8em;
    color: var(--muted);
    margin: 0.4em 0 0.75em;
  }
  .flags {
    list-style: none;
    margin: 0.6em 0 0;
    padding: 0;
    font-size: 0.85em;
    color: var(--ai);
  }
  .flags li::before {
    content: '⚠ ';
  }
  .flags li + li {
    margin-top: 0.3em;
  }
  .refused {
    font-size: 0.85em;
    color: var(--rejected);
    margin: 0.6em 0 0;
  }
  .buttons {
    display: flex;
    gap: 0.5em;
  }
  .slider {
    display: flex;
    gap: 1em;
    align-items: center;
  }
  .slider input {
    flex: 1;
    accent-color: var(--primary);
  }
  output {
    font-family: var(--mono);
    font-size: 0.9em;
  }
  .change {
    margin-top: 1.5em;
  }
  .chips {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5em;
    margin: 0 0 1em;
  }
  .chip {
    font-size: 0.8em;
    border: 1px solid var(--muted);
    border-radius: 999px;
    padding: 0.15em 0.7em;
    background: var(--surface);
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
  .status {
    font-weight: 600;
    color: var(--ai);
  }
  .status::before {
    content: '! ';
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
  #change-diff {
    max-height: 28em;
    overflow: auto;
    border: 1px solid var(--line);
    border-radius: 6px;
    padding: 0.5em 0;
    font-family: var(--mono);
    font-size: 0.8em;
    margin: 0;
  }
  #change-diff div {
    padding: 0 0.75em;
    white-space: pre;
  }
  #change-diff .added {
    background: var(--added);
    color: var(--accepted);
  }
  #change-diff .removed {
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
    .columns, .top, .target {
      grid-template-columns: 1fr;
    }
    #ai-optional {
      grid-column: auto;
    }
  }
</style>
