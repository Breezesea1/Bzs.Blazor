const listeners = new WeakMap();

export function attach(list) {
    if (!list?.isConnected || listeners.has(list)) return;

    const onKeyDown = event => {
        if (event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        if (!['ArrowLeft', 'ArrowRight', 'Home', 'End'].includes(event.key)) return;

        const enabled = Array.from(list.querySelectorAll('button:not(:disabled)'));
        const current = enabled.indexOf(event.target);
        if (current === -1) return;

        const rtl = getComputedStyle(list).direction === 'rtl';
        const forward = (event.key === 'ArrowRight') !== rtl;
        const next = event.key === 'Home' ? 0 : event.key === 'End' ? enabled.length - 1
            : Math.max(0, Math.min(enabled.length - 1, current + (forward ? 1 : -1)));
        event.preventDefault();
        enabled[next].focus();
    };

    listeners.set(list, onKeyDown);
    list.addEventListener('keydown', onKeyDown);
}

export function detach(list) {
    const listener = listeners.get(list);
    if (!listener) return;
    list.removeEventListener('keydown', listener);
    listeners.delete(list);
}
