const sessions = new WeakMap();

export function attach(panes, dotNet) {
    if (!panes?.isConnected || sessions.has(panes)) return;
    const handle = panes.querySelector(':scope > [role="separator"]');
    const controller = new AbortController();
    const options = { signal: controller.signal };
    let drag;

    const currentSize = () => Number(panes.dataset.bzsSplitterSize);
    const minimum = () => Number(handle.getAttribute('aria-valuemin'));
    const maximum = () => Number(handle.getAttribute('aria-valuemax'));
    const clamp = value => Math.min(maximum(), Math.max(minimum(), value));
    const inline = () => panes.dataset.bzsSplitterAxis === 'inline';
    const rtl = () => getComputedStyle(panes).direction === 'rtl';
    const syncLayout = () => panes.style.setProperty('--bzs-splitter-accepted', currentSize());
    syncLayout();

    function finishDrag() {
        if (!drag) return;
        const pointer = drag.pointer;
        drag = null;
        panes.removeAttribute('data-bzs-splitter-dragging');
        panes.style.removeProperty('--bzs-splitter-preview');
        if (handle.hasPointerCapture(pointer)) handle.releasePointerCapture(pointer);
    }

    async function request(size) {
        if (size === currentSize() || !panes.isConnected || controller.signal.aborted) return;
        try {
            await dotNet.invokeMethodAsync('NotifySizeRequestedAsync', size);
        } catch (error) {
            if (!controller.signal.aborted && panes.isConnected) throw error;
        }
    }

    handle.addEventListener('pointerdown', event => {
        if (!event.isPrimary || event.button !== 0 || drag || minimum() === maximum()) return;
        const axis = inline() ? 'width' : 'height';
        const available = panes.getBoundingClientRect()[axis] - handle.getBoundingClientRect()[axis];
        if (available <= 0) return;

        event.preventDefault();
        handle.focus({ preventScroll: true });
        handle.setPointerCapture(event.pointerId);
        drag = {
            pointer: event.pointerId,
            coordinate: inline() ? event.clientX : event.clientY,
            direction: inline() && rtl() ? -1 : 1,
            inline: inline(),
            available,
            start: currentSize(),
            size: currentSize(),
        };
        panes.dataset.bzsSplitterDragging = 'true';
    }, options);

    handle.addEventListener('pointermove', event => {
        if (drag?.pointer !== event.pointerId) return;
        const coordinate = drag.inline ? event.clientX : event.clientY;
        const proposed = drag.start + drag.direction * (coordinate - drag.coordinate) / drag.available * 100;
        drag.size = clamp(Math.round(proposed * 100) / 100);
        panes.style.setProperty('--bzs-splitter-preview', drag.size);
    }, options);

    handle.addEventListener('pointerup', async event => {
        if (drag?.pointer !== event.pointerId) return;
        const size = drag.size;
        finishDrag();
        await request(size);
    }, options);

    for (const name of ['pointercancel', 'lostpointercapture']) {
        handle.addEventListener(name, event => { if (drag?.pointer === event.pointerId) finishDrag(); }, options);
    }

    handle.addEventListener('keydown', async event => {
        if (event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        if (event.key === 'Escape' && drag) {
            event.preventDefault();
            finishDrag();
            return;
        }
        if (drag) return;
        const forward = inline() ? (rtl() ? 'ArrowLeft' : 'ArrowRight') : 'ArrowDown';
        const backward = inline() ? (rtl() ? 'ArrowRight' : 'ArrowLeft') : 'ArrowUp';
        const step = Number(panes.dataset.bzsSplitterStep);
        let size = currentSize();
        if (event.key === 'Home') size = minimum();
        else if (event.key === 'End') size = maximum();
        else if (event.key === forward) size += step;
        else if (event.key === backward) size -= step;
        else return;

        event.preventDefault();
        await request(clamp(size));
    }, options);

    const observer = new MutationObserver(() => {
        finishDrag();
        syncLayout();
    });
    observer.observe(panes, { attributes: true, attributeFilter: ['data-bzs-splitter-size', 'data-bzs-splitter-axis'] });
    observer.observe(handle, { attributes: true, attributeFilter: ['aria-valuemin', 'aria-valuemax'] });
    sessions.set(panes, { controller, observer, finishDrag });
}

export function detach(panes) {
    const session = sessions.get(panes);
    if (!session) return;
    session.controller.abort();
    session.observer.disconnect();
    session.finishDrag();
    sessions.delete(panes);
}
