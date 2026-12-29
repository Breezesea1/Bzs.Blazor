class BzsHaloElement extends HTMLElement {
    #lifetime;

    static observedAttributes = ["data-halo-motion"];

    connectedCallback() {
        this.#lifetime?.abort();
        this.#lifetime = new AbortController();
        const options = { passive: true, signal: this.#lifetime.signal };
        const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
        const forcedColors = window.matchMedia("(forced-colors: active)");

        this.addEventListener("pointermove", event => {
            if (event.pointerType === "touch" || reducedMotion.matches || forcedColors.matches
                || this.dataset.haloMotion === "off"
                || getComputedStyle(this).getPropertyValue("--bzs-motion-enabled").trim() === "0") {
                return;
            }

            const bounds = this.getBoundingClientRect();
            if (bounds.width === 0 || bounds.height === 0) {
                return;
            }

            this.style.setProperty("--bzs-halo-x", `${100 * (event.clientX - bounds.left) / bounds.width}%`);
            this.style.setProperty("--bzs-halo-y", `${100 * (event.clientY - bounds.top) / bounds.height}%`);
        }, options);
        this.addEventListener("pointerleave", () => this.#reset(), options);
        reducedMotion.addEventListener("change", () => this.#reset(), options);
        forcedColors.addEventListener("change", () => this.#reset(), options);
    }

    attributeChangedCallback() {
        this.#reset();
    }

    disconnectedCallback() {
        this.#lifetime?.abort();
        this.#lifetime = undefined;
        this.#reset();
    }

    #reset() {
        this.style.removeProperty("--bzs-halo-x");
        this.style.removeProperty("--bzs-halo-y");
    }
}

if (!customElements.get("bzs-halo")) {
    customElements.define("bzs-halo", BzsHaloElement);
}
