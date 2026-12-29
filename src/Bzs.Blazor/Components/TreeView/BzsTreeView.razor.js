const sessions = new WeakMap();
const roles = { tree: '[role="tree"]', item: '[role="treeitem"]', enabled: '[role="treeitem"]:not([aria-disabled="true"])' };

export function attach(tree) {
    if (!tree?.isConnected || sessions.has(tree)) return;

    const controller = new AbortController();
    const options = { signal: controller.signal };
    let focused;
    tree.addEventListener('focusin', event => {
        if (event.target.matches(roles.item)) focused = event.target;
    }, options);
    tree.addEventListener('focusout', event => {
        if (event.relatedTarget && !tree.contains(event.relatedTarget)) focused = null;
    }, options);
    tree.addEventListener('click', event => {
        const row = event.target.closest('[data-bzs-tree-row]');
        if (row?.parentElement.matches(roles.enabled)) row.parentElement.focus({ preventScroll: true });
    }, options);
    tree.addEventListener('keydown', event => navigate(tree, event), options);

    const observer = new MutationObserver(() => {
        if (!focused || (tree.contains(focused) && focused.matches(roles.enabled))) return;
        focused = null;
        if (tree.isConnected && document.activeElement === document.body) {
            tree.querySelector(`${roles.enabled}[tabindex="0"]`)?.focus();
        }
    });
    observer.observe(tree, { childList: true, subtree: true, attributes: true, attributeFilter: ['aria-disabled'] });
    sessions.set(tree, { controller, observer });
}

function navigate(tree, event) {
    if (event.defaultPrevented || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
    const current = event.target;
    if (!current.matches(roles.enabled) || current.closest(roles.tree) !== tree) return;
    const items = Array.from(tree.querySelectorAll(roles.enabled));
    const index = items.indexOf(current);
    const openKey = getComputedStyle(tree).direction === 'rtl' ? 'ArrowLeft' : 'ArrowRight';
    const closeKey = openKey === 'ArrowLeft' ? 'ArrowRight' : 'ArrowLeft';
    const expanded = current.getAttribute('aria-expanded');
    let target;
    let activate = false;

    switch (event.key) {
        case 'ArrowDown': target = items[index + 1]; break;
        case 'ArrowUp': target = items[index - 1]; break;
        case 'Home': target = items[0]; break;
        case 'End': target = items.at(-1); break;
        case openKey:
            activate = expanded === 'false';
            if (expanded === 'true') target = current.querySelector(`:scope > [role="group"] > ${roles.enabled}`);
            break;
        case closeKey:
            activate = expanded === 'true';
            if (!activate) target = current.parentElement.closest(roles.enabled);
            break;
        case 'Enter':
        case ' ': activate = true; break;
        default: return;
    }

    event.preventDefault();
    if (activate && !event.repeat) current.click();
    else target?.focus();
}

export function detach(tree) {
    const session = sessions.get(tree);
    if (!session) return;
    session.controller.abort();
    session.observer.disconnect();
    sessions.delete(tree);
}
