class BzsEffectRuntime extends HTMLElement {
    #revision;
    #animations = [];
    #lifetime;
    #pointer;
    #reduced = matchMedia("(prefers-reduced-motion: reduce)");
    #forced = matchMedia("(forced-colors: active)");

    synchronize(completion) {
        const layers = [...this.children];
        const root = this.parentElement;
        const content = this.nextElementSibling;
        const decoration = content.nextElementSibling;
        const byKind = new Map(layers.map(layer => [layer.dataset.kind, layer.dataset]));
        const pointerLayers = new Map();
        for (const effect of decoration.children) {
            const kind = effect.dataset.kind;
            const { strength, duration, delay } = byKind.get(kind);
            effect.style.opacity = strength;
            if (kind === "TravelingBeam" || kind === "Pulse") {
                effect.style.setProperty("--bzs-edge-duration", `${Math.min(5000, Number(duration))}ms`);
                effect.style.setProperty("--bzs-edge-delay", `${delay}ms`);
                effect.toggleAttribute("data-animate", Number(duration) > 0);
            }

            if (pointerKinds.has(kind) && Number(strength) > 0) {
                pointerLayers.set(kind, { element: effect, strength: Number(strength), duration: Number(duration) });
            }
        }

        if (pointerLayers.size) {
            this.#pointer ??= new PointerPresentation(root, () => this.#motionEnabled(root), this.#reduced, this.#forced);
            this.#pointer.setLayers(pointerLayers);
        } else {
            this.#pointer?.dispose();
            this.#pointer = undefined;
        }

        const revision = this.dataset.revision;
        if (!this.#motionEnabled(root)) {
            this.#stop();
            this.#revision = revision;
            return;
        }

        if (this.#revision === revision) {
            return;
        }

        this.#stop();
        this.#revision = revision;
        if (!content.animate || content.contains(document.activeElement)) {
            return;
        }

        const reverse = this.dataset.reverse === "true";
        const optionsForLayers = { content, decoration, reverse };
        const animations = layers.flatMap(layer => playLayer(layer.dataset, optionsForLayers));
        if (animations.length === 0) {
            return;
        }

        this.#animations = animations;
        if (layers.some(({ dataset }) => geometryKinds.has(dataset.kind) && Number(dataset.duration) && Number(dataset.strength))) {
            content.dispatchEvent(new Event("bzs-optical-geometry-change", { bubbles: true }));
        }
        this.#lifetime = new AbortController();
        const options = { signal: this.#lifetime.signal };
        this.#reduced.addEventListener("change", () => this.#stop(), options);
        content.addEventListener("focusin", () => this.#stop(), options);

        Promise.all(animations.map(animation => animation.finished)).then(() => {
            if (this.#animations !== animations || !this.isConnected
                || this.dataset.revision !== revision || !this.#motionEnabled(root)) {
                return;
            }

            this.#stop();
            return completion.invokeMethodAsync("Finish", Number(revision));
        }).catch(() => {
            // Cancelling or disposing an owned animation suppresses completion.
        });
    }

    disconnectedCallback() {
        this.#stop();
        this.#pointer?.dispose();
        this.#pointer = undefined;
        this.#revision = undefined;
    }

    #motionEnabled(root) {
        return this.dataset.motion !== "off" && !this.#reduced.matches
            && getComputedStyle(root).getPropertyValue("--bzs-motion-enabled").trim() !== "0";
    }

    #stop() {
        this.#lifetime?.abort();
        this.#lifetime = undefined;
        for (const animation of this.#animations) {
            animation.cancel();
        }
        this.#animations = [];
    }
}

const geometryKinds = new Set(["Slide", "Scale", "Spring", "Stagger"]);
const pointerKinds = new Set(["Attraction", "Trail", "Ripple", "FollowingLight", "Tilt"]);

class PointerPresentation {
    #root;
    #canMove;
    #forced;
    #layers = new Map();
    #particles = new Map();
    #lifetime = new AbortController();
    #frame = 0;
    #pressed;
    #position;

    constructor(root, canMove, reduced, forced) {
        this.#root = root;
        this.#canMove = canMove;
        this.#forced = forced;
        const options = { passive: true, signal: this.#lifetime.signal };
        root.addEventListener("pointermove", event => this.#move(event), options);
        root.addEventListener("pointerdown", event => this.#down(event), options);
        root.addEventListener("pointerup", event => this.#up(event), options);
        root.addEventListener("pointerleave", () => this.#reset(), options);
        root.addEventListener("pointercancel", () => this.#reset(), options);
        reduced.addEventListener("change", () => this.#reset(), options);
        forced.addEventListener("change", () => this.#reset(), options);
    }

    setLayers(layers) {
        for (const [kind, old] of this.#layers) {
            if (layers.get(kind)?.element !== old.element) {
                this.#clearLayer(kind, old.element);
            }
        }

        this.#layers = layers;
        if (!this.#enabled()) {
            this.#reset();
        }
    }

    dispose() {
        this.#lifetime.abort();
        this.#reset();
        this.#layers.clear();
    }

    #enabled() {
        return this.#root.isConnected && !this.#forced.matches && this.#canMove();
    }

    #move(event) {
        if (!event.isPrimary || event.pointerType === "touch"
            || !(this.#layers.has("Attraction") || this.#layers.has("FollowingLight")
                || this.#layers.has("Tilt") || this.#layers.has("Trail"))) {
            return;
        }

        this.#position = { x: event.clientX, y: event.clientY };
        if (!this.#frame && this.#enabled()) {
            this.#frame = requestAnimationFrame(() => this.#draw());
        }
    }

    #draw() {
        this.#frame = 0;
        if (!this.#enabled()) {
            this.#reset();
            return;
        }

        const point = this.#point(this.#position.x, this.#position.y);
        if (!point) {
            return;
        }

        const horizontal = point.x * 2 - 1;
        const vertical = point.y * 2 - 1;
        for (const [kind, layer] of this.#layers) {
            const { element, strength } = layer;
            switch (kind) {
                case "Attraction":
                    element.style.transform = `translate(${horizontal * strength * 8}px, ${vertical * strength * 8}px)`;
                    break;
                case "Tilt":
                    element.style.transform = `perspective(260px) rotateX(${-vertical * strength * 12}deg) rotateY(${horizontal * strength * 12}deg)`;
                    break;
                case "FollowingLight":
                    element.style.setProperty("--bzs-pointer-x", `${point.x * 100}%`);
                    element.style.setProperty("--bzs-pointer-y", `${point.y * 100}%`);
                    element.setAttribute("data-active", "");
                    break;
                case "Trail":
                    this.#particle(kind, layer, point);
                    break;
            }
        }
    }

    #down(event) {
        if (event.isPrimary && event.button === 0 && this.#layers.has("Ripple") && this.#enabled()) {
            this.#pressed = { id: event.pointerId, target: pressTarget(event.target) };
        }
    }

    #up(event) {
        if (this.#pressed?.id !== event.pointerId) {
            return;
        }

        const { target } = this.#pressed;
        this.#pressed = undefined;
        const layer = this.#layers.get("Ripple");
        if (layer && this.#enabled() && target && target === pressTarget(event.target)) {
            const point = this.#point(event.clientX, event.clientY);
            if (point) {
                this.#particle("Ripple", layer, point);
            }
        }
    }

    #point(x, y) {
        const bounds = this.#root.getBoundingClientRect();
        if (bounds.width <= 0 || bounds.height <= 0 || x < bounds.left || y < bounds.top
            || x > bounds.right || y > bounds.bottom) {
            return null;
        }

        return { x: (x - bounds.left) / bounds.width, y: (y - bounds.top) / bounds.height };
    }

    #particle(kind, layer, point) {
        if (!layer.duration || !layer.element.animate) {
            return;
        }

        if (this.#particles.size >= 8) {
            this.#removeParticle(this.#particles.keys().next().value);
        }

        const node = document.createElement("i");
        node.style.left = `${point.x * 100}%`;
        node.style.top = `${point.y * 100}%`;
        layer.element.append(node);
        const frames = kind === "Ripple"
            ? [{ transform: "scale(0.2)", opacity: 1 }, { transform: "scale(1)", opacity: 0 }]
            : [{ transform: "scale(1)", opacity: 0.9 }, { transform: "scale(0.25)", opacity: 0 }];
        const animation = node.animate(frames, { duration: Math.min(2000, layer.duration), easing: "ease-out" });
        this.#particles.set(node, { kind, animation });
        animation.finished.then(() => this.#removeParticle(node)).catch(() => {
            // A leave, cancellation or unmount can discard the decoration early.
        });
    }

    #removeParticle(node) {
        this.#particles.get(node)?.animation.cancel();
        this.#particles.delete(node);
        node.remove();
    }

    #clearLayer(kind, element) {
        if (kind === "Ripple") {
            this.#pressed = undefined;
        }

        element.style.removeProperty("transform");
        element.style.removeProperty("--bzs-pointer-x");
        element.style.removeProperty("--bzs-pointer-y");
        element.removeAttribute("data-active");
        for (const [node, owned] of this.#particles) {
            if (owned.kind === kind) {
                this.#removeParticle(node);
            }
        }
    }

    #reset() {
        if (this.#frame) {
            cancelAnimationFrame(this.#frame);
            this.#frame = 0;
        }

        this.#pressed = undefined;
        this.#position = undefined;
        for (const [kind, layer] of this.#layers) {
            this.#clearLayer(kind, layer.element);
        }
    }
}

function pressTarget(element) {
    if (!(element instanceof Element) || element.closest(':disabled, [aria-disabled="true"], [inert]')) {
        return null;
    }

    return element.closest('button, a[href], input, select, textarea, summary, [role="button"], [role="link"]') ?? element;
}

function playLayer(layer, { content, decoration, reverse }) {
    const duration = Number(layer.duration);
    const strength = Number(layer.strength);
    if (!duration || !strength) {
        return [];
    }

    const direction = reverse ? 1 : -1;
    const timing = {
        duration,
        delay: Number(layer.delay),
        easing: "ease-out",
        fill: "backwards",
    };
    switch (layer.kind) {
        case "Fade":
            return [content.animate([{ opacity: 1 - strength }, { opacity: 1 }], timing)];
        case "Slide": {
            const inline = getComputedStyle(content).direction === "rtl" ? -direction : direction;
            return [content.animate([{ translate: `${inline * strength * 32}px` }, { translate: "0px" }], timing)];
        }
        case "Scale":
            return [content.animate([{ scale: 1 + direction * strength * 0.16 }, { scale: 1 }], timing)];
        case "Spring":
            return [content.animate([
                { transform: `scale(${1 + direction * strength * 0.08})` },
                { transform: `scale(${1 - direction * strength * 0.035})`, offset: 0.56 },
                { transform: `scale(${1 + direction * strength * 0.012})`, offset: 0.8 },
                { transform: "scale(1)" },
            ], timing)];
        case "Stagger": {
            const items = [...content.querySelectorAll("[data-bzs-effect-item]")];
            const gap = Number(layer.stagger);
            return items.map((item, index) => {
                const order = reverse ? items.length - 1 - index : index;
                return item.animate([
                    { opacity: 1 - strength, translate: `0 ${-direction * strength * 12}px` },
                    { opacity: 1, translate: "0 0" },
                ], { ...timing, delay: timing.delay + Math.min(60_000, order * gap) });
            });
        }
        case "Morph": {
            const edge = decoration.querySelector('[data-kind="Morph"]');
            return [edge.animate([
                { borderRadius: reverse ? "0%" : `${strength * 50}%` },
                { borderRadius: getComputedStyle(edge).borderRadius },
            ], timing)];
        }
        default:
            return [];
    }
}

if (!customElements.get("bzs-effect-runtime")) {
    customElements.define("bzs-effect-runtime", BzsEffectRuntime);
}

export function synchronize(runtime, completion) {
    if (runtime?.isConnected) {
        runtime.synchronize(completion);
    }
}
