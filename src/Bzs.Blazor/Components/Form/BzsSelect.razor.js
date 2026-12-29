const instances = new Map();
let invalidFocusScheduled = false;

// The hidden constraint element carries native required validation for the enhanced combobox.
// When the form reports it invalid, focus has to land on the visible trigger instead.
export function initialize(instanceId, root) {
    dispose(instanceId);

    const invalidHandler = event => {
        if (!event.target.matches('[data-bzs-select-constraint="true"]')) return;
        event.preventDefault();
        if (invalidFocusScheduled) return;
        invalidFocusScheduled = true;
        requestAnimationFrame(() => {
            invalidFocusScheduled = false;
            root.querySelector('[role="combobox"]')?.focus({ preventScroll: true });
        });
    };

    root.addEventListener('invalid', invalidHandler, true);
    // Keep the active descendant in the scrollable list without moving the
    // page or the keyboard focus held by the trigger or the search field.
    const observer = new MutationObserver(() => {
        const activeId = root.querySelector('[aria-activedescendant]')?.getAttribute('aria-activedescendant');
        const selected = activeId && document.getElementById(activeId);
        if (!selected || !root.contains(selected)) return;
        const list = selected.closest('[role="listbox"]');
        if (!list) return;
        const item = selected.getBoundingClientRect();
        const bounds = list.getBoundingClientRect();
        if (item.top < bounds.top) list.scrollTop += item.top - bounds.top;
        else if (item.bottom > bounds.bottom) list.scrollTop += item.bottom - bounds.bottom;
    });
    observer.observe(root, { subtree: true, childList: true, attributes: true, attributeFilter: ['aria-activedescendant'] });
    instances.set(instanceId, { root, invalidHandler, observer });
}

export function dispose(instanceId) {
    const instance = instances.get(instanceId);
    if (!instance) return;
    instances.delete(instanceId);
    instance.observer.disconnect();
    instance.root?.removeEventListener?.('invalid', instance.invalidHandler, true);
}
