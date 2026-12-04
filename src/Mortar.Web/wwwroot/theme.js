// Sets the colour mode before the page paints and switches it from any element with data-theme-toggle.
// The choice is kept in localStorage; without one the system setting is followed.
(() => {
    const root = document.documentElement;
    const system = matchMedia('(prefers-color-scheme: dark)');
    const apply = theme => root.setAttribute('data-bs-theme', theme);

    apply(localStorage.getItem('theme') ?? (system.matches ? 'dark' : 'light'));

    system.addEventListener('change', event => {
        if (!localStorage.getItem('theme')) apply(event.matches ? 'dark' : 'light');
    });

    document.addEventListener('click', event => {
        if (!event.target.closest('[data-theme-toggle]')) return;

        const next = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
        localStorage.setItem('theme', next);
        apply(next);
    });
})();