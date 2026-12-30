// Leave the current interop dispatch before unloading its server connection.
export function reload(url) {
    const target = new URL(url, document.baseURI);
    if (target.origin !== location.origin) throw new Error('The language target must be local.');
    setTimeout(() => location.assign(target.href), 0);
}
