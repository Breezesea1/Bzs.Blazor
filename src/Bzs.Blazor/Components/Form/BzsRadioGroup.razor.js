const instances = new WeakMap();
const selectedInput = 'input[data-bzs-selected]';

export function attach(group) {
    if (!group?.isConnected || instances.has(group)) {
        return;
    }

    const controller = new AbortController();
    const options = new Set();
    const resize = new ResizeObserver(positionIndicator);
    const mutations = new MutationObserver(refresh);
    instances.set(group, () => {
        controller.abort();
        resize.disconnect();
        mutations.disconnect();
    });

    // Label activation should return focus to its radio in every browser.
    group.addEventListener('click', event => {
        if (event.target.matches('input[type="radio"]:enabled')) {
            event.target.focus({ preventScroll: true });
        }
    }, { signal: controller.signal });

    // A native radio change may uncheck its sibling before the application decides.
    // Keep the accepted property state while Blazor sends the proposed option.
    group.addEventListener('change', event => {
        const accepted = group.querySelector(selectedInput);
        if (event.target !== accepted && event.target.matches('input[type="radio"]')) {
            event.target.checked = false;
            if (accepted) {
                accepted.checked = true;
            }
        }
    }, { signal: controller.signal });

    resize.observe(group);
    mutations.observe(group, {
        childList: true,
        subtree: true,
        attributes: true,
        attributeFilter: ['data-bzs-selected', 'disabled', 'dir'],
    });
    refresh();

    function refresh() {
        const indicator = group.querySelector('[data-bzs-radio-indicator]');
        const currentOptions = new Set(indicator ? group.querySelectorAll(':scope > label') : []);
        for (const option of options) {
            if (!currentOptions.has(option)) {
                resize.unobserve(option);
                options.delete(option);
            }
        }
        for (const option of currentOptions) {
            if (!options.has(option)) {
                resize.observe(option);
                options.add(option);
            }
        }
        positionIndicator();
    }

    function positionIndicator() {
        if (!group.isConnected) {
            detach(group);
            return;
        }

        const indicator = group.querySelector('[data-bzs-radio-indicator]');
        if (!indicator) {
            return;
        }

        const accepted = group.querySelector(selectedInput);
        if (!accepted) {
            indicator.removeAttribute('data-bzs-positioned');
            return;
        }

        const option = accepted.closest('label');
        const isRtl = getComputedStyle(group).direction === 'rtl';
        const inlineStart = isRtl ? group.clientWidth - option.offsetLeft - option.offsetWidth : option.offsetLeft;
        indicator.style.insetInlineStart = `${inlineStart}px`;
        indicator.style.insetBlockStart = `${option.offsetTop}px`;
        indicator.style.inlineSize = `${option.offsetWidth}px`;
        indicator.style.blockSize = `${option.offsetHeight}px`;
        indicator.toggleAttribute('data-bzs-positioned', true);
        indicator.toggleAttribute('data-bzs-option-disabled', accepted.disabled);
    }
}

export function detach(group) {
    instances.get(group)?.();
    instances.delete(group);
}
