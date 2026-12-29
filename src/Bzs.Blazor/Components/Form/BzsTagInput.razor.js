const connections = new WeakMap();

export function connect(input, receiver) {
    disconnect(input);
    if (!input?.isConnected) return;
    const controller = new AbortController();
    const options = { signal: controller.signal };

    input.addEventListener('keydown', event => {
        if (event.isComposing || event.keyCode === 229) {
            event.stopPropagation();
            return;
        }
        if (input.readOnly || input.disabled || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        if (['Enter', 'ArrowUp', 'ArrowDown'].includes(event.key)
            || (event.key === 'Backspace' && !input.value)) {
            event.preventDefault();
        }
    }, options);

    input.addEventListener('paste', event => {
        const clipboard = event.clipboardData?.getData('text/plain');
        if (input.readOnly || input.disabled || !clipboard || !/[,\r\n]/.test(clipboard)) return;
        event.preventDefault();
        const combined = input.value.slice(0, input.selectionStart) + clipboard + input.value.slice(input.selectionEnd);
        void receiver.invokeMethodAsync('PasteAsync', combined).catch(() => {});
    }, options);

    connections.set(input, controller);
}

export function focus(input) {
    input?.focus({ preventScroll: true });
}

export function reveal(root, id) {
    const option = document.getElementById(id);
    if (!root?.contains(option)) return;
    const panel = option.parentElement;
    const panelBounds = panel.getBoundingClientRect();
    const bounds = option.getBoundingClientRect();
    if (bounds.bottom > panelBounds.bottom) panel.scrollTop += bounds.bottom - panelBounds.bottom;
    else if (bounds.top < panelBounds.top) panel.scrollTop -= panelBounds.top - bounds.top;
}

export function disconnect(input) {
    connections.get(input)?.abort();
    connections.delete(input);
}
