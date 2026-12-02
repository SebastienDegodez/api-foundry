// Web page of stories #23, #32, #10, #12, #16, #55 and #83: show the caller's
// team space, load a contract, pick the techniques, generate the examples, show
// each value with its origin, read the notes on the whole proposal (an unused
// dictionary), what is not covered and the notices of the design (an operation
// without declared error, a stream the contract does not describe), accept
// them, approve the proposal and download the ZIP. No business rule here: every
// decision is the HTTP resources'. Story #30: the page speaks the language its
// user chose in the top bar (remembered by the browser), reads its labels from
// the message files through /api/messages and asks every answer in it.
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
  const form = contractForm();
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

generateButton.addEventListener('click', async () => {
  try {
    show(await askFoundry('/api/proposals', { method: 'POST', body: generationForm() }));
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
    const settings = await askFoundry('/api/team-space');
    teamSpaceSettings = settings;
    showTeamSpace();
  } catch (error) {
    report(error);
  }
})();
