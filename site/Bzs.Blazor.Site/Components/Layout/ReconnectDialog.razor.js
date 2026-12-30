const dialog = document.getElementById('components-reconnect-modal');
const retry = dialog.querySelector('[data-retry]');
const resume = dialog.querySelector('[data-resume]');

function show(state) {
    if (state === 'hide') {
        dialog.close();
        return;
    }

    const paused = state === 'paused' || state === 'resume-failed';
    const message = state === 'resume-failed' ? 'failed'
        : ['failed', 'paused', 'rejected'].includes(state) ? state : 'connecting';
    for (const text of dialog.querySelectorAll('[data-state]')) {
        text.hidden = text.dataset.state !== message;
    }
    retry.hidden = state !== 'failed';
    resume.hidden = !paused;
    if (!dialog.open) dialog.showModal();
}

async function reconnect(resumeOnly) {
    show('connecting');
    try {
        if (!resumeOnly && await Blazor.reconnect()) {
            dialog.close();
            return;
        }
        show(await Blazor.resumeCircuit() ? 'hide' : 'rejected');
    } catch {
        show(resumeOnly ? 'resume-failed' : 'failed');
    }
}

dialog.addEventListener('components-reconnect-state-changed', event => show(event.detail.state));
dialog.addEventListener('cancel', event => event.preventDefault());
retry.addEventListener('click', () => reconnect(false));
resume.addEventListener('click', () => reconnect(true));
dialog.querySelector('[data-reload]').addEventListener('click', () => location.reload());
