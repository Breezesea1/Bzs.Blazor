const controllers = new WeakMap();

export function attach(zone) {
    if (!zone || controllers.has(zone)) return;

    const controller = new AbortController();
    const options = { signal: controller.signal };
    controllers.set(zone, controller);

    function getPicker() {
        return Array.from(zone.querySelectorAll('[data-bzs-file-picker]'))
            .find(picker => picker.closest('[data-bzs-drop-zone]') === zone);
    }

    function isFileDrag(event) {
        return event.dataTransfer && Array.from(event.dataTransfer.types).includes('Files');
    }

    function reset() {
        zone.removeAttribute('data-bzs-drag-active');
    }

    function drag(event) {
        if (!isFileDrag(event) || event.defaultPrevented) return;

        event.preventDefault();
        const picker = getPicker();
        if (!picker || picker.matches(':disabled')) {
            event.dataTransfer.dropEffect = 'none';
            reset();
            return;
        }

        event.dataTransfer.dropEffect = 'copy';
        zone.setAttribute('data-bzs-drag-active', 'true');
    }

    zone.addEventListener('dragenter', drag, options);
    zone.addEventListener('dragover', drag, options);
    zone.addEventListener('dragleave', event => {
        if (!(event.relatedTarget instanceof Node) || !zone.contains(event.relatedTarget)) reset();
    }, options);
    zone.addEventListener('dragend', reset, options);
    zone.addEventListener('drop', event => {
        reset();
        if (!isFileDrag(event) || event.defaultPrevented) return;

        event.preventDefault();
        const picker = getPicker();
        if (!picker || picker.matches(':disabled') || event.dataTransfer.files.length === 0) return;

        // Run the browser's InputFile change path so the files remain streamable.
        picker.files = event.dataTransfer.files;
        picker.dispatchEvent(new Event('change', { bubbles: true }));
    }, options);
    zone.setAttribute('data-bzs-drop-ready', 'true');
}

export function detach(zone) {
    controllers.get(zone)?.abort();
    controllers.delete(zone);
    zone?.removeAttribute('data-bzs-drop-ready');
    zone?.removeAttribute('data-bzs-drag-active');
}
