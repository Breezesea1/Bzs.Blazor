export function readStyleNonce() {
    return document.querySelector('meta[name="bzs-lab-style"]')?.nonce || null;
}
