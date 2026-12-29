const observers = new WeakMap();

export function observeLayout(root, callback) {
    const wide = window.matchMedia("(min-width: 60em)");
    const change = async event => {
        try {
            await callback.invokeMethodAsync("UpdateLayoutAsync", event.matches);
        } catch (error) {
            if (root.isConnected && observers.has(root)) {
                throw error;
            }
        }
    };
    wide.addEventListener("change", change);
    observers.set(root, () => wide.removeEventListener("change", change));
    return wide.matches;
}

export function unobserveLayout(root) {
    observers.get(root)?.();
    observers.delete(root);
}
