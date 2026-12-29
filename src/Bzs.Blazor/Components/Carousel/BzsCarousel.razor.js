const sessions = new WeakMap();
const interactive = 'button, a[href], input, select, textarea, [tabindex], [contenteditable], [role="button"]';

export function attach(root) {
    if (!root?.isConnected || sessions.has(root)) return;

    const viewport = root.querySelector(':scope > [data-bzs-carousel-viewport]');
    const controls = root.querySelector(':scope > [data-bzs-carousel-controls]');
    const controller = new AbortController();
    const options = { signal: controller.signal };
    const browse = () => root.dataset.bzsCarousel === 'true';
    const rtl = () => getComputedStyle(root).direction === 'rtl';
    const go = direction => controls.querySelector(`[data-bzs-carousel-go="${direction}"]`).click();
    let gesture;
    let ignoreClickUntil = 0;
    let focused;

    root.addEventListener('keydown', event => {
        if (!browse() || event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
        if (event.target !== root && event.target.parentElement !== controls) return;
        let direction;
        switch (event.key) {
            case 'ArrowRight': direction = rtl() ? 'previous' : 'next'; break;
            case 'ArrowLeft': direction = rtl() ? 'next' : 'previous'; break;
            case 'Home': direction = 'first'; break;
            case 'End': direction = 'last'; break;
            default: return;
        }
        event.preventDefault();
        go(direction);
    }, options);

    viewport.addEventListener('pointerdown', event => {
        ignoreClickUntil = 0;
        const invoker = event.target.closest(interactive);
        if (!browse() || !event.isPrimary || event.pointerType !== 'touch' || (invoker && viewport.contains(invoker))) return;
        gesture = { pointer: event.pointerId, x: event.clientX, y: event.clientY };
    }, options);
    viewport.addEventListener('pointerup', event => {
        if (gesture?.pointer !== event.pointerId) return;
        const horizontal = event.clientX - gesture.x;
        const vertical = event.clientY - gesture.y;
        gesture = null;
        if (!browse() || Math.abs(horizontal) < 40 || Math.abs(horizontal) <= Math.abs(vertical) * 1.2) return;

        ignoreClickUntil = performance.now() + 450;
        go((horizontal < 0) !== rtl() ? 'next' : 'previous');
    }, options);
    viewport.addEventListener('pointercancel', event => { if (gesture?.pointer === event.pointerId) gesture = null; }, options);
    viewport.addEventListener('click', event => {
        if (performance.now() >= ignoreClickUntil || event.detail === 0) return;
        event.preventDefault();
        event.stopPropagation();
        ignoreClickUntil = 0;
    }, { ...options, capture: true });

    viewport.addEventListener('focusin', event => { focused = event.target; }, options);
    viewport.addEventListener('focusout', event => {
        if (event.relatedTarget && !viewport.contains(event.relatedTarget)) focused = null;
    }, options);
    const observer = new MutationObserver(() => {
        if (!focused || viewport.contains(focused)) return;
        focused = null;
        if (root.isConnected && document.activeElement === document.body) root.focus({ preventScroll: true });
    });
    observer.observe(viewport, { childList: true, subtree: true });

    sessions.set(root, { controller, observer });
}

export function detach(root) {
    const session = sessions.get(root);
    if (!session) return;
    session.controller.abort();
    session.observer.disconnect();
    sessions.delete(root);
}
