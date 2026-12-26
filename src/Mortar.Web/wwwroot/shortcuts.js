// The keys of a list of items, Gmail's where it has one: J and K go to the next and the previous row, and the rest
// press a control that is on the page already, the one whose data-key is that letter. So a key does what the control
// does, and nothing where the control is disabled or missing. The row that has the focus is the one the keys act on.
// ShortcutsDialog lists the keys: change it with this file.

const rowSelector = '.item-row';

// The row that had the focus last, the rows of its list as they were then, and whether a key was the last thing used.
let row = null;
let rows = [];
let usesKeys = false;

// A row whose item leaves the list goes with it, as an archived one does, and the browser then drops the focus.
// It goes to the row that took the place, so the next key has a row to act on; to the row itself where the page
// only moved it, which a list that is loaded again no longer does.
const listWatcher = new MutationObserver(() => {
    if (!usesKeys || !row || document.activeElement !== document.body) return;

    const place = rows.indexOf(row);
    const next = [row, ...rows.slice(place + 1), ...rows.slice(0, place).reverse()].find(candidate => candidate.isConnected);

    if (next) focusRow(next);
});

document.addEventListener('focusin', event => {
    const focusedRow = event.target.closest(rowSelector);

    if (!focusedRow) return;

    row = focusedRow;
    rows = [...row.parentElement.querySelectorAll(rowSelector)];

    listWatcher.disconnect();
    listWatcher.observe(row.parentElement, { childList: true });
});

document.addEventListener('pointerdown', () => usesKeys = false);

document.addEventListener('keydown', event => {
    if (event.defaultPrevented || event.isComposing || event.ctrlKey || event.altKey || event.metaKey || isTaken(event.target)) return;

    const key = event.key.toLowerCase();

    if (key === 'j' || key === 'k') {
        move(key === 'j' ? 1 : -1);
    }
    else if (event.repeat || !press(key, event.target)) {
        return;
    }

    usesKeys = true;
    event.preventDefault();
});

// A search that was sent gives the keys back to the list: Blazor moves the focus only when the page changes,
// and a second search stays on the same one.
document.addEventListener('submit', event => {
    if (event.target.matches('[role=search]')) document.activeElement.blur();
});

// A letter belongs to a box that is typed in, to an open menu and to a dialog over the page.
function isTaken(target) {
    return target.isContentEditable
        || target.matches('input:not([type=checkbox]), textarea, select')
        || target.closest('.menu, [aria-expanded=true]') !== null
        || document.querySelector('dialog:modal') !== null;
}

// From the row that has the focus, or had it last: after an item was read, J goes on to the one below it.
function move(step) {
    const shownRows = [...document.querySelectorAll(rowSelector)];
    const place = shownRows.indexOf(row);
    const next = place < 0 ? shownRows[0] : shownRows[place + step] ?? row;

    if (next) focusRow(next);
}

function focusRow(next) {
    next.querySelector('[data-key=o]').focus({ focusVisible: true });
}

// The bar above the list comes first: its buttons are there while rows are selected, and act on all of them.
// What stands outside a list, such as the list of the keys, works from anywhere.
function press(key, target) {
    if (!/^[a-z?/]$/.test(key)) return false;

    const selector = `[data-key="${key}"]`;
    const control = document.querySelector(`.item-list-bar ${selector}`)
        ?? target.closest(rowSelector)?.querySelector(selector)
        ?? [...document.querySelectorAll(selector)].find(candidate => !candidate.closest(rowSelector));

    if (!control) return false;

    // A box to type in is gone to, behind what it holds already; anything else is pressed.
    if (control.matches('input[type=search]')) {
        control.focus();
        control.setSelectionRange(control.value.length, control.value.length);
    }
    else {
        control.click();
    }

    return true;
}