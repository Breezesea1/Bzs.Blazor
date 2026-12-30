import { copyText } from "../Pages/LandingPage.razor.js";

const connections = new WeakMap();

export function connect(root) {
    disconnect(root);

    const button = root.querySelector("[data-copy-trigger]");
    const code = root.querySelector("pre > code");
    const status = root.querySelector("[data-copy-status]");
    const abort = new AbortController();
    let copying = false;

    button.addEventListener("click", async () => {
        if (copying) {
            return;
        }

        copying = true;
        const snippet = code.textContent;
        status.textContent = "";

        // Call the Clipboard API while the original click still has user activation.
        const copied = await copyText(snippet);
        copying = false;

        if (!abort.signal.aborted && code.textContent === snippet) {
            status.textContent = copied ? root.dataset.copySuccess : root.dataset.copyFailure;
        }
    }, { signal: abort.signal });

    const codeObserver = new MutationObserver(() => { status.textContent = ""; });
    codeObserver.observe(code, { characterData: true, childList: true, subtree: true });
    connections.set(root, { abort, codeObserver });
}

export function disconnect(root) {
    const connection = connections.get(root);
    if (connection) {
        connection.abort.abort();
        connection.codeObserver.disconnect();
        connections.delete(root);
    }
}
