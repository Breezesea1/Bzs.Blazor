class DockAttraction extends HTMLElement {
    static observedAttributes = ["data-targets"];

    #lifetime;
    #button;
    #point;
    #frame = 0;
    #reduced = matchMedia("(prefers-reduced-motion: reduce)");
    #forced = matchMedia("(forced-colors: active)");

    connectedCallback() {
        this.#lifetime = new AbortController();
        const options = { signal: this.#lifetime.signal, passive: true };
        const root = this.parentElement;
        root.addEventListener("pointermove", event => this.#move(event), options);
        for (const type of ["pointerleave", "pointercancel", "focusin"]) {
            root.addEventListener(type, () => this.#reset(), options);
        }
        this.#reduced.addEventListener("change", () => this.#reset(), options);
        this.#forced.addEventListener("change", () => this.#reset(), options);
    }

    attributeChangedCallback() {
        this.#reset();
    }

    disconnectedCallback() {
        this.#lifetime?.abort();
        this.#reset();
    }

    #move(event) {
        if (event.pointerType === "touch" || !event.isPrimary || this.#reduced.matches || this.#forced.matches) {
            return;
        }

        const dock = this.previousElementSibling;
        const button = event.target.closest("button:enabled");
        const index = button?.parentElement === dock ? Array.prototype.indexOf.call(dock.children, button) : -1;
        if (index < 0 || !this.dataset.targets.split(",").includes(String(index))) {
            this.#reset();
            return;
        }

        if (button !== this.#button) {
            this.#reset();
            this.#button = button;
        }
        this.#point = { x: event.clientX, y: event.clientY };
        if (!this.#frame) {
            this.#frame = requestAnimationFrame(() => this.#paint());
        }
    }

    #paint() {
        this.#frame = 0;
        const button = this.#button;
        if (!button?.isConnected || button.disabled
            || getComputedStyle(button).getPropertyValue("--bzs-motion-enabled").trim() === "0") {
            this.#reset();
            return;
        }

        const bounds = button.getBoundingClientRect();
        const offsetX = (this.#point.x - bounds.left) / bounds.width - .5;
        const offsetY = (this.#point.y - bounds.top) / bounds.height - .5;
        button.style.setProperty("--bzs-dock-attract-x", `${offsetX * 10}px`);
        button.style.setProperty("--bzs-dock-attract-y", `${offsetY * 10}px`);
        button.setAttribute("data-bzs-dock-attracting", "");
    }

    #reset() {
        if (this.#frame) {
            cancelAnimationFrame(this.#frame);
            this.#frame = 0;
        }
        if (this.#button) {
            this.#button.removeAttribute("data-bzs-dock-attracting");
            this.#button.style.removeProperty("--bzs-dock-attract-x");
            this.#button.style.removeProperty("--bzs-dock-attract-y");
            this.#button = undefined;
        }
    }
}

if (!customElements.get("bzs-dock-attraction")) {
    customElements.define("bzs-dock-attraction", DockAttraction);
}
