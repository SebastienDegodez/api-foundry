// The « Foundry » entry of Microcks' navigation (E5.6, FR-506), served by
// Foundry at <foundry>/component/microcks-extension.js. Microcks loads no
// module of another application by itself: an operator adds this one script
// to Microcks' page, through a reverse proxy that rewrites Microcks' index.html
// or a Microcks image whose index.html names it (docs/domain/event-model/
// microcks-integration/README.md, « Install the Microcks extension »).
//
// It adds the entry, and on a click loads <microcks-foundry> from Foundry and
// mounts it in Microcks' content area with Foundry's address and
// host="microcks". It gives the element nothing else: the session
// (window.keycloak), the theme (body.dark) and the page stay Microcks' own.
const foundry = new URL('..', import.meta.url).href.replace(/\/$/, '');
const ENTRY_ID = 'microcks-foundry-entry';

function navigation() {
  return document.querySelector('.nav-pf-vertical .list-group');
}

function content() {
  return document.querySelector('.container-pf-nav-pf-vertical');
}

function hideFoundry() {
  const area = content();
  if (!area) {
    return;
  }
  area.querySelectorAll(':scope > microcks-foundry').forEach(module => module.remove());
  [...area.children].forEach(page => { page.style.display = ''; });
  document.getElementById(ENTRY_ID)?.classList.remove('active');
}

async function showFoundry(entry) {
  navigation().querySelectorAll('.list-group-item').forEach(item => item.classList.remove('active'));
  entry.classList.add('active');
  await import(`${foundry}/component/microcks-foundry.js`);
  const area = content();
  if (area.querySelector(':scope > microcks-foundry')) {
    return;
  }
  [...area.children].forEach(page => { page.style.display = 'none'; });
  const module = document.createElement('microcks-foundry');
  module.setAttribute('base', foundry);
  module.setAttribute('host', 'microcks');
  area.appendChild(module);
}

function addEntry(list) {
  const entry = document.createElement('li');
  entry.id = ENTRY_ID;
  entry.className = 'list-group-item';
  entry.innerHTML = '<a href="#/foundry"><span class="fa fa-flask"></span>'
    + '<span class="list-group-item-value">Foundry</span></a>';
  list.appendChild(entry);
  entry.querySelector('a').addEventListener('click', event => {
    event.preventDefault();
    showFoundry(entry);
  });
  list.addEventListener('click', event => {
    if (!entry.contains(event.target)) {
      hideFoundry();
    }
  });
}

// Microcks draws its navigation after it signs the person in, and may draw it
// again: the entry is added each time it is missing.
function ensureEntry() {
  const list = navigation();
  if (list && !document.getElementById(ENTRY_ID)) {
    addEntry(list);
  }
}

new MutationObserver(ensureEntry).observe(document.documentElement, { childList: true, subtree: true });
ensureEntry();
