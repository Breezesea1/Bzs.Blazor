const windowMs = 1500;
const deadlineMs = 3200;
const fluidIdleMs = 750;

class GraphicsComparison extends HTMLElement {
    #lifetime;
    #observer;
    #intersection;
    #canvasLifetime;
    #canvas;
    #status;
    #intersectionTarget;
    #visible = false;
    #motion;
    #forcedColors;
    #revision;
    #state;
    #deadline;
    #start;
    #width;
    #height;
    #frames = 0;
    #lastFluidDraw;

    connectedCallback() {
        queueMicrotask(() => {
            if (!this.isConnected || this.#lifetime) return;
            this.#status = this.querySelector("[data-comparison-reading]");
            this.#lifetime = new AbortController();
            const options = { signal: this.#lifetime.signal };
            this.#motion = matchMedia("(prefers-reduced-motion: reduce)");
            this.#forcedColors = matchMedia("(forced-colors: active)");
            this.#motion.addEventListener("change", this.#update, options);
            this.#forcedColors.addEventListener("change", this.#update, options);
            document.addEventListener("visibilitychange", this.#update, options);
            this.#intersection = new IntersectionObserver(([entry]) => {
                if (entry.target !== this.#intersectionTarget) return;
                this.#visible = entry.isIntersecting;
                this.#update();
            });
            this.#observer = new MutationObserver(records => {
                if (records.every(record => this.#status.contains(record.target)
                    || (record.attributeName === "data-graphics-ready"
                        && record.oldValue === record.target.getAttribute("data-graphics-ready")))) return;
                this.#update();
            });
            this.#observer.observe(this, {
                childList: true, characterData: true, subtree: true, attributes: true, attributeOldValue: true,
                attributeFilter: ["data-revision", "data-running", "data-paused", "data-graphics-ready", "data-bzs-motion"]
            });
            this.#update();
        });
    }

    disconnectedCallback() {
        this.#lifetime?.abort();
        this.#lifetime = undefined;
        this.#canvasLifetime?.abort();
        this.#observer?.disconnect();
        this.#intersection?.disconnect();
        this.#cancel();
        this.#canvas = this.#intersectionTarget = this.#revision = this.#state = undefined;
        this.#visible = false;
    }

    #trackCanvas(canvas) {
        if (canvas === this.#canvas) return false;

        this.#canvasLifetime?.abort();
        this.#canvas = canvas;
        if (canvas) {
            this.#canvasLifetime = new AbortController();
            const options = { signal: this.#canvasLifetime.signal };
            canvas.addEventListener("bzs-optical-frame", this.#frame, options);
        }
        return true;
    }

    #update = () => {
        if (!this.isConnected || !this.#lifetime) return;
        const target = this.querySelector("[data-comparison-target]");
        if (target !== this.#intersectionTarget) {
            this.#intersection.disconnect();
            this.#intersectionTarget = target;
            this.#visible = false;
            if (target) this.#intersection.observe(target);
        }

        const canvasChanged = this.#trackCanvas(target?.querySelector("canvas"));
        const revisionChanged = this.#revision !== this.dataset.revision;
        this.#revision = this.dataset.revision;
        const surface = this.#canvas?.parentElement;
        const failure = surface && [...surface.children].some(child =>
            child.getAttribute("role") === "status" && child.textContent.trim());

        if (this.dataset.paused === "yes") {
            this.#show("unsupported");
        } else if (this.dataset.running !== "yes") {
            this.#show("idle");
        } else if (this.#motion.matches || this.#forcedColors.matches || document.hidden || (target && !this.#visible)
            || target?.closest('[data-bzs-motion="off"]')) {
            this.#show("motionOff");
        } else if (!surface || failure) {
            this.#show("unsupported");
        } else if (canvasChanged || revisionChanged || !["collecting", "measured", "inconclusive", "fluidIdle"].includes(this.#state)) {
            this.#collect();
        }
    };

    #show(state, text = this.dataset[state]) {
        this.#state = state;
        if (state !== "collecting") this.#cancel();
        if (this.#status.textContent !== text) this.#status.textContent = text;
    }

    #collect() {
        this.#cancel();
        this.#lastFluidDraw = undefined;
        this.#show("collecting");
        this.#deadline = setTimeout(() => {
            if (this.dataset.fluid !== "yes") {
                this.#show("inconclusive");
            } else if (this.#fluidTimeRemaining() <= 0) {
                this.#show("fluidIdle");
            } else {
                this.#show("inconclusive");
                this.#checkFluidIdle();
            }
        }, deadlineMs);
    }

    #cancel() {
        clearTimeout(this.#deadline);
        this.#start = undefined;
        this.#frames = 0;
    }

    #fluidTimeRemaining() {
        return this.#lastFluidDraw === undefined ? 0 : fluidIdleMs - (performance.now() - this.#lastFluidDraw);
    }

    #checkFluidIdle = () => {
        const remaining = this.#fluidTimeRemaining();
        if (remaining > 0) {
            this.#deadline = setTimeout(this.#checkFluidIdle, remaining);
        } else {
            this.#show("fluidIdle");
        }
    };

    #frame = event => {
        const fluid = this.dataset.fluid === "yes";
        const sampling = this.#state === "collecting" || this.#state === "measured";
        const afterIdle = fluid && this.#lastFluidDraw !== undefined
            && event.timeStamp - this.#lastFluidDraw >= fluidIdleMs;
        const { width, height } = this.#canvas;
        const resized = this.#width !== width || this.#height !== height;
        this.#width = width;
        this.#height = height;
        if (this.#state === "fluidIdle" || this.#state === "inconclusive" || (sampling && (resized || afterIdle))) {
            this.#collect();
        }
        if (fluid && (sampling || this.#state === "collecting")) this.#lastFluidDraw = event.timeStamp;
        if (this.#state !== "collecting") return;

        this.#start ??= event.timeStamp;
        const elapsed = event.timeStamp - this.#start;
        const intervals = this.#frames++;
        if (elapsed < windowMs || intervals < 4) return;

        const number = new Intl.NumberFormat(this.dataset.locale, { maximumFractionDigits: 1, minimumFractionDigits: 1 });
        const integer = new Intl.NumberFormat(this.dataset.locale);
        this.#show("measured", `${number.format(intervals * 1000 / elapsed)} ${this.dataset.fps} · `
            + `${number.format(elapsed / intervals)} ${this.dataset.interval} · `
            + `${integer.format(intervals + 1)} ${this.dataset.draws} / ${integer.format(Math.round(elapsed))} ${this.dataset.ms} · `
            + `${integer.format(width)} × ${integer.format(height)} px`);
        if (fluid) this.#checkFluidIdle();
    };
}

if (!customElements.get("bzs-graphics-comparison")) {
    customElements.define("bzs-graphics-comparison", GraphicsComparison);
}
