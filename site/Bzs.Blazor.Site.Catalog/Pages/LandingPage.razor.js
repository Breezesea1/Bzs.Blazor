// The listener is owned by the range itself. The scene already observes
// layout changes and coalesces its draws. No round trip per pointer sample.
export function attachLens(input) {
    if (!input?.isConnected) return;
    const move = () => input.parentElement.style.setProperty('--lens-position', input.valueAsNumber / 100);
    input.addEventListener('input', move);
    move();
}

export async function copyText(text) {
    try {
        if (navigator.clipboard && window.isSecureContext) {
            await navigator.clipboard.writeText(text);
            return true;
        }
    } catch {
    }

    try {
        const area = document.createElement('textarea');
        area.value = text;
        area.setAttribute('readonly', '');
        area.style.position = 'fixed';
        area.style.insetInlineStart = '-9999px';
        document.body.appendChild(area);
        area.select();
        const copied = document.execCommand('copy');
        area.remove();
        return copied;
    } catch {
        return false;
    }
}
