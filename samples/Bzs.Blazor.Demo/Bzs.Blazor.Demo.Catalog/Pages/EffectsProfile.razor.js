const minimumWindowMs = 1500;
const sampleDeadlineMs = 3200;

class EffectsProfile extends HTMLElement {
    #lifetime;
    #visibility;
    #observer;
    #motion;
    #forcedColors;
    #canvas;
    #status;
    #surface;
    #visible = false;
    #revision;
    #state;
    #deadline;
    #started;
    #frames = 0;
    #width;
    #height;
    #waitForLateFrame = false;

    connectedCallback() {
        queueMicrotask(() => {
            if (!this.isConnected || this.#lifetime) return;
            this.#canvas = document.getElementById("effects-lab-canvas");
            this.#surface = this.#canvas?.parentElement;
            this.#status = this.querySelector("[role=status]");
            if (!this.#surface || !this.#status) return;

            this.#lifetime = new AbortController();
            const options = { signal: this.#lifetime.signal };
            this.#motion = matchMedia("(prefers-reduced-motion: reduce)");
            this.#forcedColors = matchMedia("(forced-colors: active)");
            this.#motion.addEventListener("change", this.#update, options);
            this.#forcedColors.addEventListener("change", this.#update, options);
            document.addEventListener("visibilitychange", this.#update, options);
            this.#canvas.addEventListener("bzs-optical-frame", this.#frame, options);

            this.#visibility = new IntersectionObserver(([entry]) => {
                this.#visible = entry.isIntersecting;
                this.#update();
            });
            this.#visibility.observe(this.#surface);

            this.#observer = new MutationObserver(this.#update);
            this.#observer.observe(this, { attributes: true });
            this.#observer.observe(this.#surface, { childList: true });
            const graphicsStatus = this.#surface.querySelector(":scope > [role=status]");
            if (graphicsStatus) {
                this.#observer.observe(graphicsStatus, { childList: true, characterData: true, subtree: true });
            }
        });
    }

    disconnectedCallback() {
        if (!this.#lifetime) return;
        this.#lifetime.abort();
        this.#lifetime = undefined;
        this.#visibility.disconnect();
        this.#observer.disconnect();
        this.#cancel();
        this.#state = undefined;
        this.#visible = false;
    }

    #update = () => {
        if (!this.isConnected) return;
        const revisionChanged = this.#revision !== this.dataset.revision;
        this.#revision = this.dataset.revision;

        if (this.dataset.running !== "yes") {
            this.#settle("idle");
        } else if (this.dataset.motion === "off" || this.#motion.matches || this.#forcedColors.matches
            || document.hidden || !this.#visible) {
            this.#settle("paused");
        } else if ([...this.#surface.querySelectorAll(":scope > [role=status]")].some(node => node.textContent.trim())) {
            this.#settle("unsupported");
        } else if (revisionChanged || !["collecting", "measured", "inconclusive"].includes(this.#state)) {
            this.#collect();
        }
    };

    #settle(state, text = this.dataset[state]) {
        if (state !== this.#state) this.#cancel();
        this.#state = state;
        if (this.#status.textContent !== text) this.#status.textContent = text;
    }

    #collect() {
        this.#cancel();
        this.#settle("collecting");
        this.#deadline = setTimeout(() => {
            const noDraws = this.#frames === 0;
            this.#settle("inconclusive");
            this.#waitForLateFrame = noDraws;
        }, sampleDeadlineMs);
    }

    #cancel() {
        clearTimeout(this.#deadline);
        this.#started = undefined;
        this.#frames = 0;
        this.#waitForLateFrame = false;
    }

    #frame = event => {
        const { width, height } = this.#canvas;
        const sampling = this.#state === "collecting" || this.#state === "measured";
        if ((this.#state === "inconclusive" && this.#waitForLateFrame)
            || (sampling && (this.#width !== width || this.#height !== height))) {
            this.#width = width;
            this.#height = height;
            this.#collect();
        }
        if (this.#state !== "collecting") return;

        this.#started ??= event.timeStamp;
        const elapsed = event.timeStamp - this.#started;
        const intervals = this.#frames++;
        if (elapsed < minimumWindowMs || intervals < 4) return;

        const precise = new Intl.NumberFormat(this.dataset.locale, { maximumFractionDigits: 1, minimumFractionDigits: 1 });
        const integer = new Intl.NumberFormat(this.dataset.locale, { maximumFractionDigits: 0 });
        const rate = intervals * 1000 / elapsed;
        const interval = elapsed / intervals;
        const pixels = `${integer.format(this.#canvas.width)} × ${integer.format(this.#canvas.height)} px`;
        this.#settle("measured",
            `${precise.format(rate)} ${this.dataset.fps} · ${precise.format(interval)} ${this.dataset.frameTime} · `
            + `${integer.format(elapsed)} ${this.dataset.elapsed} · ${pixels}`);
    };
}

if (!customElements.get("bzs-effects-profile")) {
    customElements.define("bzs-effects-profile", EffectsProfile);
}
