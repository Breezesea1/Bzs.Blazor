// A document has one pointer and at most one outstanding lighting frame.
// No control subscriptions, timers, animation loop or .NET callbacks.
let running = false;

export function startInteractionLight() {
    if (running) return;
    running = true;

    const controller = new AbortController();
    const options = { capture: true, passive: true, signal: controller.signal };
    const selector = '[data-bzs-light]';
    const lit = new Set();
    const visible = new Set();
    let point = null;
    let pressed = null;
    let frame = 0;

    function clear(element) {
        element.style.removeProperty('--bzs-light-x');
        element.style.removeProperty('--bzs-light-y');
        element.style.removeProperty('--bzs-light-power');
        lit.delete(element);
    }

    function schedule() {
        if (!frame && point) frame = requestAnimationFrame(paint);
    }

    function reset() {
        if (frame) cancelAnimationFrame(frame);
        frame = 0;
        point = pressed = null;
        lit.forEach(clear);
    }

    function paint() {
        frame = 0;
        if (!point) return;
        const next = new Map();
        const candidates = intersection ? visible : document.querySelectorAll(selector);
        // Read geometry in one pass before changing any style.
        for (const control of candidates) {
            if (!control.isConnected || control.matches(':disabled,[aria-disabled="true"],[readonly]')) continue;
            const rect = control.getBoundingClientRect();
            if (!rect.width || !rect.height) continue;
            const x = point.x - rect.left;
            const y = point.y - rect.top;
            const dx = Math.max(-x, x - rect.width, 0);
            const dy = Math.max(-y, y - rect.height, 0);
            if (Math.max(dx, dy) > 512) continue;
            const css = getComputedStyle(control);
            if (css.getPropertyValue('--bzs-glass-enabled').trim() !== '1' ||
                css.getPropertyValue('--bzs-light-enabled').trim() !== '1') continue;
            const radius = parseFloat(css.getPropertyValue('--bzs-glass-radius'));
            if (dx * dx + dy * dy >= radius * radius) continue;
            const power = parseFloat(css.getPropertyValue('--bzs-glass-intensity')) / 100;
            next.set(control, { x, y, power: Math.min(1, power * (control === pressed ? 1.5 : 1)) });
        }
        for (const control of lit) {
            if (!next.has(control)) clear(control);
        }
        for (const [control, light] of next) {
            control.style.setProperty('--bzs-light-x', light.x.toFixed(1) + 'px');
            control.style.setProperty('--bzs-light-y', light.y.toFixed(1) + 'px');
            control.style.setProperty('--bzs-light-power', light.power.toFixed(3));
            lit.add(control);
        }
    }

    function move(event) {
        if (!event.isPrimary || (event.pointerType === 'touch' && event.buttons === 0)) return;
        point = { x: event.clientX, y: event.clientY };
        schedule();
    }

    const intersection = typeof IntersectionObserver === 'function' ? new IntersectionObserver(entries => {
        for (const entry of entries) {
            if (entry.isIntersecting) visible.add(entry.target);
            else visible.delete(entry.target);
        }
        schedule();
    }) : null;

    function register(control, added) {
        if (added) intersection?.observe(control);
        else {
            intersection?.unobserve(control);
            visible.delete(control);
            if (lit.has(control)) clear(control);
            if (pressed === control) pressed = null;
        }
    }

    function track(root, added) {
        if (root.nodeType !== Node.ELEMENT_NODE) return;
        if (root.matches(selector)) register(root, added);
        root.querySelectorAll(selector).forEach(control => register(control, added));
    }

    track(document.documentElement, true);
    const observer = new MutationObserver(records => {
        let changed = false;
        for (const record of records) {
            record.removedNodes.forEach(node => track(node, false));
            record.addedNodes.forEach(node => track(node, true));
            if (record.attributeName === 'data-bzs-light') {
                register(record.target, record.target.isConnected && record.target.matches(selector));
            }
            changed ||= record.type === 'attributes';
        }
        if (changed) schedule();
    });
    observer.observe(document.documentElement, {
        subtree: true, childList: true, attributes: true,
        attributeFilter: ['data-bzs-light', 'disabled', 'readonly', 'aria-disabled', 'data-bzs-quality', 'data-bzs-material']
    });
    document.addEventListener('pointermove', move, options);
    document.addEventListener('pointerdown', event => {
        if (!event.isPrimary || event.button !== 0) return;
        // Native switches, checkboxes and sliders paint their glass on an adjacent track.
        const target = event.target;
        const track = target.matches?.('input[type="checkbox"], input[type="range"]')
            ? target.nextElementSibling
            : null;
        pressed = track?.matches(selector) ? track : target.closest?.(selector);
        move(event);
    }, options);
    document.addEventListener('pointerup', event => {
        if (!event.isPrimary) return;
        pressed = null;
        if (event.pointerType === 'touch') reset();
        else move(event);
    }, options);
    document.addEventListener('pointercancel', reset, options);
    document.addEventListener('pointerout', event => { if (!event.relatedTarget) reset(); }, options);
    document.addEventListener('visibilitychange', reset, options);
    document.addEventListener('scroll', schedule, options);
    window.addEventListener('resize', schedule, options);
    window.addEventListener('blur', reset, { signal: controller.signal });
    window.addEventListener('pagehide', () => {
        reset();
        observer.disconnect();
        intersection?.disconnect();
        visible.clear();
        controller.abort();
        running = false;
        window.addEventListener('pageshow', startInteractionLight, { once: true });
    }, options);
}
