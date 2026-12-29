// The DOM can receive focus and even be removed before the first JS interop
// round trip. Observe the panel's ancestry only while the panel is present.
const entries = new WeakMap();

export function observeRemoval(panel, removed) {
    const observer = new MutationObserver(() => {
        if (panel.isConnected) return;
        observer.disconnect();
        removed();
    });
    for (let parent = panel.parentNode; parent; parent = parent.parentNode) {
        observer.observe(parent, { childList: true });
    }
    return observer;
}

function trackEntry(event) {
    const source = event.relatedTarget;
    if (!(source instanceof HTMLElement) || !(event.target instanceof Element)) return;
    const panel = event.target.closest('[data-bzs-dialog], [data-bzs-drawer]');
    if (!panel || entries.has(panel) || panel.contains(source)) return;

    // No JS overlay instance exists yet to receive a deactivation callback.
    // Leave any subsequently focused element (including another modal) alone.
    const observer = observeRemoval(panel, () => {
        entries.delete(panel);
        if (source.isConnected && document.activeElement === document.body) {
            source.focus({ preventScroll: true });
        }
    });
    entries.set(panel, { source, observer });
}

export function startPanelFocusTracking() {
    document.addEventListener('focusin', trackEntry, true);
}

export function panelOpener(panel, interaction) {
    const focus = document.activeElement;
    const pending = entries.get(panel);
    pending?.observer.disconnect();
    // Activated panels have their own focus stack and removal observer.
    entries.set(panel, null);
    if (panel.contains(focus) && pending?.source.isConnected) return pending.source;
    if (interaction?.isConnected && !panel.contains(interaction)) return interaction;
    return focus instanceof HTMLElement && !panel.contains(focus) ? focus : null;
}
