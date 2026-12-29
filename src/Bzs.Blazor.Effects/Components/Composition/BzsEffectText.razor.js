class BzsEffectTextElement extends HTMLElement {
    #animations = [];
    #lifetime;
    #observer;
    #previous = "";
    #signature;
    #source;
    #stylesheet;
    #stylesheetLoaded = () => this.#render();
    #visual;
    #reduced = matchMedia("(prefers-reduced-motion: reduce)");
    #forced = matchMedia("(forced-colors: active)");

    activate() {
        if (!this.isConnected || this.#lifetime || !this.animate) {
            return;
        }

        this.#source = this.querySelector(":scope > .bzs-effect-text-source");
        this.#visual = this.querySelector(":scope > .bzs-effect-text-visual");
        this.#lifetime = new AbortController();
        const options = { signal: this.#lifetime.signal };
        this.#reduced.addEventListener("change", () => this.#clear(), options);
        this.#forced.addEventListener("change", () => this.#clear(), options);
        this.#observer = new MutationObserver(() => this.#render());
        this.#observer.observe(this, { attributeFilter: ["data-treatment", "data-duration", "data-motion"] });
        this.#observer.observe(this.#source, { childList: true, characterData: true, subtree: true });
        this.#render();
    }

    disconnectedCallback() {
        this.#observer?.disconnect();
        this.#lifetime?.abort();
        this.#lifetime = undefined;
        this.#watchStylesheet();
        this.#clear();
    }

    #render() {
        const { treatment, duration } = this.dataset;
        const text = this.#source.textContent;
        const previous = this.#previous;
        const signature = JSON.stringify([treatment, duration, text]);
        const changed = this.#signature !== signature;
        const motion = this.dataset.motion !== "off" && !this.#reduced.matches && !this.#forced.matches
            && getComputedStyle(this).getPropertyValue("--bzs-motion-enabled").trim() !== "0";

        if (motion && treatment && Number(duration) && getComputedStyle(this.#visual).position !== "absolute") {
            // Until the local stylesheet positions the visual copy, keep only the source visible.
            this.#clear();
            this.#watchStylesheet(this.querySelector(":scope > link[rel=stylesheet]"));
            return;
        }

        this.#watchStylesheet();
        this.#signature = signature;
        this.#previous = text;
        if (!motion || !treatment || !Number(duration)) {
            this.#clear();
            return;
        }

        if (!changed) {
            return;
        }

        this.#clear();
        if (!text || text.length > 600) {
            return;
        }

        const animations = animateText(this.#visual, treatment, text, previous, Number(duration));
        if (animations.length === 0) {
            return;
        }

        this.#animations = animations;
        this.#visual.hidden = false;
        this.setAttribute("data-playing", "");
        Promise.all(animations.map(animation => animation.finished)).then(() => {
            if (this.#animations === animations) {
                this.#clear();
            }
        }).catch(() => {
            // Replacing the visual text cancels the old run.
        });
    }

    #watchStylesheet(stylesheet) {
        if (stylesheet === this.#stylesheet) {
            return;
        }

        this.#stylesheet?.removeEventListener("load", this.#stylesheetLoaded);
        this.#stylesheet = stylesheet;
        stylesheet?.addEventListener("load", this.#stylesheetLoaded, { once: true });
    }

    #clear() {
        for (const animation of this.#animations) {
            animation.cancel();
        }
        this.#animations = [];
        if (this.#visual) {
            this.#visual.hidden = true;
            this.#visual.replaceChildren();
        }
        this.removeAttribute("data-playing");
    }
}

function animateText(visual, treatment, text, previous, duration) {
    const timing = { duration, fill: "both" };
    switch (treatment) {
        case "Gradient":
            visual.textContent = text;
            return [visual.animate([{ backgroundPosition: "100% 0" }, { backgroundPosition: "0% 0" }], timing)];
        case "Blur":
            visual.textContent = text;
            return [visual.animate([
                { filter: "blur(4px)", opacity: 0.45 },
                { filter: "blur(0px)", opacity: 1 },
            ], { ...timing, easing: "ease-out" })];
        case "Roll":
            return rollText(visual, previous, text, timing);
        case "Reveal":
        case "Disassemble":
        case "Type":
            return animateGraphemes(visual, treatment, text, timing);
        default:
            return [];
    }
}

function rollText(visual, previous, text, timing) {
    const enter = document.createElement("span");
    enter.className = "bzs-effect-text-roll";
    enter.textContent = text;
    visual.append(enter);
    const animations = [
        enter.animate([{ translate: "0 100%" }, { translate: "0 0" }], { ...timing, easing: "ease-out" }),
    ];
    if (previous) {
        const exit = document.createElement("span");
        exit.className = "bzs-effect-text-roll";
        exit.textContent = previous;
        visual.append(exit);
        animations.push(exit.animate([{ translate: "0 0" }, { translate: "0 -100%" }], timing));
    }
    return animations;
}

function animateGraphemes(visual, treatment, text, timing) {
    const segments = typeof Intl.Segmenter === "function"
        ? [...new Intl.Segmenter().segment(text)].map(item => item.segment)
        : [text];
    const step = timing.duration / segments.length;
    return segments.map((segment, index) => {
        const glyph = document.createElement("span");
        glyph.textContent = segment;
        visual.append(glyph);
        const offset = index % 2 === 0 ? -1 : 1;
        switch (treatment) {
            case "Type":
                return glyph.animate([{ opacity: 0 }, { opacity: 1 }], {
                    ...timing, duration: step, delay: index * step, easing: "steps(1, end)",
                });
            case "Disassemble":
                return glyph.animate([
                    { translate: "0 0", rotate: "0deg" },
                    { translate: `${offset * 0.2}em ${offset * -0.55}em`, rotate: `${offset * 12}deg` },
                    { translate: "0 0", rotate: "0deg" },
                ], { ...timing, duration: timing.duration * 0.75, delay: index * step * 0.25 });
            default:
                return glyph.animate([
                    { opacity: 0, translate: "0 0.3em" },
                    { opacity: 1, translate: "0 0" },
                ], { ...timing, duration: timing.duration * 0.35, delay: index * step * 0.65 });
        }
    });
}

if (!customElements.get("bzs-effect-text")) {
    customElements.define("bzs-effect-text", BzsEffectTextElement);
}

export function activate(element) {
    element?.activate();
}
