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

// A box that grows with its text (the class grows, in app.css) does so by itself where the browser knows
// field-sizing. Where it does not, the height is set here: as the box comes to the page, as it gets the focus
// and as it is typed in. A box that is not shown yet has no height to measure, and is left for the focus.
if (!CSS.supports('field-sizing', 'content')) {
    const fit = box => {
        box.style.height = 'auto';

        if (box.scrollHeight === 0) return;

        box.style.height = `${box.scrollHeight + box.offsetHeight - box.clientHeight}px`;
    };

    const fitTarget = event => {
        if (event.target instanceof HTMLTextAreaElement && event.target.matches('.grows')) fit(event.target);
    };

    document.addEventListener('input', fitTarget);
    document.addEventListener('focusin', fitTarget);

    new MutationObserver(records => {
        for (const record of records) {
            for (const node of record.addedNodes) {
                if (!(node instanceof Element)) continue;

                if (node.matches('textarea.grows')) fit(node);

                node.querySelectorAll('textarea.grows').forEach(fit);
            }
        }
    }).observe(document.documentElement, { childList: true, subtree: true });
}