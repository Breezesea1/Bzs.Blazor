const listeners = new WeakMap();
const rootSelector = '[data-bzs-accordion]';
const toggleSelector = '[data-bzs-accordion-toggle]:not(:disabled)';

export function attach(root) {
    if (!root?.isConnected || listeners.has(root)) return;

    const listener = event => {
        if (event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        if (!event.target.matches(toggleSelector) || event.target.closest(rootSelector) !== root) return;
        const buttons = Array.from(root.querySelectorAll(toggleSelector)).filter(button => button.closest(rootSelector) === root);
        const index = buttons.indexOf(event.target);
        let next;
        switch (event.key) {
            case 'ArrowUp': next = (index + buttons.length - 1) % buttons.length; break;
            case 'ArrowDown': next = (index + 1) % buttons.length; break;
            case 'Home': next = 0; break;
            case 'End': next = buttons.length - 1; break;
            default: return;
        }
        event.preventDefault();
        buttons[next].focus();
    };

    root.addEventListener('keydown', listener);
    listeners.set(root, listener);
}

export function detach(root) {
    const listener = listeners.get(root);
    if (!listener) return;
    root.removeEventListener('keydown', listener);
    listeners.delete(root);
}
