export function focusChoice(panel) {
    // The user can move focus before the opening interop round trip finishes.
    if (!panel?.isConnected) return;
    const current = panel.ownerDocument.activeElement;
    const trigger = panel.parentElement?.querySelector(':scope > [data-bzs-anchor]');
    if (current && current !== panel.ownerDocument.body && current !== trigger) return;
    const choice = panel.querySelector('[role="treeitem"][tabindex="0"]:not([aria-disabled="true"])')
        ?? panel.querySelector('button:not(:disabled)');
    if (!choice) return;
    choice.focus({ preventScroll: true });
    // A treeitem includes any expanded descendants. Scroll only its own label row into view.
    const row = choice.querySelector(':scope > [data-bzs-tree-row]') ?? choice;
    row.scrollIntoView({ block: 'nearest', inline: 'nearest' });
}
