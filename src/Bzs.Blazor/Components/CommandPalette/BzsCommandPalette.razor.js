const sessions = new WeakMap();
const editor = 'textarea, select, input:not([type="button"]):not([type="submit"]):not([type="reset"]), [role="textbox"], [role="combobox"], [role="spinbutton"], [data-bzs-command-shortcut-ignore]';

export function attach(host) {
    if (!host?.isConnected || sessions.has(host)) return;

    const controller = new AbortController();
    const options = { signal: controller.signal };
    const trigger = host.querySelector('[data-bzs-command-trigger]');

    document.addEventListener('keydown', event => {
        if (!host.isConnected) { detach(host); return; }
        if (event.defaultPrevented || event.isComposing || event.altKey || event.shiftKey) return;
        const target = event.composedPath()[0];
        if (target instanceof HTMLElement && (target.isContentEditable || target.closest(editor))) return;
        if (host.dataset.bzsCommandShortcut !== 'true' || host.dataset.bzsCommandOpen === 'true') return;
        if (event.repeat || event.ctrlKey === event.metaKey || event.key.toLowerCase() !== 'k') return;
        if (document.querySelector('[aria-modal="true"]')) return;

        event.preventDefault();
        trigger.click();
    }, options);

    document.addEventListener('click', event => {
        if (!host.isConnected || host.dataset.bzsCommandOpen === 'true') return;
        const invoker = event.target instanceof Element ? event.target.closest('[aria-controls]') : null;
        if (invoker instanceof HTMLElement && invoker.getAttribute('aria-controls').split(/\s+/).includes(host.dataset.bzsCommandPalette)) {
            invoker.focus({ preventScroll: true });
        }
    }, { ...options, capture: true });

    host.addEventListener('keydown', event => {
        if (!event.target.matches('[data-bzs-command-search]')) return;
        if (event.isComposing) {
            event.stopPropagation();
            return;
        }
        if (event.ctrlKey || event.metaKey || event.altKey || event.shiftKey) return;
        if (['ArrowDown', 'ArrowUp', 'Enter'].includes(event.key)) event.preventDefault();
    }, options);

    const observer = new MutationObserver(() => revealActiveOption(host));
    observer.observe(host, { subtree: true, attributes: true, attributeFilter: ['aria-activedescendant'] });
    document.addEventListener('enhancedload', () => { if (!host.isConnected) detach(host); }, options);
    sessions.set(host, { controller, observer });
    host.dataset.bzsCommandReady = 'true';
}

function revealActiveOption(host) {
    const input = host.querySelector('[data-bzs-command-search]');
    const active = document.getElementById(input?.getAttribute('aria-activedescendant') ?? '');
    const list = active?.parentElement;
    if (!list) return;

    if (active.offsetTop < list.scrollTop) list.scrollTop = active.offsetTop;
    const bottom = active.offsetTop + active.offsetHeight;
    if (bottom > list.scrollTop + list.clientHeight) list.scrollTop = bottom - list.clientHeight;
}

export function detach(host) {
    const session = sessions.get(host);
    if (!session) return;
    session.controller.abort();
    session.observer.disconnect();
    sessions.delete(host);
    delete host.dataset.bzsCommandReady;
}
