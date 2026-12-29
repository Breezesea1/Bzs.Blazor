const listeners = new WeakMap();

export function attach(target) {
    if (!target?.isConnected || listeners.has(target)) return;

    const controller = new AbortController();
    listeners.set(target, controller);
    target.addEventListener('keydown', event => {
        const invokesMenu = event.key === 'ContextMenu' || (event.shiftKey && event.key === 'F10');
        if (!invokesMenu || event.defaultPrevented || target.tabIndex < 0) return;

        event.preventDefault();
        if (event.repeat) return;

        // Use the same request path as a native contextmenu event. With no button,
        // the overlay stays anchored to the target as the page moves.
        target.dispatchEvent(new MouseEvent('contextmenu', {
            bubbles: true,
            cancelable: true,
            button: -1
        }));
    }, { signal: controller.signal });
}

export function detach(target) {
    listeners.get(target)?.abort();
    listeners.delete(target);
}
