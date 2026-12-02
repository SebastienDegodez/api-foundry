// Web page of stories #23, #32, #10, #12, #16, #55 and #83: show the caller's
// team space, load a contract, pick the techniques, generate the examples, show
// each value with its origin, read the notes on the whole proposal (an unused
// dictionary), what is not covered and the notices of the design (an operation
// without declared error, a stream the contract does not describe), accept
// them, approve the proposal and download the ZIP. No business rule here: every
// decision is the HTTP resources'. Story #30: the page speaks the language its
// user chose in the top bar (remembered by the browser), reads its labels from
// the message files through /api/messages and asks every answer in it.
// Story #29: the APIs imported in Microcks are listed as another contract
// source; picking one loads its contract from Microcks instead of a file, and
// a Microcks that does not answer is reported without blocking the file.
const contractInput = document.getElementById('contract');
const generateButton = document.getElementById('generate');
const overview = document.getElementById('overview');
const review = document.getElementById('review');
const items = document.getElementById('items');
const uncovered = document.getElementById('uncovered');
const notices = document.getElementById('notices');
const noticesHeading = document.getElementById('notices-heading');
const pending = document.getElementById('pending');
const approveButton = document.getElementById('approve');
const downloadLink = document.getElementById('download');
const refusal = document.getElementById('refusal');
const teamSpace = document.getElementById('team-space');
const proposalNotes = document.getElementById('proposal-notes');
const microcksApi = document.getElementById('microcks-api');
const microcksStatus = document.getElementById('microcks-status');
let microcksApis = [];
let chosenApi = null;
let teamSpaceSettings = null;
const languageSelect = document.getElementById('language');
const LANGUAGE_KEY = 'foundry.language';
let proposalId = null;
let lastProposal = null;
let labels = {};

function chosenLanguage() {
  try {
    return localStorage.getItem(LANGUAGE_KEY) || navigator.language || 'en';
  } catch (unavailable) {
    return navigator.language || 'en';
  }
}

function remember(language) {
  try {
    localStorage.setItem(LANGUAGE_KEY, language);
  } catch (unavailable) {
    // The choice then lasts until the page is closed.
  }
}

function label(key, ...parameters) {
  return (labels[key] || key).replace(/\{(\d+)\}/g, (placeholder, index) => parameters[index]);
}

async function speak(language) {
  const response = await fetch('/api/messages', { headers: { Accept: 'application/json', 'Accept-Language': language } });
  const body = await response.json();
  labels = body.messages;
  document.documentElement.lang = body.language;
  languageSelect.value = body.language;
  document.querySelectorAll('[data-i18n]').forEach(element => {
    element.textContent = label(element.dataset.i18n);
  });
  showTeamSpace();
  if (lastProposal) {
    show(lastProposal);
  }
}

function showTeamSpace() {
  if (teamSpaceSettings) {
    teamSpace.textContent = label('ui.teamSpace.settings', teamSpaceSettings.teamSpace,
      teamSpaceSettings.seed ?? '—', label(`ui.examplesMode.${teamSpaceSettings.examples}`));
  }
}

async function askFoundry(url, options) {
  const headers = Object.assign({ Accept: 'application/json', 'Accept-Language': languageSelect.value },
    (options && options.headers) || {});
  const response = await fetch(url, Object.assign({}, options, { headers }));
  const body = await response.json();
  if (!response.ok) {
    throw new Error(body.message || response.statusText);
  }
  refusal.textContent = '';
  return body;
}

function contractForm() {
  const form = new FormData();
  form.append('contract', contractInput.files[0]);
  return form;
}

function generationForm() {
  const form = chosenApi ? new FormData() : contractForm();
  if (chosenApi) {
    form.append('name', chosenApi.name);
    form.append('version', chosenApi.version);
  }
  document.querySelectorAll('input[name="technique"]:checked')
    .forEach(technique => form.append('technique', technique.value));
  return form;
}

function citation(entry) {
  const technique = label(`ui.technique.${entry.technique}`);
  return entry.algorithm ? `${technique}, ${entry.algorithm}` : technique;
}

function show(proposal) {
  lastProposal = proposal;
  proposalId = proposal.proposalId;
  review.hidden = false;
  items.replaceChildren(...proposal.items.map(item => {
    const line = document.createElement('li');
    line.id = `${item.operation} ${item.itemName}`;
    const name = document.createElement('span');
    name.textContent = `${item.operation} · ${item.itemName} (${citation(item)})`;
    line.append(name);
    line.append(provenance(item));
    if (item.decision === 'pending') {
      const accept = document.createElement('button');
      accept.type = 'button';
      accept.textContent = label('ui.accept');
      accept.addEventListener('click', () => decide(item));
      line.append(accept);
    } else {
      const decision = document.createElement('span');
      decision.className = 'decision';
      decision.textContent = label(`ui.decision.${item.decision}`);
      line.append(decision);
    }
    return line;
  }));
  proposalNotes.replaceChildren(...proposal.notes.map(note => {
    const line = document.createElement('li');
    line.className = 'note';
    line.textContent = label(`ui.proposalNote.${note.reason}`, ...note.parameters);
    return line;
  }));
  uncovered.replaceChildren(...proposal.uncovered.map(gap => {
    const line = document.createElement('li');
    line.textContent = label('ui.gap', gap.operation, gap.field || label('ui.gap.operation'), citation(gap), gap.message);
    return line;
  }));
  notices.replaceChildren(...proposal.notices.map(notice => {
    const line = document.createElement('li');
    line.textContent = label('ui.notice', notice.operation, notice.message);
    return line;
  }));
  noticesHeading.hidden = proposal.notices.length === 0;
  pending.textContent = label('ui.pending', proposal.pendingCount);
  downloadLink.hidden = !proposal.approved;
  downloadLink.href = proposal.approved ? `/api/proposals/${encodeURIComponent(proposalId)}/archive` : '';
}

// Why this example: each value with its origin, and the notes on its values.
function provenance(item) {
  const list = document.createElement('ul');
  list.className = 'values';
  list.append(...item.values.map(value => {
    const line = document.createElement('li');
    line.textContent = `${value.path} = ${value.value} (${value.originText})`;
    return line;
  }), ...item.notes.map(note => {
    const line = document.createElement('li');
    line.className = 'note';
    line.textContent = `${note.path}: ${label(`ui.note.${note.reason}`)}`;
    return line;
  }));
  return list;
}

function report(error) {
  refusal.textContent = error.message;
}

async function decide(item) {
  try {
    show(await askFoundry(`/api/proposals/${encodeURIComponent(proposalId)}/items/accept`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ operation: item.operation, itemName: item.itemName })
    }));
  } catch (error) {
    report(error);
  }
}

contractInput.addEventListener('change', async () => {
  generateButton.disabled = true;
  chosenApi = null;
  microcksApi.value = '';
  review.hidden = true;
  try {
    const contract = await askFoundry('/api/contracts', { method: 'POST', body: contractForm() });
    overview.textContent = label('ui.overview', contract.apiName, contract.apiVersion, contract.operations.length);
    generateButton.disabled = false;
  } catch (error) {
    overview.textContent = '';
    report(error);
  }
});

// Its own status line, never the refusal line: a Microcks that does not answer
// leaves the other contract sources usable and hides no other message.
async function listMicrocksApis() {
  try {
    const response = await fetch('/api/microcks/apis',
      { headers: { Accept: 'application/json', 'Accept-Language': languageSelect.value } });
    const body = await response.json();
    if (!response.ok) {
      microcksStatus.textContent = body.message || response.statusText;
      return;
    }
    microcksApis = body;
    microcksStatus.textContent = '';
    microcksApi.replaceChildren(microcksApi.options[0], ...microcksApis.map((api, index) => {
      const option = document.createElement('option');
      option.value = String(index);
      option.textContent = `${api.name} ${api.version}`;
      return option;
    }));
  } catch (unreachable) {
    microcksStatus.textContent = label('ui.microcks.unavailable');
  }
}

microcksApi.addEventListener('change', async () => {
  generateButton.disabled = true;
  review.hidden = true;
  chosenApi = microcksApis[Number(microcksApi.value)] || null;
  if (!chosenApi) {
    overview.textContent = '';
    return;
  }
  contractInput.value = '';
  try {
    const contract = await askFoundry(
      `/api/microcks/apis/${encodeURIComponent(chosenApi.name)}/${encodeURIComponent(chosenApi.version)}`);
    overview.textContent = label('ui.overview', contract.apiName, contract.apiVersion, contract.operations.length);
    generateButton.disabled = false;
  } catch (error) {
    overview.textContent = '';
    report(error);
  }
});

generateButton.addEventListener('click', async () => {
  try {
    const url = chosenApi ? '/api/proposals/microcks' : '/api/proposals';
    show(await askFoundry(url, { method: 'POST', body: generationForm() }));
  } catch (error) {
    report(error);
  }
});

approveButton.addEventListener('click', async () => {
  try {
    show(await askFoundry(`/api/proposals/${encodeURIComponent(proposalId)}/approval`, { method: 'POST' }));
  } catch (error) {
    report(error);
  }
});

languageSelect.addEventListener('change', () => {
  remember(languageSelect.value);
  speak(languageSelect.value);
});

(async () => {
  try {
    await speak(chosenLanguage());
    listMicrocksApis();
    const settings = await askFoundry('/api/team-space');
    teamSpaceSettings = settings;
    showTeamSpace();
  } catch (error) {
    report(error);
  }
})();
