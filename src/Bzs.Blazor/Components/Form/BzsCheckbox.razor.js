const revision = 'data-bzs-choice-revision';
const pending = new WeakMap();

// Blazor may omit a checked-property update when it already received that
// value from the browser. An older render can still change the native input
// before the newer acknowledgement arrives. Track just the affected controls.
function trackChange(event) {
    const input = event.target;
    if (!(input instanceof HTMLInputElement) || !input.hasAttribute(revision)) return;

    let edit = pending.get(input);
    if (!edit) {
        edit = { revision: Number(input.getAttribute(revision)) };
        pending.set(input, edit);
        const observer = new MutationObserver(() => {
            if (Number(input.getAttribute(revision)) < edit.revision) {
                input.checked = edit.checked;
                return;
            }

            observer.disconnect();
            pending.delete(input);
            const accepted = input.getAttribute('data-bzs-checked') ?? input.getAttribute('aria-checked');
            input.checked = accepted === 'true';
        });
        observer.observe(input, { attributes: true, attributeFilter: [revision] });
    }

    edit.revision++;
    edit.checked = input.checked;
}

export function startChoiceTracking() {
    document.addEventListener('change', trackChange, true);
}
