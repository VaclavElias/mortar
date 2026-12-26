// What a box does in the browser at once, where Blazor's answer comes a trip to the server later. Blazor hears
// the same event and draws the same; this file is only first.

// An add box, the box of a form with data-add-box, is emptied as its form is sent. Emptied by the server's
// answer it would lose what was typed meanwhile, the first letters of the next item, so the code that adds an
// item leaves its box alone: the input event sent from here tells it that the box is empty. The window hears
// the form after the document, where Blazor listens, so Blazor has been told to add the item by then.
window.addEventListener('submit', event => {
    const box = event.target.matches('form[data-add-box]') ? event.target.querySelector('input[type=text]') : null;

    if (!box || box.value === '') return;

    box.value = '';
    box.dispatchEvent(new Event('input', { bubbles: true }));
});

// The title in an item's dialog is text until it is pressed, and then its box, the element after it (TitleBox).
// The box comes here with the caret where the click was. Drawn by the server's answer it would have the caret
// at its end, and a phone may not bring up its keyboard for a focus that no tap gave.
document.addEventListener('click', event => {
    if (!(event.target instanceof Element)) return;

    const text = event.target.closest('[data-title-text]');

    if (!text) return;

    const box = text.nextElementSibling;
    const selection = getSelection();
    const isInText = selection.isCollapsed && selection.anchorNode?.nodeType === Node.TEXT_NODE && text.contains(selection.anchorNode);
    const caret = isInText ? selection.anchorOffset : box.value.length;

    text.classList.add('d-none');
    box.classList.remove('d-none');

    // The caret is set before the focus: a box that gets the focus shows where its caret is, and not again
    // for a caret that is moved afterwards, so a long title would show its end.
    box.setSelectionRange(caret, caret);
    box.focus();
});

// Enter and the space bar press the text as they press a button, and the dialog does not scroll for the space bar.
document.addEventListener('keydown', event => {
    if (event.key !== 'Enter' && event.key !== ' ') return;

    if (!(event.target instanceof Element) || !event.target.matches('[data-title-text]')) return;

    event.preventDefault();
    event.target.click();
});