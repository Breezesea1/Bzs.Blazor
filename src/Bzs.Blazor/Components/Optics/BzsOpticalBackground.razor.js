const scenes = new WeakMap();
const sceneSelector = '[data-bzs-optical-scene]';
const panelSelector = '[data-bzs-glass-layer], [data-bzs-dialog], [data-bzs-drawer], [data-bzs-anchored-panel]';
const controlSelector = '[data-bzs-glass-control], [data-bzs-nav-item="link"] > a[aria-current="page"], ' +
    'button[data-bzs-light="action"]:is([data-bzs-variant="primary"], [data-bzs-variant="secondary"], [data-bzs-variant="outline"], [aria-haspopup]:not([data-bzs-variant]))';
const backingSelector = panelSelector + ', ' + controlSelector;
const fieldSelector = '[data-bzs-field-frame] > :is(input, textarea, select)[data-bzs-light="field"]';
const geometryProperties = ['transform', 'translate', 'scale', 'rotate'];
const appearanceAttributes = ['class', 'style', 'dir', 'hidden', 'disabled', 'readonly', 'aria-disabled', 'popover', 'data-bzs-theme',
    'data-bzs-light', 'data-bzs-glass-layer', 'data-bzs-glass-control', 'data-bzs-variant', 'data-bzs-color', 'aria-haspopup',
    'aria-pressed', 'aria-checked', 'aria-selected', 'aria-current', 'aria-expanded', 'data-bzs-checked', 'data-bzs-chip-selected',
    'data-bzs-quality', 'data-bzs-material', 'data-bzs-density', 'data-bzs-shape'];

export function setSource(root, background, revision, kind, value, endColor) {
    if (!root?.isConnected) return;
    let scene = scenes.get(root);
    if (!scene) {
        scene = new OpticalScene(root, background);
        scenes.set(root, scene);
    }
    scene.setSource(revision, kind, value, endColor);
}

export function dispose(root) {
    scenes.get(root)?.dispose();
    scenes.delete(root);
}

class OpticalScene {
    revision = 0;
    frame = 0;
    scheduled = 0;
    disposed = false;
    source = null;
    imageRequest = null;
    producer = null;
    producerEvents = null;
    producerWatcher = null;
    producerId = null;
    producerFrame = null;
    producerLost = false;
    uploadedFrame = -1;
    presentedFrame = -1;
    renderer;
    panels = new Map();
    motionChanged = true;
    motionAnimations = [];
    motionEvents = null;
    motionTimer = 0;
    events = new AbortController();
    colorSampler = document.createElement('canvas').getContext('2d', { willReadFrequently: true });

    constructor(root, background) {
        this.root = root;
        this.background = background;
        this.presentation = background.getContext('2d');
        const { signal } = this.events;
        this.resizes = new ResizeObserver(this.schedule);
        this.resizes.observe(root);
        this.mutations = new MutationObserver(records => {
            for (const record of records) {
                if (record.type === 'childList' && record.target instanceof Element &&
                    record.target.hasAttribute('data-bzs-theme-scope')) {
                    this.observeThemeStyles(record.addedNodes);
                }
            }
            if (records.some(record => this.affectsScene(record))) this.schedule();
        });
        this.mutations.observe(root, {
            subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: appearanceAttributes
        });
        for (let ancestor = root.parentElement; ancestor; ancestor = ancestor.parentElement) {
            this.mutations.observe(ancestor, { childList: true, attributes: true, attributeFilter: appearanceAttributes });
            if (ancestor.hasAttribute('data-bzs-theme-scope')) this.observeThemeStyles(ancestor.children);
        }

        window.addEventListener('resize', this.schedule, { signal });
        window.addEventListener('scroll', this.schedule, { capture: true, passive: true, signal });
        window.visualViewport?.addEventListener('resize', this.schedule, { signal });
        window.visualViewport?.addEventListener('scroll', this.schedule, { signal });
        root.addEventListener('toggle', this.schedule, { capture: true, signal });
        root.addEventListener('transitionend', this.schedule, { signal });
        this.root.ownerDocument.addEventListener('bzs-optical-geometry-change', this.onGeometryChange, { capture: true, signal });
        root.addEventListener('transitionrun', event => {
            if (geometryProperties.includes(event.propertyName) ||
                (event.propertyName === 'opacity' && event.target.matches(fieldSelector))) this.onGeometryChange(event);
        }, { signal });
        for (const name of ['animationstart', 'animationend', 'animationcancel', 'transitioncancel']) {
            root.addEventListener(name, event => {
                if (!event.target.matches?.(fieldSelector)) return;
                this.motionChanged = true;
                this.schedule();
            }, { signal });
        }
        const onFocus = event => {
            // Focused editors leave the panel set until focusout.
            if (this.panels.has(event.target) || event.target.matches?.(fieldSelector)) this.schedule();
        };
        root.addEventListener('focusin', onFocus, { signal });
        root.addEventListener('focusout', onFocus, { signal });
        // Hover tint changes bypass MutationObserver.
        const onHover = event => {
            if (event.target.closest(controlSelector)) this.schedule();
        };
        root.addEventListener('pointerover', onHover, { signal });
        root.addEventListener('pointerout', onHover, { signal });
        for (const query of ['(forced-colors: active)', '(prefers-reduced-transparency: reduce)', '(prefers-color-scheme: dark)']) {
            matchMedia(query).addEventListener('change', this.schedule, { signal });
        }
    }

    onGeometryChange = ({ target }) => {
        if (target instanceof Element && [...this.panels.keys()].some(panel => target.contains(panel))) {
            this.motionChanged = true;
            this.schedule();
        }
    };

    updateMotion() {
        clearTimeout(this.motionTimer);
        if (this.motionChanged) {
            this.motionChanged = false;
            this.stopTrackingMotion();
            const measured = new Set();
            for (const panel of this.panels.keys()) {
                for (let node = panel; node && !measured.has(node); node = node.parentElement) {
                    measured.add(node);
                    for (const animation of node.getAnimations?.() ?? []) {
                        const effect = animation.effect;
                        if (effect?.target !== node || effect.pseudoElement || !Number.isFinite(effect.getComputedTiming().endTime)) continue;
                        const field = node.matches(fieldSelector);
                        if (!effect.getKeyframes().some(frame => geometryProperties.some(property => property in frame) ||
                            (field && 'opacity' in frame))) continue;
                        this.motionAnimations.push(animation);
                        this.motionEvents ??= new AbortController();
                        const options = { once: true, signal: this.motionEvents.signal };
                        animation.addEventListener('finish', this.schedule, options);
                        animation.addEventListener('cancel', this.schedule, options);
                    }
                }
            }
        }

        this.motionAnimations = this.motionAnimations.filter(animation => animation.pending || animation.playState === 'running');
        if (!this.motionAnimations.length) {
            this.stopTrackingMotion();
            return;
        }
        let next = Infinity;
        for (const animation of this.motionAnimations) {
            if (!animation.playbackRate) continue;
            const delay = animation.playbackRate > 0
                ? (animation.effect.getTiming().delay - (animation.currentTime ?? 0)) / animation.playbackRate
                : 0;
            next = Math.min(next, delay);
        }
        // Skip stationary frames during the delay.
        if (next <= 0) this.schedule();
        else if (Number.isFinite(next)) this.motionTimer = setTimeout(this.schedule, next);
    }

    observeThemeStyles(nodes) {
        // Theme styles can be siblings of the scene.
        for (const node of nodes) {
            if (node instanceof HTMLStyleElement) {
                this.mutations.observe(node, { childList: true, characterData: true, subtree: true });
            }
        }
    }

    affectsScene(record) {
        if (record.target instanceof Element && record.target.closest('.bzs-optical-surface-image')) return false;
        if (record.type !== 'childList') return true;
        // Recover a lost backing only if its panel is still registered.
        if (record.removedNodes.length && [...this.panels.values()].some(view => !view.layer.isConnected)) return true;
        return [...record.addedNodes, ...record.removedNodes].some(node =>
            !(node instanceof Element && node.matches('.bzs-optical-surface-image')));
    }

    setSource(revision, kind, value, endColor) {
        if (revision <= this.revision) return;
        this.revision = revision;
        // Retry missing WebGL contexts once per source.
        if (this.renderer === null) this.renderer = undefined;
        this.cancelImage();
        this.stopProducer();
        this.changeFrame(null);
        if (kind === 'gradient') {
            this.changeFrame(gradient(value, endColor));
        } else if (kind === 'image') {
            const image = new Image();
            this.imageRequest = image;
            image.crossOrigin = 'anonymous';
            image.onload = () => {
                this.cancelImage();
                this.changeFrame(image);
            };
            image.onerror = () => this.cancelImage();
            image.src = value;
        } else if (kind === 'canvas') {
            this.producerId = value;
            this.producerWatcher = new MutationObserver(() => this.synchronizeProducer());
            this.producerWatcher.observe(this.root.ownerDocument, {
                subtree: true, childList: true, attributes: true, attributeFilter: ['id', 'width', 'height']
            });
            this.synchronizeProducer();
        }
    }

    cancelImage() {
        if (this.imageRequest) {
            this.imageRequest.onload = this.imageRequest.onerror = null;
            this.imageRequest = null;
        }
    }

    synchronizeProducer() {
        const node = this.root.ownerDocument.getElementById(this.producerId);
        const producer = node instanceof HTMLCanvasElement && node !== this.background ? node : null;
        if (producer === this.producer) {
            if (producer && (!producer.width || !producer.height) && this.source) this.changeFrame(null);
            return;
        }

        this.producerEvents?.abort();
        this.producer = producer;
        this.producerFrame = null;
        this.producerLost = false;
        if (!producer) {
            this.producerEvents = null;
            this.changeFrame(null);
            return;
        }

        this.producerEvents = new AbortController();
        const { signal } = this.producerEvents;
        producer.addEventListener('bzs-optical-frame', this.captureProducer, { signal });
        const onLoss = () => {
            this.producerLost = true;
            this.changeFrame(null);
        };
        // Capture before the producer emits its first restored frame.
        const onRestore = () => { this.producerLost = false; };
        producer.addEventListener('webglcontextlost', onLoss, { signal });
        producer.addEventListener('contextlost', onLoss, { signal });
        producer.addEventListener('webglcontextrestored', onRestore, { capture: true, signal });
        producer.addEventListener('contextrestored', onRestore, { capture: true, signal });
        this.captureProducer();
    }

    captureProducer = () => {
        const producer = this.producer;
        if (this.producerLost || !producer?.isConnected || !producer.width || !producer.height) {
            this.changeFrame(null);
            return;
        }

        // WebGL may discard the frame after this event.
        this.producerFrame = copyFrame(producer, this.producerFrame);
        this.changeFrame(this.producerFrame);
    };

    stopProducer() {
        this.producerWatcher?.disconnect();
        this.producerEvents?.abort();
        this.producerWatcher = this.producerEvents = null;
        this.producer = this.producerFrame = null;
    }

    changeFrame(source) {
        this.source = source;
        this.frame++;
        if (!source) this.deactivatePanels();
        this.schedule();
    }

    schedule = () => {
        if (!this.disposed && !this.scheduled) {
            this.scheduled = requestAnimationFrame(this.render);
        }
    };

    render = () => {
        this.scheduled = 0;
        if (!this.root.isConnected) {
            dispose(this.root);
            return;
        }
        const sceneRect = this.background.getBoundingClientRect();
        this.paintBackground(sceneRect);
        const candidates = this.source && sceneRect.width && sceneRect.height ? this.findPanels() : [];
        if (!candidates.length && this.renderer === null) this.renderer = undefined;
        if (!candidates.length || !this.prepareTexture()) {
            this.deactivatePanels();
            return;
        }

        const remaining = new Set(this.panels.keys());
        const draws = [];
        for (const panel of candidates) {
            remaining.delete(panel);
            const current = this.panels.get(panel);
            if (current && current.layer.parentElement !== (current.field ? panel.parentElement : panel)) this.detachPanel(panel);
            const presentation = this.panels.get(panel) ?? this.attachPanel(panel);
            if (!presentation) continue;
            const draw = this.measurePanel(panel, presentation, sceneRect);
            if (draw.key !== presentation.key) draws.push(draw);
        }
        for (const panel of remaining) this.detachPanel(panel);
        if (draws.length && !this.renderer.draw(draws)) {
            this.deactivatePanels();
            return;
        }
        if (this.motionChanged || this.motionAnimations.length) this.updateMotion();
    };

    paintBackground(rect) {
        if (!this.presentation) return;
        const { width, height } = backingSize(rect.width, rect.height);
        if (this.presentedFrame === this.frame && this.background.width === width && this.background.height === height) return;
        resizeCanvas(this.background, width, height);
        this.presentation.clearRect(0, 0, width, height);
        if (this.source) this.presentation.drawImage(this.source, 0, 0, width, height);
        this.presentedFrame = this.frame;
    }

    findPanels() {
        // Keep fixed overlays outside isolated stacking contexts.
        const overlays = [...this.root.querySelectorAll(
            '[data-bzs-overlay-root]:not([popover]), [data-bzs-overlay-host] [data-bzs-toast-severity]')];
        return [...this.root.querySelectorAll(backingSelector + ', ' + fieldSelector)].filter(panel => {
            if (panel.closest(sceneSelector) !== this.root ||
                panel.closest('[data-bzs-quality]')?.dataset.bzsQuality !== 'optical' ||
                panel.matches('[hidden], :disabled, [aria-disabled="true"]')) return false;
            if (overlays.some(overlay => overlay !== panel && panel.contains(overlay))) return false;
            const field = panel.matches(fieldSelector);
            if (field && (panel.matches(':focus, [readonly]') || !CSS.supports('selector(:has(*))'))) return false;
            // In-flow controls share their panel's backing.
            if (field || panel.matches(controlSelector) || panel.hasAttribute('data-bzs-glass-layer')) {
                const host = panel.parentElement.closest(backingSelector);
                if (host && host.closest(sceneSelector) === this.root) return false;
            }
            if (!panel.clientWidth || !panel.clientHeight) return false;
            const style = getComputedStyle(panel);
            if (field && !canBackField(style)) return false;
            return style.getPropertyValue('--bzs-glass-enabled').trim() === '1' &&
                (panel.dataset.bzsGlassLayer !== 'navigation' ||
                    !style.getPropertyValue('--bzs-navigation-drawer-background').trim());
        });
    }

    prepareTexture() {
        if (this.renderer === undefined) {
            this.renderer = createRenderer(this.deactivatePanels, () => {
                this.uploadedFrame = -1;
                this.schedule();
            });
        }
        if (!this.renderer || this.renderer.lost) return false;
        if (this.uploadedFrame !== this.frame) {
            // Upload SVG via canvas to avoid applying premultiplied alpha twice.
            const frame = this.source instanceof HTMLImageElement ? copyFrame(this.source) : this.source;
            if (!frame || !this.renderer.upload(frame)) {
                // Retry with a fresh canvas.
                this.producerFrame = null;
                return false;
            }
            this.uploadedFrame = this.frame;
        }
        return true;
    }

    attachPanel(panel) {
        const canvas = document.createElement('canvas');
        const context = canvas.getContext('2d', { alpha: false });
        if (!context) return null;
        const layer = panel.matches('ul, ol') ? document.createElement('li') : canvas;
        if (layer !== canvas) layer.append(canvas);
        layer.className = 'bzs-optical-surface-image';
        layer.setAttribute('aria-hidden', 'true');
        // Native editors need a sibling backing.
        const field = panel.matches(fieldSelector);
        if (field) {
            layer.classList.add('bzs-optical-field-image');
            panel.parentElement.append(layer);
        } else {
            panel.setAttribute('data-bzs-optical-position', '');
            panel.append(layer);
        }
        this.resizes.observe(panel);
        const presentation = { layer, canvas, context, field, key: '' };
        this.panels.set(panel, presentation);
        this.motionChanged = true;
        return presentation;
    }

    measurePanel(panel, presentation, sceneRect) {
        const { layer, field } = presentation;
        const style = getComputedStyle(panel);
        if (field) {
            // Exclude siblings such as the password reveal button.
            const left = panel.offsetLeft, top = panel.offsetTop;
            const width = panel.offsetWidth, height = panel.offsetHeight;
            Object.assign(layer.style, {
                left: `${left}px`, top: `${top}px`, width: `${width}px`, height: `${height}px`,
                borderRadius: style.borderRadius, opacity: style.opacity,
                transformOrigin: style.transformOrigin, transform: style.transform,
                translate: style.translate, scale: style.scale
            });
        } else {
            const translate = `${panel.scrollLeft}px ${panel.scrollTop}px`;
            if (layer.style.translate !== translate) layer.style.translate = translate;
        }
        const box = layer.getBoundingClientRect();
        const size = backingSize(box.width, box.height);
        const control = panel.matches(controlSelector);
        const tint = control ? style.backgroundColor :
            style.getPropertyValue(field ? '--bzs-control-tint' : '--bzs-surface-overlay').trim();
        // Text needs a minimum tint independent of edge refraction.
        const opacity = parseFloat(style.getPropertyValue('--bzs-glass-opacity')) / 100;
        const glass = Number.isFinite(opacity) ? opacity : 0.80;
        const floor = field || control
            ? parseFloat(style.getPropertyValue(field ? '--bzs-field-opacity' : '--bzs-action-opacity')) / 100
            : 0;
        const face = Math.max(glass, floor || 0);
        const offset = parseFloat(style.getPropertyValue('--bzs-glass-refraction'));
        const refraction = Number.isFinite(offset) ? Math.min(64, Math.max(0, offset)) : 10;
        const blur = parseFloat(style.getPropertyValue('--bzs-glass-blur'));
        const saturation = parseFloat(style.getPropertyValue('--bzs-glass-saturation'));
        const filter = [
            Number.isFinite(blur) ? Math.min(64, Math.max(0, blur)) : 18,
            Number.isFinite(saturation) ? Math.min(3, Math.max(0, saturation / 100)) : 1.35,
            glass
        ];
        const radii = [style.borderTopLeftRadius, style.borderTopRightRadius,
            style.borderBottomLeftRadius, style.borderBottomRightRadius].map(radius =>
                (parseFloat(radius) || 0) * (radius.endsWith('%') ? Math.min(box.width, box.height) / 100 : 1));
        const sample = [(box.left - sceneRect.left) / sceneRect.width, (box.top - sceneRect.top) / sceneRect.height,
            box.width / sceneRect.width, box.height / sceneRect.height];
        const key = [this.frame, ...sample, size.width, size.height, ...radii, tint, face, refraction, ...filter].join(',');
        return { panel, presentation, size, box, sample, radii, tint: this.readTint(presentation, tint, face), refraction, filter, key };
    }

    readTint(presentation, color, opacity) {
        if (!this.colorSampler) return [0.5, 0.5, 0.5, opacity];
        if (presentation.tintColor !== color) {
            const ctx = this.colorSampler;
            ctx.clearRect(0, 0, 1, 1);
            ctx.fillStyle = '#808080';
            ctx.fillStyle = color;
            ctx.fillRect(0, 0, 1, 1);
            presentation.tintRgb = Array.from(ctx.getImageData(0, 0, 1, 1).data.slice(0, 3), value => value / 255);
            presentation.tintColor = color;
        }
        return [...presentation.tintRgb, opacity];
    }

    detachPanel(panel) {
        this.panels.get(panel)?.layer.remove();
        panel.removeAttribute('data-bzs-optical-active');
        panel.removeAttribute('data-bzs-optical-position');
        this.resizes.unobserve(panel);
        this.panels.delete(panel);
        this.motionChanged = true;
    }

    deactivatePanels = () => {
        for (const panel of this.panels.keys()) this.detachPanel(panel);
        this.stopTrackingMotion();
    };

    stopTrackingMotion() {
        clearTimeout(this.motionTimer);
        this.motionEvents?.abort();
        this.motionEvents = null;
        this.motionAnimations = [];
    }

    dispose() {
        this.disposed = true;
        cancelAnimationFrame(this.scheduled);
        this.cancelImage();
        this.stopProducer();
        this.events.abort();
        this.mutations.disconnect();
        this.deactivatePanels();
        this.resizes.disconnect();
        this.renderer?.dispose();
    }
}

// Only axis-aligned editors can share coordinates with a sibling.
function canBackField(style) {
    if (style.visibility !== 'visible' || style.opacity === '0' || style.clipPath !== 'none' ||
        !['static', 'relative'].includes(style.position) || style.rotate !== 'none' ||
        style.scale.split(' ').some(scale => parseFloat(scale) <= 0)) return false;
    if (style.transform === 'none') return true;
    const matrix = new DOMMatrixReadOnly(style.transform);
    return matrix.is2D && !matrix.b && !matrix.c && matrix.a > 0 && matrix.d > 0;
}

function copyFrame(source, canvas) {
    const w = source.naturalWidth ?? source.width;
    const h = source.naturalHeight ?? source.height;
    if (!w || !h) return null;
    const scale = Math.min(1, 2048 / Math.max(w, h));
    const width = Math.max(1, Math.round(w * scale));
    const height = Math.max(1, Math.round(h * scale));
    canvas ??= document.createElement('canvas');
    resizeCanvas(canvas, width, height);
    const context = canvas.getContext('2d');
    if (!context) return null;
    try {
        context.globalCompositeOperation = 'copy';
        context.drawImage(source, 0, 0, width, height);
        return canvas;
    } catch {
        return null;
    }
}

function gradient(start, end) {
    const canvas = document.createElement('canvas');
    canvas.width = canvas.height = 256;
    const ctx = canvas.getContext('2d');
    if (!ctx) return null;
    const fill = ctx.createLinearGradient(0, 0, canvas.width, canvas.height);
    try {
        fill.addColorStop(0, start);
        fill.addColorStop(1, end);
    } catch {
        return null;
    }
    ctx.fillStyle = fill;
    ctx.fillRect(0, 0, canvas.width, canvas.height);
    return canvas;
}

function backingSize(width, height) {
    const scale = Math.min(window.devicePixelRatio || 1, 2, 2048 / Math.max(width, height, 1));
    return { width: Math.max(1, Math.round(width * scale)), height: Math.max(1, Math.round(height * scale)) };
}

function resizeCanvas(canvas, width, height) {
    if (canvas.width !== width) canvas.width = width;
    if (canvas.height !== height) canvas.height = height;
}

const vertexShader = `
    attribute vec2 a_position;
    varying vec2 v_local;
    void main() {
        gl_Position = vec4(a_position, 0, 1);
        v_local = vec2(a_position.x + 1.0, 1.0 - a_position.y) * 0.5;
    }`;

const fragmentShader = `
    #ifdef GL_FRAGMENT_PRECISION_HIGH
    precision highp float;
    #else
    precision mediump float;
    #endif
    uniform sampler2D u_source;
    uniform vec2 u_size;
    uniform vec4 u_sample;
    uniform vec4 u_radii;
    uniform vec4 u_tint;
    uniform float u_refraction;
    uniform vec3 u_filter;
    varying vec2 v_local;

    float roundedDistance(vec2 p) {
        vec2 halfSize = u_size * 0.5;
        vec2 centered = p - halfSize;
        vec2 row = centered.y < 0.0 ? u_radii.xy : u_radii.zw;
        float radius = min(centered.x < 0.0 ? row.x : row.y, min(halfSize.x, halfSize.y));
        vec2 q = abs(centered) - halfSize + radius;
        return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - radius;
    }

    // Mirrored spiral samples avoid grid banding.
    vec4 frost(vec2 uv, vec2 scale, float focus) {
        vec4 sum = 2.0 * texture2D(u_source, uv);
        vec2 ray = vec2(0.93969, 0.34202);
        const mat2 turn = mat2(-0.737369, 0.67549, -0.67549, -0.737369);
        for (int i = 0; i < 12; ++i) {
            float t = (float(i) + 0.5) / 12.0;
            vec2 delta = ray * scale * sqrt(-1.6 * log(1.0 - 0.97 * t));
            // Tighten only the inner half to retain detail through frost.
            if (i < 6) delta *= mix(1.0, 0.12, focus);
            sum += texture2D(u_source, uv + delta) + texture2D(u_source, uv - delta);
            ray = turn * ray;
        }
        return sum / 26.0;
    }

    void main() {
        vec2 p = v_local * u_size;
        float depth = max(0.0, -roundedDistance(p));
        vec2 dx = vec2(0.5, 0.0);
        vec2 normal = vec2(roundedDistance(p + dx) - roundedDistance(p - dx),
                           roundedDistance(p + dx.yx) - roundedDistance(p - dx.yx));
        normal /= max(length(normal), 0.001);

        // Fold the scene back towards the centre of the convex lip.
        float width = clamp(min(u_size.x, u_size.y) * 0.25, 1.0, 24.0);
        float t = clamp(depth / width, 0.0, 1.0);
        float shoulder = 1.0 - smoothstep(0.24, 1.0, t);
        float bend = (0.58 + 0.42 * smoothstep(0.0, 0.24, t)) * shoulder;
        vec2 px = u_sample.zw / u_size;
        vec2 ray = normal * bend * min(u_refraction, min(u_size.x, u_size.y) * 0.4);
        vec2 uv = u_sample.xy + v_local * u_sample.zw - px * ray;
        float blur = u_filter.x * (1.0 - 0.30 * shoulder);
        vec4 scene = blur > 0.01 ? frost(uv, px * blur, shoulder) : texture2D(u_source, uv);

        if (bend > 0.0 && u_refraction > 0.0) {
            vec2 split = normal * px * min(1.7, length(ray) * 0.085);
            float blend = shoulder * (1.0 - smoothstep(1.0, 6.0, blur));
            scene.r = mix(scene.r, texture2D(u_source, uv + split).r, blend);
            scene.b = mix(scene.b, texture2D(u_source, uv - split).b, blend);
        }

        // Limit clear glass to 6 CSS pixels, with some bend still visible beyond it.
        float rim = 1.0 - smoothstep(0.0, min(width, 6.0), depth);
        float rimTint = u_filter.z * u_filter.z * u_filter.z;
        float tint = mix(u_tint.a, rimTint, mix(rim, shoulder, 0.2));
        float transmission = clamp(1.0 - tint, 0.0, 1.0);

        // Boost chroma without brightening the area behind text.
        float luminance = dot(scene.rgb, vec3(0.2126, 0.7152, 0.0722));
        float chroma = min(1.0, u_filter.y) * transmission
            + max(0.0, u_filter.y - 1.0) * sqrt(transmission);
        vec3 surface = mix(u_tint.rgb, vec3(luminance), scene.a * transmission);
        surface += scene.a * chroma * (scene.rgb - luminance);

        // Upper-left Fresnel reflection stays one CSS pixel wide at any size.
        float cosine = sqrt(max(0.0, 1.0 - pow(1.0 - t, 2.0)));
        float fresnel = 0.04 + 0.96 * pow(1.0 - cosine, 5.0);
        float facing = dot(normal, vec2(-0.54, -0.841665));
        float light = pow(max(0.0, facing), 3.0);
        float crest = 1.0 - smoothstep(0.5, 1.5, depth);
        float flank = dot(v_local, vec2(0.64, 0.36));
        float softbox = (1.0 - smoothstep(0.19, 0.42, flank)) * max(0.0, facing);
        float glint = crest * ((0.18 + 0.24 * fresnel) * light + 0.62 * softbox);
        surface *= 1.0 - 0.04 * rim * (1.0 - abs(facing));
        gl_FragColor = vec4(mix(surface, vec3(0.97, 0.985, 1.0), clamp(glint, 0.0, 0.95)), 1.0);
    }`;

function createRenderer(onLoss, onRestore) {
    const canvas = document.createElement('canvas');
    const gl = canvas.getContext('webgl', { alpha: false, antialias: false, depth: false, stencil: false });
    if (!gl) return null;
    let resources = initializeRenderer(gl);
    const events = new AbortController();
    canvas.addEventListener('webglcontextlost', event => {
        event.preventDefault();
        resources = null;
        onLoss();
    }, { signal: events.signal });
    canvas.addEventListener('webglcontextrestored', () => {
        resources = initializeRenderer(gl);
        onRestore();
    }, { signal: events.signal });
    return {
        get lost() { return !resources || gl.isContextLost(); },
        upload(source) {
            try {
                gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, source);
                return gl.getError() === gl.NO_ERROR;
            } catch {
                return false;
            }
        },
        draw(draws) {
            const { uniforms } = resources;
            const width = Math.max(...draws.map(draw => draw.size.width));
            const height = Math.max(...draws.map(draw => draw.size.height));
            resizeCanvas(canvas, width, height);
            for (const draw of draws) {
                if (gl.isContextLost()) return false;
                const { size, box, sample, radii, tint, refraction, filter, presentation, panel } = draw;
                gl.viewport(0, 0, size.width, size.height);
                gl.uniform2f(uniforms.size, box.width, box.height);
                gl.uniform4fv(uniforms.sample, sample);
                gl.uniform4fv(uniforms.radii, radii);
                gl.uniform4fv(uniforms.tint, tint);
                gl.uniform1f(uniforms.refraction, refraction);
                gl.uniform3fv(uniforms.filter, filter);
                gl.drawArrays(gl.TRIANGLES, 0, 3);
                if (gl.getError() !== gl.NO_ERROR) return false;
                resizeCanvas(presentation.canvas, size.width, size.height);
                presentation.context.drawImage(canvas, 0, height - size.height, size.width, size.height,
                    0, 0, size.width, size.height);
                presentation.key = draw.key;
                panel.setAttribute('data-bzs-optical-active', '');
            }
            return true;
        },
        dispose() {
            events.abort();
            if (resources) {
                gl.deleteTexture(resources.texture);
                gl.deleteBuffer(resources.positions);
                gl.deleteProgram(resources.program);
            }
            gl.getExtension('WEBGL_lose_context')?.loseContext();
        }
    };
}

function initializeRenderer(gl) {
    const program = gl.createProgram();
    for (const [type, source] of [[gl.VERTEX_SHADER, vertexShader], [gl.FRAGMENT_SHADER, fragmentShader]]) {
        const shader = gl.createShader(type);
        if (!shader) return null;
        gl.shaderSource(shader, source);
        gl.compileShader(shader);
        gl.attachShader(program, shader);
        gl.deleteShader(shader);
    }
    gl.linkProgram(program);
    if (!gl.getProgramParameter(program, gl.LINK_STATUS)) return null;
    gl.useProgram(program);
    const positions = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, positions);
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
    const position = gl.getAttribLocation(program, 'a_position');
    gl.enableVertexAttribArray(position);
    gl.vertexAttribPointer(position, 2, gl.FLOAT, false, 0, 0);

    const texture = gl.createTexture();
    gl.bindTexture(gl.TEXTURE_2D, texture);
    for (const [parameter, value] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR],
        [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) {
        gl.texParameteri(gl.TEXTURE_2D, parameter, value);
    }
    const uniforms = Object.fromEntries(['size', 'sample', 'radii', 'tint', 'refraction', 'filter'].map(name =>
        [name, gl.getUniformLocation(program, `u_${name}`)]));
    return { program, positions, texture, uniforms };
}
