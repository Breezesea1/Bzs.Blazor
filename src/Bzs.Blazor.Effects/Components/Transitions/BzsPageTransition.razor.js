const fade = [{ opacity: .85 }, { opacity: 0 }];
const treatments = {
    Fade: fade,
    Ripple: [
        { clipPath: "circle(0%)", opacity: .88 },
        { clipPath: "circle(54%)", opacity: .68 },
        { clipPath: "circle(100%)", opacity: 0 }
    ],
    Distortion: [
        { clipPath: "polygon(0 0, 38% 0, 0 100%, 0 100%)", backdropFilter: "blur(13px) saturate(1.8)" },
        { clipPath: "polygon(36% 0, 80% 0, 51% 100%, 10% 100%)", backdropFilter: "blur(9px) saturate(1.5)" },
        { clipPath: "polygon(100% 0, 100% 0, 100% 100%, 74% 100%)", backdropFilter: "blur(0px) saturate(1)" }
    ],
    Pixelation: [
        { backgroundSize: "20% 38%", opacity: .92 },
        { backgroundSize: "12% 22%", opacity: .67 },
        { backgroundSize: "6% 12%", opacity: .35 },
        { backgroundSize: "2% 4%", opacity: 0 }
    ],
    Shape: [
        { clipPath: "polygon(50% -70%, 170% 50%, 50% 170%, -70% 50%)", opacity: .81 },
        { clipPath: "polygon(50% 50%, 50% 50%, 50% 50%, 50% 50%)", opacity: 0 }
    ]
};

class PageTransition extends HTMLElement {
    #lifetime;
    #observer;
    #decoration;
    #motion;
    #forcedColors;
    #destination;
    #animation;
    #activated = false;

    connectedCallback() {
        if (this.#activated) this.activate();
    }

    activate() {
        if (this.#lifetime || !this.isConnected) return;
        this.#decoration = this.querySelector(":scope > .bzs-page-transition-decoration");
        if (!this.#decoration) return;

        this.#lifetime = new AbortController();
        const options = { signal: this.#lifetime.signal };
        this.#motion = matchMedia("(prefers-reduced-motion: reduce)");
        this.#forcedColors = matchMedia("(forced-colors: active)");
        this.#motion.addEventListener("change", this.#update, options);
        this.#forcedColors.addEventListener("change", this.#update, options);
        this.#observer = new MutationObserver(this.#update);
        this.#observer.observe(this, {
            attributes: true, attributeFilter: ["data-destination", "data-motion"]
        });
        const enter = this.#activated
            ? this.#destination !== this.dataset.destination : this.dataset.enter === "yes";
        this.#destination = this.dataset.destination;
        this.#activated = true;
        if (enter) this.#enter();
    }

    disconnectedCallback() {
        this.#lifetime?.abort();
        this.#lifetime = undefined;
        this.#observer?.disconnect();
        this.#cancel();
    }

    #allowed() {
        return this.dataset.motion === "on" && !this.#motion.matches && !this.#forcedColors.matches
            && getComputedStyle(this).getPropertyValue("--bzs-motion-enabled").trim() !== "0";
    }

    #update = () => {
        if (!this.isConnected) return;
        if (this.#destination !== this.dataset.destination) {
            this.#destination = this.dataset.destination;
            this.#enter();
        } else if (!this.#allowed()) {
            this.#cancel();
        }
    };

    #enter() {
        this.#cancel();
        if (this.dataset.focus) {
            try {
                this.querySelector(this.dataset.focus)?.focus({ preventScroll: true });
            } catch (error) {
                if (error.name !== "SyntaxError") throw error;
            }
        }
        const decoration = this.#decoration;
        const duration = Number(this.dataset.duration);
        if (!this.#allowed() || !duration || !decoration.animate) return;

        let kind = Object.hasOwn(treatments, this.dataset.kind) ? this.dataset.kind : "Fade";
        if ((kind === "Ripple" || kind === "Shape") && !CSS.supports("clip-path", treatments[kind][0].clipPath)
            || kind === "Distortion" && (!CSS.supports("backdrop-filter", "blur(1px)")
                || !CSS.supports("clip-path", treatments.Distortion[0].clipPath))) {
            kind = "Fade";
        }

        decoration.dataset.kind = kind;
        decoration.hidden = false;
        try {
            const animation = decoration.animate(treatments[kind], {
                duration, easing: kind === "Pixelation" ? "steps(6, end)" : "ease-out"
            });
            this.#animation = animation;
            animation.onfinish = () => {
                if (this.#animation === animation) this.#cancel();
            };
        } catch {
            this.#cancel();
        }
    }

    #cancel() {
        if (this.#animation) {
            this.#animation.onfinish = null;
            this.#animation.cancel();
            this.#animation = undefined;
        }
        if (this.#decoration) this.#decoration.hidden = true;
    }
}

export function activate(element) {
    if (!customElements.get("bzs-page-transition")) {
        customElements.define("bzs-page-transition", PageTransition);
    }
    element?.activate();
}
