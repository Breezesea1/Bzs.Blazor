const controllers = new WeakMap();

// InputFile retains readable browser handles on the original, disabled
// elements. Only the active, named picker participates in native FormData.
export function attach(root) {
    if (!root || controllers.has(root)) return;

    const originals = new WeakMap();
    const events = new AbortController();
    const options = { signal: events.signal };

    function synchronize() {
        const pickers = root.querySelectorAll(':scope > input[type="file"]');
        const active = pickers[0];
        if (!active) return;
        const selection = root.dataset.bzsFileSelection;
        if (!selection) {
            active.value = '';
            return;
        }

        const accepted = new DataTransfer();
        for (const position of selection.split(',')) {
            const [pickerIndex, fileIndex] = position.split(':').map(Number);
            const picker = pickers[pickerIndex];
            const file = (originals.get(picker) ?? picker?.files)?.[fileIndex];
            if (file) accepted.items.add(file);
        }
        active.files = accepted.files;
    }

    // The native InputFile listener has read the proposed files before the
    // event bubbles here. Until the owner accepts, keep the previous payload.
    root.addEventListener('change', event => {
        const picker = event.target;
        if (picker.parentElement !== root || !picker.matches('input[type="file"]')) return;
        originals.set(picker, Array.from(picker.files));
        synchronize();
    }, options);
    root.addEventListener('cancel', event => {
        if (event.target.parentElement === root) synchronize();
    }, options);

    const observer = new MutationObserver(synchronize);
    observer.observe(root, { childList: true, attributeFilter: ['data-bzs-file-selection'] });
    controllers.set(root, { observer, events });
    synchronize();
}

export function detach(root) {
    const controller = controllers.get(root);
    controller?.events.abort();
    controller?.observer.disconnect();
    controllers.delete(root);
}
