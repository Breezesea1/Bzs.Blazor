const instances = new Map();

const minimumColumnWidth = 48;
const keyboardStep = 16;

export function synchronizeSelection(table, rangeSelection) {
    const selectAll = table?.querySelector(":scope > thead > tr > th > [data-bzs-data-grid-select-all]");
    if (selectAll) {
        const state = selectAll.getAttribute("aria-checked");
        selectAll.checked = state === "true";
        selectAll.indeterminate = state === "mixed";
    }

    for (const input of table?.querySelectorAll(":scope > tbody > tr > td > [data-bzs-data-grid-row-select]") ?? []) {
        input.checked = input.closest("tr")?.dataset.bzsDataGridSelected === "true";
    }

    if (rangeSelection) {
        table?.addEventListener("keydown", activateSelectionRange);
    } else {
        table?.removeEventListener("keydown", activateSelectionRange);
    }
}

function activateSelectionRange(event) {
    const input = event.target;
    if (event.key !== " " || !event.shiftKey || event.altKey || event.ctrlKey || event.metaKey
        || !input.matches?.('[data-bzs-data-grid-row-select][aria-keyshortcuts="Shift+Space"]')
        || input.closest("table") !== event.currentTarget || input.disabled) {
        return;
    }

    // Some browsers omit modifiers from the native keyboard-generated click.
    event.preventDefault();
    if (!event.repeat) {
        input.dispatchEvent(new MouseEvent("click", { bubbles: true, cancelable: true, shiftKey: true }));
    }
}

/**
 * Applies declared column widths through the CSSOM and wires the resize handles.
 * Widths live on the `col` elements so no inline style attribute is emitted by the
 * server-rendered markup, keeping the default path compatible with `style-src 'self'`.
 */
export function applyColumnLayout(table, resizable, reference, reorderable) {
    if (!table) {
        return;
    }

    let instance = instances.get(table);
    if (!instance) {
        instance = new ColumnLayoutController(table);
        instances.set(table, instance);
    }

    instance.update(resizable, reference, reorderable);
}

export function disposeColumnLayout(table) {
    const instance = instances.get(table);
    if (!instance) {
        return;
    }

    instance.dispose();
    instances.delete(table);
}

class ColumnLayoutController {
    #table;
    #reference = null;
    #resizable = false;
    #activeKey = null;
    #activePointerId = null;
    #previewWidth = null;
    #startX = 0;
    #startWidth = 0;
    #handlePointerDown;
    #handlePointerMove;
    #handlePointerUp;
    #handleKeyDown;
    #resizeObserver;
    #rowsObserver;
    #stickyHeaders = [];
    #stickyInsets = new WeakMap();
    #reorder = null;

    constructor(table) {
        this.#table = table;
        this.#handlePointerDown = (event) => this.#onPointerDown(event);
        this.#handlePointerMove = (event) => this.#onPointerMove(event);
        this.#handlePointerUp = (event) => this.#onPointerUp(event);
        this.#handleKeyDown = (event) => this.#onKeyDown(event);
        this.#resizeObserver = new ResizeObserver(() => this.#synchronizeMeasurements());
        this.#rowsObserver = new MutationObserver(() => this.#applyStickyOffsets());
        table.addEventListener("pointerdown", this.#handlePointerDown);
        table.addEventListener("keydown", this.#handleKeyDown);
    }

    update(resizable, reference, reorderable) {
        this.#resizable = resizable === true;
        if (reference) {
            this.#reference = reference;
        }

        if (reorderable && !this.#reorder) {
            this.#reorder = new ColumnReorderController(this.#table, this.#reference);
        } else if (!reorderable && this.#reorder) {
            this.#reorder.dispose();
            this.#reorder = null;
        }

        this.#activeKey = null;
        this.#activePointerId = null;
        this.#previewWidth = null;
        this.#detachDragListeners();
        this.#applyDeclaredWidths();
        const headers = this.#headers();
        this.#stickyHeaders = headers.filter(header => header.dataset.bzsSticky !== "none");
        this.#resizeObserver.disconnect();
        this.#rowsObserver.disconnect();
        if (this.#resizable || this.#stickyHeaders.length > 0) {
            this.#resizeObserver.observe(this.#table);
            headers.forEach(header => this.#resizeObserver.observe(header));
        }
        if (this.#stickyHeaders.length > 0) {
            this.#rowsObserver.observe(this.#table, { childList: true, subtree: true });
        }
        this.#synchronizeMeasurements();
    }

    dispose() {
        this.#reorder?.dispose();
        this.#table.removeEventListener("pointerdown", this.#handlePointerDown);
        this.#table.removeEventListener("keydown", this.#handleKeyDown);
        this.#detachDragListeners();
        this.#resizeObserver.disconnect();
        this.#rowsObserver.disconnect();
        this.#reference = null;
    }

    #applyDeclaredWidths() {
        const headers = this.#headers();
        for (const header of headers) {
            const key = header.dataset.bzsDataGridColumn;
            const column = this.#findColumn(key);
            if (!column) {
                continue;
            }

            const width = header.dataset.bzsWidth;
            const minWidth = header.dataset.bzsMinWidth;
            if (width) {
                column.style.setProperty("width", width);
            } else {
                column.style.removeProperty("width");
            }

            if (minWidth) {
                column.style.setProperty("min-width", minWidth);
            } else {
                column.style.removeProperty("min-width");
            }
        }
    }

    #headers() {
        return Array.from(this.#table.querySelectorAll(":scope > thead > tr > th[data-bzs-data-grid-column]"));
    }

    #synchronizeMeasurements() {
        this.#applyStickyOffsets();
        this.#syncHandleValues();
    }

    #applyStickyOffsets() {
        const offsets = new Map();
        let start = 0;
        let end = 0;
        for (const header of this.#stickyHeaders) {
            if (header.dataset.bzsSticky === "start") {
                offsets.set(header.dataset.bzsDataGridColumn, ["inset-inline-start", start]);
                start += header.getBoundingClientRect().width;
            }
        }
        for (const header of this.#stickyHeaders.slice().reverse()) {
            if (header.dataset.bzsSticky === "end") {
                offsets.set(header.dataset.bzsDataGridColumn, ["inset-inline-end", end]);
                end += header.getBoundingClientRect().width;
            }
        }

        for (const row of this.#table.rows) {
            for (const cell of row.cells) {
                const offset = offsets.get(cell.dataset.bzsDataGridColumn);
                const previous = this.#stickyInsets.get(cell);
                if (previous && previous !== offset?.[0]) {
                    cell.style.removeProperty(previous);
                    this.#stickyInsets.delete(cell);
                }
                if (offset) {
                    cell.style.setProperty(offset[0], `${offset[1]}px`);
                    this.#stickyInsets.set(cell, offset[0]);
                }
            }
        }
    }

    /**
     * Keeps the resize handles' value semantics in pixels, matching what the pointer
     * and keyboard paths actually resize. The server only knows the static minimum;
     * measured widths belong to the browser.
     */
    #syncHandleValues() {
        const handles = this.#table.querySelectorAll(":scope > thead [data-bzs-data-grid-resize]");
        if (handles.length === 0) {
            return;
        }

        const tableWidth = Math.round(this.#table.getBoundingClientRect().width);
        const maximum = Math.max(tableWidth, minimumColumnWidth);
        for (const handle of handles) {
            handle.setAttribute("aria-valuemin", String(minimumColumnWidth));
            handle.setAttribute("aria-valuemax", String(maximum));
            const width = this.#measure(handle.dataset.bzsDataGridResize);
            if (width > 0) {
                handle.setAttribute("aria-valuenow", String(Math.min(maximum, Math.max(minimumColumnWidth, Math.round(width)))));
            }
        }
    }

    #findColumn(key) {
        if (!key) {
            return null;
        }

        return this.#table.querySelector(`:scope > colgroup > col[data-bzs-data-grid-column="${CSS.escape(key)}"]`);
    }

    #findHandleKey(target) {
        const handle = target instanceof Element
            ? target.closest("[data-bzs-data-grid-resize]")
            : null;
        return handle?.closest("table") === this.#table ? handle.dataset.bzsDataGridResize : null;
    }

    #measure(key) {
        const header = this.#table.querySelector(
            `:scope > thead > tr > th[data-bzs-data-grid-column="${CSS.escape(key)}"]`);
        return header ? header.getBoundingClientRect().width : 0;
    }

    #isRightToLeft() {
        return getComputedStyle(this.#table).direction === "rtl";
    }

    #onPointerDown(event) {
        if (!this.#resizable || event.button !== 0 || this.#activeKey) {
            return;
        }

        const key = this.#findHandleKey(event.target);
        if (!key) {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        this.#activeKey = key;
        this.#activePointerId = event.pointerId;
        this.#startX = event.clientX;
        this.#startWidth = this.#measure(key);
        this.#table.ownerDocument.addEventListener("pointermove", this.#handlePointerMove);
        this.#table.ownerDocument.addEventListener("pointerup", this.#handlePointerUp);
        this.#table.ownerDocument.addEventListener("pointercancel", this.#handlePointerUp);
    }

    #onPointerMove(event) {
        if (!this.#activeKey || event.pointerId !== this.#activePointerId) {
            return;
        }

        const delta = this.#isRightToLeft()
            ? this.#startX - event.clientX
            : event.clientX - this.#startX;
        const column = this.#findColumn(this.#activeKey);
        if (column) {
            this.#previewWidth = this.#clampWidth(this.#startWidth + delta);
            column.style.setProperty("width", `${this.#previewWidth}px`);
            this.#synchronizeMeasurements();
        }
    }

    #onPointerUp(event) {
        if (!this.#activeKey || event.pointerId !== this.#activePointerId) {
            return;
        }

        const key = this.#activeKey;
        const width = this.#previewWidth;
        this.#activeKey = null;
        this.#activePointerId = null;
        this.#previewWidth = null;
        this.#detachDragListeners();
        if (width !== null) {
            this.#applyDeclaredWidths();
            this.#synchronizeMeasurements();
            if (event.type !== "pointercancel") {
                this.#report(key, width);
            }
        }
    }

    #onKeyDown(event) {
        if (!this.#resizable) {
            return;
        }

        const key = this.#findHandleKey(event.target);
        if (!key) {
            return;
        }

        const rightToLeft = this.#isRightToLeft();
        let step = 0;
        if (event.key === "ArrowLeft") {
            step = rightToLeft ? keyboardStep : -keyboardStep;
        } else if (event.key === "ArrowRight") {
            step = rightToLeft ? -keyboardStep : keyboardStep;
        } else {
            return;
        }

        event.preventDefault();
        this.#report(key, this.#clampWidth(this.#measure(key) + step));
    }

    #clampWidth(width) {
        return Math.max(minimumColumnWidth, Math.round(width));
    }

    #report(key, width) {
        if (!this.#reference || !Number.isFinite(width)) {
            return;
        }

        this.#reference.invokeMethodAsync("ReportColumnResizedAsync", key, width).catch(() => {
            // A disconnected circuit must not break browser-side resizing.
        });
    }

    #detachDragListeners() {
        const document = this.#table.ownerDocument;
        document.removeEventListener("pointermove", this.#handlePointerMove);
        document.removeEventListener("pointerup", this.#handlePointerUp);
        document.removeEventListener("pointercancel", this.#handlePointerUp);
    }
}

class ColumnReorderController {
    #table;
    #reference;
    #listeners = new AbortController();
    #drag = null;
    #target = null;

    constructor(table, reference) {
        this.#table = table;
        this.#reference = reference;
        const options = { signal: this.#listeners.signal };
        table.addEventListener("pointerdown", event => this.#start(event), options);
        table.addEventListener("pointermove", event => this.#move(event), options);
        table.addEventListener("pointerup", event => this.#finish(event), options);
        table.addEventListener("pointercancel", event => this.#finish(event), options);
        table.addEventListener("lostpointercapture", event => this.#finish(event), options);
        table.addEventListener("keydown", event => this.#key(event), options);
    }

    dispose() {
        this.#clear();
        this.#listeners.abort();
    }

    #handle(target) {
        const handle = target instanceof Element ? target.closest("[data-bzs-data-grid-move]") : null;
        return handle?.closest("table") === this.#table ? handle : null;
    }

    #start(event) {
        const handle = this.#handle(event.target);
        if (!handle || event.button !== 0 || this.#drag) {
            return;
        }

        handle.focus();
        handle.setPointerCapture(event.pointerId);
        this.#drag = { handle, id: event.pointerId };
        event.preventDefault();
    }

    #move(event) {
        if (this.#drag?.id !== event.pointerId) {
            return;
        }

        const hit = this.#table.ownerDocument.elementFromPoint(event.clientX, event.clientY);
        const header = hit?.closest("th[data-bzs-data-grid-column]");
        const source = this.#drag.handle.closest("th");
        const target = header?.closest("table") === this.#table && header !== source
            && header.dataset.bzsSticky === source.dataset.bzsSticky ? header : null;
        if (target !== this.#target) {
            this.#target?.removeAttribute("data-bzs-move-target");
            this.#target = target;
            target?.setAttribute("data-bzs-move-target", "");
        }
    }

    #finish(event) {
        if (this.#drag?.id !== event.pointerId) {
            return;
        }

        const handle = this.#drag.handle;
        const target = this.#target?.dataset.bzsDataGridColumn;
        this.#clear();
        if (event.type === "pointerup" && target) {
            this.#commit(handle, target);
        }
    }

    #clear() {
        const drag = this.#drag;
        this.#drag = null;
        this.#target?.removeAttribute("data-bzs-move-target");
        this.#target = null;
        if (drag?.handle.hasPointerCapture(drag.id)) {
            drag.handle.releasePointerCapture(drag.id);
        }
    }

    #key(event) {
        const handle = this.#handle(event.target);
        if (!handle) {
            return;
        }
        if (event.key === "Escape" && this.#drag) {
            event.preventDefault();
            this.#clear();
            return;
        }
        if (event.key !== "ArrowLeft" && event.key !== "ArrowRight") {
            return;
        }

        event.preventDefault();
        const rtl = getComputedStyle(this.#table).direction === "rtl";
        const header = handle.closest("th");
        const next = (event.key === "ArrowRight") !== rtl;
        const peer = next ? header.nextElementSibling : header.previousElementSibling;
        if (peer?.dataset.bzsSticky === header.dataset.bzsSticky) {
            this.#commit(handle, peer.dataset.bzsDataGridColumn);
        }
    }

    async #commit(handle, target) {
        const key = handle.dataset.bzsDataGridMove;
        try {
            await this.#reference.invokeMethodAsync("ReportColumnMovedAsync", key, target);
            requestAnimationFrame(() => {
                const document = this.#table.ownerDocument;
                if (document.activeElement === document.body || document.activeElement === handle) {
                    this.#table.querySelector(
                        `:scope > thead [data-bzs-data-grid-move="${CSS.escape(key)}"]`)?.focus();
                }
            });
        } catch {
            // A disconnected grid cannot accept a layout change.
        }
    }
}
const viewports = new WeakMap();

export function applyViewport(viewport, table, reference, height, rowHeight, generation) {
    if (!viewport || !table) {
        return;
    }

    let controller = viewports.get(viewport);
    if (!controller) {
        controller = new GridViewport(viewport, table, reference);
        viewports.set(viewport, controller);
    }
    controller.update(height, rowHeight, generation);
}

export function disposeViewport(viewport) {
    viewports.get(viewport)?.dispose();
    viewports.delete(viewport);
}

function virtualHeaderOffset(viewport, table) {
    const stickyHeader = viewport.closest("[data-bzs-sticky-header]")?.dataset.bzsStickyHeader === "true";
    return stickyHeader ? 0 : (table.tHead?.offsetHeight ?? 0);
}

class GridViewport {
    #viewport;
    #table;
    #reference;
    #resizeObserver;
    #windowObserver;
    #events = new AbortController();
    #rowHeight;
    #generation;
    #lastReport;
    #failedScroll = null;
    #endAnchor = null;
    #frame = 0;

    constructor(viewport, table, reference) {
        this.#viewport = viewport;
        this.#table = table;
        this.#reference = reference;
        viewport.addEventListener("scroll", () => this.#schedule(), { passive: true, signal: this.#events.signal });
        this.#resizeObserver = new ResizeObserver(() => this.#schedule());
        this.#resizeObserver.observe(viewport);
        this.#windowObserver = new MutationObserver(() => this.#applyWindow());
        this.#windowObserver.observe(viewport, {
            attributes: true,
            attributeFilter: ["data-bzs-window-start", "data-bzs-window-count", "data-bzs-window-total"],
        });
        if (table.tHead) {
            this.#resizeObserver.observe(table.tHead);
        }
    }

    update(height, rowHeight, generation) {
        const viewport = this.#viewport;
        const attaching = this.#generation === undefined;
        // A reader can scroll the initial rows before the interop module arrives.
        // Capture the end before the real row height and spacers change its position.
        if (attaching) {
            this.#captureEnd();
        }
        viewport.style.setProperty("--bzs-grid-window-height", `${height}px`);
        viewport.style.setProperty("--bzs-grid-row-height", `${rowHeight}px`);
        this.#rowHeight = rowHeight;

        if (this.#generation !== generation) {
            this.#generation = generation;
            this.#lastReport = null;
            this.#failedScroll = null;
            if (!attaching) {
                this.#endAnchor = null;
                viewport.scrollTop = 0;
            }
        }

        this.#applyWindow();
        const count = Number(viewport.dataset.bzsWindowCount);
        const start = Number(viewport.dataset.bzsWindowStart);
        const failed = viewport.hasAttribute("data-bzs-window-failed");
        // A newer scroll can precede the next animation-frame report. Never
        // replace that request with the fallback position of a failed window.
        if (failed && this.#failedScroll === null && count > 0 && this.#measurement().report === this.#lastReport) {
            const requested = viewport.scrollTop;
            viewport.scrollTop = start * rowHeight;
            this.#failedScroll = { requested, top: viewport.scrollTop };
            this.#lastReport = this.#measurement().report;
        } else if (!failed && !viewport.hasAttribute("data-bzs-window-loading") && this.#failedScroll !== null) {
            const { requested } = this.#failedScroll;
            this.#failedScroll = null;
            viewport.scrollTop = requested;
            // If the retried row no longer fits, report the actual visible window.
            this.#lastReport = viewport.scrollTop === requested ? this.#measurement().report : null;
        }
        this.#schedule();
    }

    dispose() {
        this.#events.abort();
        this.#resizeObserver.disconnect();
        this.#windowObserver.disconnect();
        cancelAnimationFrame(this.#frame);
        this.#viewport.style.removeProperty("--bzs-grid-window-height");
        this.#viewport.style.removeProperty("--bzs-grid-row-height");
    }

    #captureEnd() {
        const viewport = this.#viewport;
        const top = viewport.scrollTop;
        this.#endAnchor = top > 0 && top >= viewport.scrollHeight - viewport.clientHeight - 1
            ? { top, total: Number(viewport.dataset.bzsWindowTotal) }
            : null;
    }

    #leftPosition(top) {
        const viewport = this.#viewport;
        const current = viewport.scrollTop;
        // Replacing a window may clamp the offset to a shorter table's end
        // (even zero) before the new spacers arrive. That's not a user scroll.
        return current !== top && (current > top || current < viewport.scrollHeight - viewport.clientHeight - 1);
    }

    #applyWindow() {
        const viewport = this.#viewport;
        const total = Number(viewport.dataset.bzsWindowTotal);
        if (this.#endAnchor && (this.#endAnchor.total !== total || this.#leftPosition(this.#endAnchor.top))) {
            this.#endAnchor = null;
        }
        // Scrolling a few pixels within the fallback row doesn't request a
        // different window. Only another window supersedes the retry.
        if (this.#failedScroll && this.#leftPosition(this.#failedScroll.top)
            && this.#measurement().report !== this.#lastReport) {
            this.#failedScroll = null;
        }

        const start = Math.min(Number(viewport.dataset.bzsWindowStart), total);
        const count = Number(viewport.dataset.bzsWindowCount);
        const before = this.#table.querySelector(':scope > tbody > [data-bzs-grid-spacer="before"] > td');
        const after = this.#table.querySelector(':scope > tbody > [data-bzs-grid-spacer="after"] > td');
        before?.style.setProperty("height", `${start * this.#rowHeight}px`);
        after?.style.setProperty("height", `${Math.max(0, total - start - count) * this.#rowHeight}px`);

        if (this.#failedScroll && this.#failedScroll.top !== viewport.scrollTop) {
            // A smaller result can clamp the fallback and dispatch a scroll
            // frame before update() receives the successful retry.
            this.#failedScroll.top = viewport.scrollTop;
            this.#lastReport = this.#measurement().report;
        }
        if (this.#endAnchor && !this.#failedScroll && !viewport.hasAttribute("data-bzs-window-failed")) {
            viewport.scrollTop = viewport.scrollHeight;
            this.#endAnchor.top = viewport.scrollTop;
        }
    }

    #measurement() {
        const height = this.#viewport.clientHeight;
        const offset = this.#viewport.scrollTop - virtualHeaderOffset(this.#viewport, this.#table);
        const first = Math.floor(Math.max(0, offset) / this.#rowHeight);
        const count = Math.ceil(height / this.#rowHeight) + 1;
        return { height, first, count, report: first + '/' + count };
    }

    #schedule() {
        if (this.#frame) {
            return;
        }

        this.#frame = requestAnimationFrame(() => {
            this.#frame = 0;
            const { height, first, count, report } = this.#measurement();
            if (!height) {
                return;
            }
            this.#captureEnd();
            if (this.#lastReport !== report) {
                this.#lastReport = report;
                this.#failedScroll = null;
                this.#reference.invokeMethodAsync("ReportViewportAsync", first, count, this.#generation)
                    .catch(() => { /* The grid may be disconnected. */ });
            }
        });
    }
}
const keyboardControllers = new WeakMap();

export function applyKeyboard(table, feedback) {
    if (!table || !feedback) {
        return;
    }

    let keyboard = keyboardControllers.get(table);
    if (!keyboard) {
        keyboard = new GridKeyboard(table);
        keyboardControllers.set(table, keyboard);
    }
    keyboard.update(feedback);
    table.dataset.bzsGridKeyboardReady = "true";
}

export function disposeKeyboard(table) {
    keyboardControllers.get(table)?.dispose();
    keyboardControllers.delete(table);
    if (table) {
        delete table.dataset.bzsGridKeyboardReady;
    }
}

export function focusGridEdit(table, regionId, id, returning) {
    const root = table?.closest(".bzs-data-grid");
    if (!root) {
        return;
    }
    const doc = table.ownerDocument;
    const region = doc.getElementById(regionId);
    const active = doc.activeElement;
    const match = doc.getElementById(id);
    const review = root.querySelector(":scope > .bzs-data-grid__surface > [data-bzs-grid-edit-review]");
    if (active !== doc.body && !region?.contains(active) && !table.contains(active) && !review?.contains(active)) {
        return;
    }
    const target = returning
        ? match ?? review ?? table.querySelector(":scope > thead th[tabindex='0']") ?? table.parentElement
        : match ?? region;
    target?.focus();
}

export function focusGridGroup(table) {
    table?.querySelector(":scope > tbody > tr > th [data-bzs-grid-group-focus]")?.focus({ preventScroll: true });
}

const treeKeyboards = new WeakMap();

export function applyTreeKeyboard(table) {
    if (!table) {
        return;
    }
    let keyboard = treeKeyboards.get(table);
    if (!keyboard) {
        keyboard = new GridTreeKeyboard(table);
        treeKeyboards.set(table, keyboard);
    }
    keyboard.update();
    table.dataset.bzsGridTreeReady = "true";
}

export function disposeTreeKeyboard(table) {
    treeKeyboards.get(table)?.dispose();
    treeKeyboards.delete(table);
    if (table) {
        delete table.dataset.bzsGridTreeReady;
    }
}

class GridTreeKeyboard {
    #table;
    #events = new AbortController();
    #activeRow;
    #focused;
    #trail = [];
    #inDetail = false;
    #openingDetail;

    constructor(table) {
        this.#table = table;
        const options = { signal: this.#events.signal };
        table.addEventListener("keydown", event => this.#key(event), options);
        table.addEventListener("focusin", event => this.#rememberFocus(event.target), options);
        table.addEventListener("click", event => {
            this.#openingDetail = null;
            if (!event.isTrusted || event.defaultPrevented) return;
            const toggle = event.target.closest('[data-bzs-grid-tree-detail-toggle][aria-expanded="false"]');
            if (toggle?.closest("table") !== table) return;
            // WebKit does not always focus a tapped button.
            toggle.focus({ preventScroll: true });
            const { top, left } = toggle.getBoundingClientRect();
            this.#openingDetail = { toggle, top, left };
        }, options);
        table.addEventListener("focusout", event => {
            if (event.relatedTarget && !table.contains(event.relatedTarget)) {
                this.#focused = null;
                this.#trail = [];
            }
        }, options);
    }

    #rows() {
        return Array.from(this.#table.querySelectorAll(":scope > tbody > tr[data-bzs-grid-tree-row]"));
    }

    #rowWithId(id) {
        return id ? this.#table.querySelector(`:scope > tbody > tr[id="${CSS.escape(id)}"]`) : null;
    }

    #rememberFocus(element) {
        const detail = element.closest("tr[data-bzs-grid-tree-detail]");
        const row = detail ? this.#rowWithId(detail.dataset.bzsGridTreeDetail)
            : element.closest("tr[data-bzs-grid-tree-row]");
        this.#focused = row && row.closest("table") === this.#table ? element : null;
        this.#inDetail = this.#focused !== null && detail !== null;
        this.#trail = [];
        if (!this.#focused) {
            return;
        }
        this.#activate(row);
        for (let ancestor = row; ancestor; ancestor = this.#rowWithId(ancestor.dataset.bzsGridTreeParent)) {
            this.#trail.push(ancestor);
        }
    }

    #activate(row, rows = this.#rows()) {
        for (const entry of rows) {
            entry.tabIndex = entry === row ? 0 : -1;
        }
        this.#activeRow = row;
    }

    update() {
        const rows = this.#rows();
        const fallback = this.#trail.find(row => rows.includes(row));
        this.#activate(rows.includes(this.#activeRow) ? this.#activeRow : fallback ?? rows[0], rows);
        if (this.#focused && !this.#focused.isConnected && this.#table.ownerDocument.activeElement === this.#table.ownerDocument.body) {
            const detailToggle = this.#inDetail && fallback === this.#trail[0]
                ? fallback?.querySelector("[data-bzs-grid-tree-detail-toggle]") : null;
            (detailToggle ?? this.#activeRow ?? this.#table.parentElement).focus();
        }

        this.#revealDetail();
    }

    #revealDetail() {
        const opening = this.#openingDetail;
        this.#openingDetail = null;
        if (!opening) return;
        const { toggle, top, left } = opening;
        const doc = toggle.ownerDocument;
        if (doc.activeElement !== toggle || toggle.getAttribute("aria-expanded") !== "true") return;
        const detail = doc.getElementById(toggle.getAttribute("aria-controls"));
        if (!detail || detail.closest("table") !== this.#table) return;

        // Do not undo scrolling or a layout change during a server round trip.
        const rect = toggle.getBoundingClientRect();
        if (Math.abs(rect.top - top) > 1 || Math.abs(rect.left - left) > 1) return;

        // Reveal as much as fits below the toggle in each scroll container.
        // The toggle must stay visible even if the detail is taller than the grid.
        let origin = rect.top;
        let bottom = detail.getBoundingClientRect().bottom;
        const viewport = this.#table.parentElement;
        for (let box = viewport; box; box = box.parentElement) {
            const documentBox = box === doc.scrollingElement;
            if (box.scrollHeight <= box.clientHeight
                || (!documentBox && !/^(auto|scroll)$/.test(getComputedStyle(box).overflowY))) continue;

            const start = documentBox ? 0 : box.getBoundingClientRect().top + box.clientTop;
            const end = start + box.clientHeight;
            const pinned = box === viewport
                && this.#table.closest("[data-bzs-sticky-header]")?.dataset.bzsStickyHeader === "true";
            const inset = pinned ? this.#table.tHead?.getBoundingClientRect().height ?? 0 : 0;
            const amount = Math.min(origin - start - inset, bottom - end);
            if (amount > 0) {
                const before = box.scrollTop;
                box.scrollBy({ top: amount, behavior: "instant" });
                const moved = box.scrollTop - before;
                origin -= moved;
                bottom -= moved;
            }
            bottom = Math.min(bottom, end);
        }
    }

    #key(event) {
        if (event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) {
            return;
        }
        const row = event.target.closest("tr[data-bzs-grid-tree-row]");
        if (!row || row.closest("table") !== this.#table
            || (event.target !== row && !event.target.hasAttribute("data-bzs-grid-tree-toggle"))) {
            return;
        }
        const rows = this.#rows();
        const index = rows.indexOf(row);
        const rtl = getComputedStyle(this.#table).direction === "rtl";
        const expand = rtl ? "ArrowLeft" : "ArrowRight";
        const collapse = rtl ? "ArrowRight" : "ArrowLeft";
        const toggle = row.querySelector(":scope > td [data-bzs-grid-tree-toggle]");
        const expanded = row.getAttribute("aria-expanded");
        let target;
        switch (event.key) {
            case expand:
                if (expanded === "false") {
                    toggle?.click();
                } else if (rows[index + 1]?.dataset.bzsGridTreeParent === row.id) {
                    target = rows[index + 1];
                }
                break;
            case collapse:
                if (expanded === "true") {
                    toggle?.click();
                } else {
                    target = this.#rowWithId(row.dataset.bzsGridTreeParent);
                }
                break;
            case "ArrowDown": target = rows[index + 1]; break;
            case "ArrowUp": target = rows[index - 1]; break;
            case "Home": target = rows[0]; break;
            case "End": target = rows.at(-1); break;
            case "Enter":
            case " ":
                if (!toggle) {
                    return;
                }
                toggle.click();
                break;
            default: return;
        }
        event.preventDefault();
        event.stopPropagation();
        target?.focus();
    }

    dispose() {
        this.#events.abort();
    }
}

class GridKeyboard {
    #table;
    #feedback;
    #events = new AbortController();
    #activeCell;
    #pendingCell;
    #copyVersion = 0;
    #focusedCellLost = false;

    constructor(table) {
        this.#table = table;
        const options = { signal: this.#events.signal };
        table.addEventListener("keydown", event => this.#key(event), options);
        table.addEventListener("focusin", event => {
            if (this.#isCell(event.target)) {
                this.#setActive(event.target);
            } else {
                this.#pendingCell = null;
            }
        }, options);
        table.addEventListener("focusout", event => {
            this.#focusedCellLost = event.target === this.#activeCell && !event.relatedTarget;
            if (event.relatedTarget && !table.contains(event.relatedTarget)) {
                this.#pendingCell = null;
            }
        }, options);
    }

    update(feedback) {
        this.#feedback = feedback;
        if (this.#pendingCell) {
            const { rowIndex, key } = this.#pendingCell;
            const row = this.#table.querySelector(`:scope > tbody > tr[aria-rowindex="${rowIndex}"]`);
            const cell = row?.querySelector(`:scope > td[data-bzs-data-grid-column="${CSS.escape(key)}"]`);
            if (cell) {
                this.#pendingCell = null;
                this.#focus(cell);
                return;
            }
            if (this.#table.parentElement.hasAttribute("data-bzs-window-failed")) {
                this.#pendingCell = null;
            }
        }

        const active = this.#activeCell;
        const fallback = this.#table.querySelector(":scope > thead > tr > th[tabindex]");
        this.#setActive(active?.isConnected ? active : fallback);
        if (this.#focusedCellLost && !active?.isConnected && fallback
            && this.#table.ownerDocument.activeElement === this.#table.ownerDocument.body) {
            fallback.focus({ preventScroll: true });
        }
        this.#focusedCellLost = false;
    }

    dispose() {
        this.#events.abort();
        this.#copyVersion++;
    }

    #isCell(element) {
        return element instanceof HTMLTableCellElement
            && element.hasAttribute("tabindex") && element.closest("table") === this.#table;
    }

    #cells(row) {
        return Array.from(row.cells).filter(cell => this.#isCell(cell));
    }

    #setActive(cell) {
        if (!cell) {
            return;
        }
        const entries = this.#table.querySelectorAll(":scope > :is(thead,tbody) > tr > [tabindex='0']");
        for (const entry of entries) {
            if (entry !== cell) {
                entry.tabIndex = -1;
            }
        }
        cell.tabIndex = 0;
        this.#activeCell = cell;
    }

    #focus(cell) {
        this.#setActive(cell);
        cell.focus({ preventScroll: true });
        cell.scrollIntoView({ block: "nearest", inline: "nearest" });
    }

    #key(event) {
        const cell = event.target;
        if (event.defaultPrevented || !this.#isCell(cell) || event.altKey || event.shiftKey) {
            return;
        }
        if (event.ctrlKey || event.metaKey) {
            const selection = this.#table.ownerDocument.getSelection();
            if (cell.tagName === "TD" && event.key.toLowerCase() === "c" && (!selection || selection.isCollapsed)) {
                event.preventDefault();
                this.#copy(cell);
            }
            return;
        }

        const row = cell.parentElement;
        if (event.key === "F2" || event.key === "Enter") {
            const editor = cell.querySelector("[data-bzs-grid-edit-trigger]");
            if (editor) {
                event.preventDefault();
                event.stopPropagation();
                editor.click();
                return;
            }
        }
        const cells = this.#cells(row);
        const index = cells.indexOf(cell);
        let target;
        switch (event.key) {
            case "ArrowLeft":
            case "ArrowRight": {
                const rtl = getComputedStyle(this.#table).direction === "rtl";
                const step = (event.key === "ArrowRight") !== rtl ? 1 : -1;
                target = cells[index + step];
                break;
            }
            case "Home":
                target = cells[0];
                break;
            case "End":
                target = cells.at(-1);
                break;
            case "ArrowUp":
            case "ArrowDown":
                target = this.#verticalCell(row, cell.dataset.bzsDataGridColumn, event.key === "ArrowDown");
                break;
            default:
                return;
        }

        event.preventDefault();
        event.stopPropagation();
        if (target) {
            this.#focus(target);
        }
    }

    #verticalCell(row, key, down) {
        const rows = Array.from(this.#table.querySelectorAll(":scope > :is(thead,tbody) > tr"))
            .filter(candidate => this.#cells(candidate).length);
        const adjacent = rows[rows.indexOf(row) + (down ? 1 : -1)];
        const viewport = this.#table.parentElement;
        const index = Number(row.getAttribute("aria-rowindex"));
        const logical = index + (down ? 1 : -1);
        if (viewport.hasAttribute("data-bzs-virtualized") && index > 1
            && logical >= 2 && logical <= Number(viewport.dataset.bzsWindowTotal) + 1
            && Number(adjacent?.getAttribute("aria-rowindex")) !== logical) {
            const rowHeight = parseFloat(getComputedStyle(viewport).getPropertyValue("--bzs-grid-row-height"));
            if (rowHeight > 0) {
                this.#pendingCell = { rowIndex: logical, key };
                viewport.scrollTop = virtualHeaderOffset(viewport, this.#table) + (logical - 2) * rowHeight;
            }
            return null;
        }

        return adjacent ? this.#cells(adjacent).find(cell => cell.dataset.bzsDataGridColumn === key) : null;
    }

    async #copy(cell) {
        const feedback = this.#feedback;
        const success = feedback.querySelector("[role=status]");
        const failure = feedback.querySelector("[role=alert]");
        const version = ++this.#copyVersion;
        success.textContent = "";
        failure.textContent = "";
        try {
            const displayedValue = cell.querySelector(":scope > div > [data-bzs-grid-edit-value]") ?? cell;
            await navigator.clipboard.writeText(displayedValue.innerText.trim());
            if (version === this.#copyVersion) {
                success.textContent = feedback.dataset.copySuccess;
            }
        } catch {
            if (version === this.#copyVersion) {
                failure.textContent = feedback.dataset.copyError;
            }
        }
    }
}
export function downloadCsv(csv) {
    const url = URL.createObjectURL(new Blob(["\uFEFF", csv], { type: "text/csv;charset=utf-8" }));
    const link = document.createElement("a");
    link.href = url;
    link.download = "grid.csv";
    document.body.append(link);
    try {
        link.click();
    } finally {
        link.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
}
