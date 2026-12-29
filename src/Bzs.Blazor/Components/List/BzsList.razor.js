const instances = new WeakMap();
const navigationKeys = new Set(['ArrowUp', 'ArrowDown', 'PageUp', 'PageDown', 'Home', 'End']);

export function update(viewport, receiver, generation, first, height, itemHeight, focusRevision) {
    if (!viewport?.isConnected) return;
    let controller = instances.get(viewport);
    if (!controller) {
        controller = new ListViewport(viewport, receiver);
        instances.set(viewport, controller);
    }
    controller.update(generation, first, height, itemHeight, focusRevision);
}

export function disconnect(viewport) {
    instances.get(viewport)?.dispose();
    instances.delete(viewport);
}

class ListViewport {
    #events = new AbortController();
    #resize;
    #viewport;
    #receiver;
    #itemHeight;
    #generation;
    #focusRevision = 0;
    #focusedAction;
    #frame = 0;
    #lastReport;
    #navigating = false;

    constructor(viewport, receiver) {
        this.#viewport = viewport;
        this.#receiver = receiver;
        const options = { signal: this.#events.signal };
        viewport.addEventListener('scroll', () => this.#schedule(), { ...options, passive: true });
        viewport.addEventListener('keydown', event => this.#navigate(event), options);
        document.addEventListener('focusin', event => {
            const target = event.target;
            this.#focusedAction = this.#ownsAction(target) ? target : null;
        }, options);
        document.addEventListener('pointerdown', event => {
            if (!viewport.contains(event.target)) this.#focusedAction = null;
        }, { ...options, capture: true });
        window.addEventListener('blur', () => { this.#focusedAction = null; }, options);
        this.#resize = new ResizeObserver(() => this.#schedule());
        this.#resize.observe(viewport);
    }

    update(generation, first, height, itemHeight, focusRevision) {
        const viewport = this.#viewport;
        const reset = this.#generation !== generation;
        this.#generation = generation;
        this.#itemHeight = itemHeight;
        if (itemHeight) {
            const total = Number(viewport.dataset.bzsCollectionTotal);
            const start = Number(viewport.dataset.bzsCollectionStart);
            viewport.style.setProperty('--bzs-collection-viewport-height', height + 'px');
            viewport.style.setProperty('--bzs-collection-item-height', itemHeight + 'px');
            viewport.style.setProperty('--bzs-collection-total-height', (total * itemHeight) + 'px');
            viewport.style.setProperty('--bzs-collection-before-height', (start * itemHeight) + 'px');
        }
        if (reset) {
            viewport.scrollTop = first * itemHeight;
            this.#lastReport = null;
        }
        const action = () => viewport.querySelector(
            `:scope > [data-bzs-collection-items] > li > [data-bzs-collection-action="${viewport.dataset.bzsCollectionActive}"]`);
        if (focusRevision !== this.#focusRevision) {
            this.#focusRevision = focusRevision;
            const target = action();
            target?.focus({ preventScroll: true });
            target?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
        } else if (this.#focusedAction && !this.#focusedAction.isConnected && document.activeElement === document.body) {
            // A refreshed or removed row may have been focused. An ordinary scroll keeps its viewport in place.
            const target = reset ? action() ?? viewport : viewport;
            target.focus({ preventScroll: true });
        }
        this.#schedule();
    }

    dispose() {
        this.#events.abort();
        this.#resize.disconnect();
        cancelAnimationFrame(this.#frame);
    }

    #ownsAction(target) {
        return target instanceof HTMLElement && target.hasAttribute('data-bzs-collection-action')
            && target.closest('[data-bzs-collection-viewport]') === this.#viewport;
    }

    #schedule() {
        if (!this.#itemHeight || this.#frame) return;
        this.#frame = requestAnimationFrame(() => {
            this.#frame = 0;
            const viewport = this.#viewport;
            if (!viewport.isConnected || !viewport.clientHeight || !this.#itemHeight || this.#navigating) return;
            const first = Math.floor(viewport.scrollTop / this.#itemHeight);
            const count = Math.ceil(viewport.clientHeight / this.#itemHeight) + 1;
            const report = this.#generation + '/' + first + '/' + count;
            if (report === this.#lastReport) return;
            this.#lastReport = report;
            void this.#receiver.invokeMethodAsync('ReportWindowAsync', this.#generation, first, count).catch(() => {});
        });
    }

    #navigate(event) {
        if (event.isComposing || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        const target = event.target;
        const action = this.#ownsAction(target);
        if (action && event.repeat && ['Enter', ' '].includes(event.key)) {
            event.preventDefault();
            return;
        }
        if (!navigationKeys.has(event.key) || (!action && (target !== this.#viewport ||
            !this.#viewport.querySelector(':scope > [data-bzs-collection-items] > li > [data-bzs-collection-action]')))) return;
        event.preventDefault();
        if (this.#navigating) return;
        const index = action ? Number(target.dataset.bzsCollectionAction) : -1;
        this.#navigating = true;
        void this.#receiver.invokeMethodAsync('NavigateAsync', this.#generation, index, event.key)
            .catch(() => {})
            .finally(() => {
                this.#navigating = false;
                this.#schedule();
            });
    }
}
