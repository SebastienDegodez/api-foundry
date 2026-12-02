// Web page of E1.10: before anything leaves Foundry, the preview shows the
// files that will leave with their diff, why each change was made and by which
// algorithm, the checks and the pull request description, which can still be
// rewritten. Opening it produces nothing. No business rule here: the HTTP
// resources decide. A link « ?proposal=<id>#<operation item> » (the review link
// of a breaking change in the description) opens that proposal and its item.
const previewSection = document.getElementById('preview');
const previewFilesHeading = document.getElementById('preview-files-heading');
const previewFiles = document.getElementById('preview-files');
const previewDiff = document.getElementById('preview-diff');
const previewChanges = document.getElementById('preview-changes');
const previewChecks = document.getElementById('preview-checks');
const previewTitle = document.getElementById('preview-title');
const previewBody = document.getElementById('preview-body');
let lastPreview = null;
let selectedFile = 0;

function proposalPath(suffix) {
  return `/api/proposals/${encodeURIComponent(proposalId)}/${suffix}`;
}

function showPreview(preview) {
  lastPreview = preview;
  previewSection.hidden = false;
  previewFilesHeading.textContent = label('ui.preview.files', preview.files.length);
  previewFiles.replaceChildren(...preview.files.map((file, index) => {
    const line = document.createElement('li');
    const name = document.createElement('button');
    name.type = 'button';
    name.className = 'file';
    name.textContent = file.path;
    name.setAttribute('aria-pressed', String(index === selectedFile));
    name.addEventListener('click', () => {
      selectedFile = index;
      showPreview(lastPreview);
    });
    const lines = document.createElement('span');
    lines.className = 'lines';
    lines.textContent = label('ui.preview.lines', file.addedLines, file.removedLines);
    line.append(name, ' ', lines);
    return line;
  }));
  const file = preview.files[selectedFile] || { diff: [] };
  previewDiff.replaceChildren(...file.diff.map(diffLine => {
    const line = document.createElement('div');
    line.className = diffLine.kind;
    line.textContent = `${{ added: '+', removed: '-', unchanged: ' ' }[diffLine.kind]} ${diffLine.text}`;
    return line;
  }));
  previewChanges.replaceChildren(...preview.changes.map(change => {
    const line = document.createElement('li');
    const reason = change.algorithm ? `${change.reason}, ${change.algorithm}` : change.reason;
    line.textContent = `${label('ui.preview.change', change.operation, change.itemName, reason)} `
      + `(${label(`ui.preview.severity.${change.severity}`)})`;
    return line;
  }));
  previewChecks.replaceChildren(...preview.checks.checks.map(check => {
    const row = document.createElement('tr');
    row.className = check.outcome;
    const name = document.createElement('td');
    name.textContent = check.name;
    const outcome = document.createElement('td');
    outcome.textContent = label(`ui.preview.outcome.${check.outcome}`);
    const findings = document.createElement('td');
    findings.textContent = check.findings.map(finding => finding.message).join(' · ');
    row.append(name, outcome, findings);
    return row;
  }));
}

function showDescription(description) {
  previewTitle.value = description.title;
  previewBody.value = description.body;
}

async function openPreview() {
  try {
    selectedFile = 0;
    showPreview(await askFoundry(proposalPath('preview')));
    showDescription(await askFoundry(proposalPath('pull-request-description')));
  } catch (error) {
    report(error);
  }
}

document.getElementById('preview-open').addEventListener('click', openPreview);

// A new generation is a new proposal: its preview is opened again.
generateButton.addEventListener('click', () => {
  previewSection.hidden = true;
  lastPreview = null;
});

document.getElementById('preview-save').addEventListener('click', async () => {
  try {
    showDescription(await askFoundry(proposalPath('pull-request-description'), {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ title: previewTitle.value, body: previewBody.value })
    }));
  } catch (error) {
    report(error);
  }
});

// The page speaks another language: the preview follows.
new MutationObserver(() => {
  if (lastPreview && !previewSection.hidden) {
    showPreview(lastPreview);
  }
}).observe(document.documentElement, { attributes: true, attributeFilter: ['lang'] });

// A review link: open the proposal it names and show the item.
(async () => {
  const linked = new URLSearchParams(window.location.search).get('proposal');
  if (!linked) {
    return;
  }
  try {
    show(await askFoundry(`/api/proposals/${encodeURIComponent(linked)}`));
    const item = document.getElementById(decodeURIComponent(window.location.hash.slice(1)));
    if (item) {
      item.scrollIntoView();
    }
  } catch (error) {
    report(error);
  }
})();
