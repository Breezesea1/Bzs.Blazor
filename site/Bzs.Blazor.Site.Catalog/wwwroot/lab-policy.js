// The static host has no server middleware. Establish a fresh style policy
// for this document before starting WebAssembly or loading any styles.
(() => {
    const bytes = crypto.getRandomValues(new Uint8Array(24));
    const nonce = btoa(String.fromCharCode(...bytes));
    const marker = document.createElement("meta");
    marker.name = "bzs-lab-style";
    marker.nonce = nonce;
    const policy = document.createElement("meta");
    policy.httpEquiv = "Content-Security-Policy";
    policy.content = "style-src 'self' 'nonce-" + nonce + "'";
    document.head.append(policy, marker);
})();
