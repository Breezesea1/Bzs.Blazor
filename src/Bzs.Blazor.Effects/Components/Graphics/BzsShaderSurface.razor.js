const budgets = {
    Low: { scale: .75, rate: 30, grid: 48, pressureSteps: 6 },
    Medium: { scale: 1, rate: 45, grid: 72, pressureSteps: 10 },
    High: { scale: 1.75, rate: 60, grid: 104, pressureSteps: 16 }
};

let surfaceStyles;

function createSurfaceStyles() {
    const sheet = new CSSStyleSheet();
    sheet.replaceSync(`
        :host {
            display: flow-root;
            position: relative;
            isolation: isolate;
            min-block-size: 12rem;
            background: var(--bzs-graphics-background, var(--bzs-surface, #e7edf6));
        }
        ::slotted(canvas) {
            position: absolute;
            inset: 0;
            inline-size: 100%;
            block-size: 100%;
            border-radius: inherit;
            visibility: hidden;
            pointer-events: none;
        }
        :host([data-graphics-ready]) ::slotted(canvas) {
            visibility: visible;
        }
        :host([data-graphics-ready]) ::slotted(.bzs-graphics-fallback) {
            visibility: hidden;
        }
        ::slotted(.bzs-graphics-content), ::slotted(.bzs-graphics-status) {
            position: relative;
        }
        ::slotted(.bzs-graphics-status) {
            overflow-wrap: anywhere;
            white-space: pre-wrap;
        }
        ::slotted(.bzs-graphics-status:empty) {
            margin: 0;
        }
    `);
    return sheet;
}

const screenVertex = `#version 300 es
out vec2 v_uv;
void main() {
    v_uv = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2);
    gl_Position = vec4(v_uv * 2.0 - 1.0, 0.0, 1.0);
}`;

const patterns = {
    Gradient: `return smoothstep(0.0, 1.0, uv.x * .7 + uv.y * .3 + .16 * sin(u_time * .45));`,
    Aurora: `
        float x = uv.x;
        float drift = u_time * .31;
        float curtain = .53 + .16 * sin(x * 7.0 + drift) + .06 * sin(x * 19.0 - drift);
        float veil = exp(-12.0 * abs(uv.y - curtain));
        float trail = exp(-18.0 * abs(uv.y - curtain + .17 + .045 * sin(x * 23.0)));
        return (veil * .77 + trail * .21) * (.73 + .27 * sin(x * 34.0 + drift));`,
    Beams: `
        vec2 point = (uv - .5) * vec2(u_resolution.x / u_resolution.y, 1.0);
        float sweep = point.x - point.y * .62 + u_time * .16;
        float shafts = pow(.5 + .5 * cos(sweep * 9.3), 12.0);
        float spill = pow(.5 + .5 * cos(sweep * 6.1 - .8), 4.0) * .36;
        return clamp(shafts * .82 + spill, 0.0, 1.0);`,
    Waves: `
        float t = u_time * .65;
        float crest = sin(uv.y * 46.0 + sin(uv.x * 8.0 + t) * 3.0 - t * 1.9);
        float cross = sin(uv.y * 19.0 + cos(uv.x * 13.0 - t) * 2.1 + t);
        return smoothstep(-.5, .85, crest) * (.6 + .35 * cross);`,
    Grid: `
        float depth = max(.07, .77 - uv.y);
        vec2 point = vec2((uv.x - .5) * u_resolution.x / u_resolution.y, .48) / depth;
        point = point * 3.5 + vec2(0.0, u_time * 1.9);
        vec2 edge = abs(fract(point - .5) - .5) / max(fwidth(point), vec2(.001));
        float lines = 1.0 - clamp(min(edge.x, edge.y), 0.0, 1.0);
        return lines * smoothstep(.08, .59, depth) + .12 * (1.0 - smoothstep(.1, .6, depth));`,
    Noise: `
        vec2 point = uv * vec2(8.0, 6.0) + vec2(u_time * .19, u_time * .09);
        return .67 * noise(point) + .23 * noise(point * 2.04) + .10 * noise(point * 4.13);`
};

function backgroundSource(background) {
    const pattern = Object.hasOwn(patterns, background) ? patterns[background] : patterns.Gradient;
    return `#version 300 es
precision highp float;
in vec2 v_uv;
uniform float u_time, u_intensity;
uniform vec2 u_resolution;
uniform vec3 u_color, u_secondaryColor;
out vec4 color;

float hash(vec2 cell) {
    vec3 value = fract(vec3(cell.xyx) * .1031);
    value += dot(value, value.yzx + 33.33);
    return fract((value.x + value.y) * value.z);
}

float noise(vec2 point) {
    vec2 cell = floor(point);
    vec2 part = fract(point);
    part = part * part * (3.0 - 2.0 * part);
    return mix(mix(hash(cell), hash(cell + vec2(1, 0)), part.x),
               mix(hash(cell + vec2(0, 1)), hash(cell + vec2(1, 1)), part.x), part.y);
}

float pattern(vec2 uv) { ${pattern} }

void main() {
    color = vec4(mix(u_color, u_secondaryColor, pattern(v_uv) * u_intensity), 1.0);
}`;
}

function compile(gl, type, source) {
    const shader = gl.createShader(type);
    gl.shaderSource(shader, source);
    gl.compileShader(shader);
    if (gl.getShaderParameter(shader, gl.COMPILE_STATUS)) return shader;

    const diagnostic = gl.getShaderInfoLog(shader);
    gl.deleteShader(shader);
    throw new Error(diagnostic || "GLSL compilation failed.");
}

export function link(gl, vertexSource, fragmentSource) {
    const vertex = compile(gl, gl.VERTEX_SHADER, vertexSource);
    let fragment;
    try {
        fragment = compile(gl, gl.FRAGMENT_SHADER, fragmentSource);
        const program = gl.createProgram();
        gl.attachShader(program, vertex);
        gl.attachShader(program, fragment);
        gl.linkProgram(program);
        gl.detachShader(program, vertex);
        gl.detachShader(program, fragment);
        if (gl.getProgramParameter(program, gl.LINK_STATUS)) return program;

        const diagnostic = gl.getProgramInfoLog(program);
        gl.deleteProgram(program);
        throw new Error(diagnostic || "GLSL linking failed.");
    } finally {
        gl.deleteShader(vertex);
        if (fragment) gl.deleteShader(fragment);
    }
}

function colorVector(value, fallback) {
    const hex = /^#([\da-f]{3}|[\da-f]{6})$/i.exec(value ?? "")?.[1] ?? fallback;
    const channels = hex.length === 3 ? [...hex].map(char => char + char) : hex.match(/../g);
    return channels.map(channel => Number.parseInt(channel, 16) / 255);
}

export function number(value, fallback, min, max) {
    const parsed = Number(value ?? fallback);
    return Number.isFinite(parsed) ? Math.min(max, Math.max(min, parsed)) : fallback;
}

function shaderRenderer(gl) {
    let program, uniforms, source;
    return {
        get pointerSensitive() { return uniforms?.pointer != null; },
        configure(data) {
            const next = data.fragment?.trim() || backgroundSource(data.background);
            if (source === next && program) return;
            if (program) {
                gl.useProgram(null);
                gl.deleteProgram(program);
                program = undefined;
                uniforms = undefined;
            }
            const compiled = link(gl, screenVertex, next);
            const inputs = {
                time: ["u_time", gl.FLOAT], resolution: ["u_resolution", gl.FLOAT_VEC2],
                pointer: ["u_pointer", gl.FLOAT_VEC2], color: ["u_color", gl.FLOAT_VEC3],
                secondary: ["u_secondaryColor", gl.FLOAT_VEC3], intensity: ["u_intensity", gl.FLOAT]
            };
            const active = new Map();
            for (let i = 0; i < gl.getProgramParameter(compiled, gl.ACTIVE_UNIFORMS); i++) {
                const info = gl.getActiveUniform(compiled, i);
                active.set(info.name.replace(/\[0\]$/, ""), info);
            }
            for (const [name, type] of Object.values(inputs)) {
                const info = active.get(name);
                if (info && (info.type !== type || info.name !== name || info.size !== 1)) {
                    gl.deleteProgram(compiled);
                    throw new Error(`Uniform ${name} has an incompatible type. See the shader input table.`);
                }
            }
            uniforms = Object.fromEntries(Object.entries(inputs).map(([key, [name]]) =>
                [key, gl.getUniformLocation(compiled, name)]));
            program = compiled;
            source = next;
        },
        draw({ width, height, time, pointer, settings }) {
            gl.useProgram(program);
            gl.uniform1f(uniforms.time, time);
            gl.uniform2f(uniforms.resolution, width, height);
            gl.uniform2fv(uniforms.pointer, pointer);
            gl.uniform3fv(uniforms.color, settings.color);
            gl.uniform3fv(uniforms.secondary, settings.secondary);
            gl.uniform1f(uniforms.intensity, settings.intensity);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
        },
        dispose() {
            gl.useProgram(null);
            if (program) gl.deleteProgram(program);
        }
    };
}

const fluidFragment = `#version 300 es
precision highp float;
in vec2 v_uv;
uniform sampler2D u_dye;
uniform vec3 u_color, u_secondaryColor;
uniform float u_intensity;
out vec4 color;
void main() {
    float dye = texture(u_dye, v_uv).r;
    float diffusion = smoothstep(0.0, .78, dye);
    vec3 base = u_color * (.43 + .35 * v_uv.y);
    vec3 ink = mix(u_color * .86, u_secondaryColor, .35 + .65 * diffusion);
    color = vec4(mix(base, ink, diffusion * u_intensity), 1.0);
}`;

function sample(field, width, height, x, y) {
    x = Math.max(0, Math.min(width - 1.001, x));
    y = Math.max(0, Math.min(height - 1.001, y));
    const left = Math.floor(x);
    const bottom = Math.floor(y);
    const offset = bottom * width + left;
    const fx = x - left;
    const fy = y - bottom;
    const a = field[offset] * (1 - fx) + field[offset + 1] * fx;
    const b = field[offset + width] * (1 - fx) + field[offset + width + 1] * fx;
    return a * (1 - fy) + b * fy;
}

class FluidField {
    constructor(width, height, previous) {
        this.width = width;
        this.height = height;
        const size = width * height;
        this.u = new Float32Array(size);
        this.v = new Float32Array(size);
        this.dye = new Float32Array(size);
        this.nextU = new Float32Array(size);
        this.nextV = new Float32Array(size);
        this.nextDye = new Float32Array(size);
        this.pressure = new Float32Array(size);
        this.divergence = new Float32Array(size);
        this.pixels = new Uint8Array(size);
        if (previous) this.copy(previous);
    }

    copy(previous) {
        const sx = previous.width / this.width;
        const sy = previous.height / this.height;
        for (let y = 1; y < this.height - 1; y++) {
            for (let x = 1; x < this.width - 1; x++) {
                const at = y * this.width + x;
                this.u[at] = sample(previous.u, previous.width, previous.height, x * sx, y * sy) / sx;
                this.v[at] = sample(previous.v, previous.width, previous.height, x * sx, y * sy) / sy;
                this.dye[at] = sample(previous.dye, previous.width, previous.height, x * sx, y * sy);
            }
        }
    }

    splat({ point, delta }) {
        const radius = Math.max(2, Math.min(this.width, this.height) * .12);
        const [dx, dy] = delta;
        const cx = point[0] * (this.width - 1);
        const cy = point[1] * (this.height - 1);
        for (let y = Math.max(1, Math.floor(cy - radius)); y <= Math.min(this.height - 2, cy + radius); y++) {
            for (let x = Math.max(1, Math.floor(cx - radius)); x <= Math.min(this.width - 2, cx + radius); x++) {
                const at = y * this.width + x;
                const ox = x - cx;
                const oy = y - cy;
                const weight = Math.max(0, 1 - (ox * ox + oy * oy) / (radius * radius));
                this.u[at] += (dx * this.width * 9 - oy * 2.8) * weight;
                this.v[at] += (dy * this.height * 9 + ox * 2.8) * weight;
                this.dye[at] = Math.min(1, this.dye[at] + .93 * weight * weight);
            }
        }
    }

    step(dt, iterations) {
        const { width, height } = this;
        const velocityDecay = Math.exp(-1.7 * dt);
        const inkDecay = Math.exp(-2.1 * dt);
        for (let y = 1; y < height - 1; y++) {
            for (let x = 1; x < width - 1; x++) {
                const at = y * width + x;
                const fromX = x - dt * this.u[at];
                const fromY = y - dt * this.v[at];
                this.nextU[at] = sample(this.u, width, height, fromX, fromY) * velocityDecay;
                this.nextV[at] = sample(this.v, width, height, fromX, fromY) * velocityDecay;
            }
        }
        [this.u, this.nextU] = [this.nextU, this.u];
        [this.v, this.nextV] = [this.nextV, this.v];
        this.project(iterations);
        for (let y = 1; y < height - 1; y++) {
            for (let x = 1; x < width - 1; x++) {
                const at = y * width + x;
                this.nextDye[at] = sample(this.dye, width, height, x - dt * this.u[at], y - dt * this.v[at]) * inkDecay;
            }
        }
        [this.dye, this.nextDye] = [this.nextDye, this.dye];
    }

    project(iterations) {
        // Solve the pressure Poisson equation in place, then remove its gradient from the velocity.
        const { width, height, pressure, divergence, u, v } = this;
        pressure.fill(0);
        for (let y = 1; y < height - 1; y++) {
            for (let x = 1; x < width - 1; x++) {
                const at = y * width + x;
                divergence[at] = .5 * (u[at + 1] - u[at - 1] + v[at + width] - v[at - width]);
            }
        }
        for (let iteration = 0; iteration < iterations; iteration++) {
            for (let y = 1; y < height - 1; y++) {
                for (let x = 1; x < width - 1; x++) {
                    const at = y * width + x;
                    const left = x === 1 ? at : at - 1;
                    const right = x === width - 2 ? at : at + 1;
                    const bottom = y === 1 ? at : at - width;
                    const top = y === height - 2 ? at : at + width;
                    pressure[at] = .25 * (pressure[left] + pressure[right] + pressure[bottom] + pressure[top] - divergence[at]);
                }
            }
        }
        for (let y = 1; y < height - 1; y++) {
            for (let x = 1; x < width - 1; x++) {
                const at = y * width + x;
                const left = x === 1 ? at : at - 1;
                const right = x === width - 2 ? at : at + 1;
                const bottom = y === 1 ? at : at - width;
                const top = y === height - 2 ? at : at + width;
                u[at] -= .5 * (pressure[right] - pressure[left]);
                v[at] -= .5 * (pressure[top] - pressure[bottom]);
            }
        }
    }
}

function fluidRenderer(gl) {
    const program = link(gl, screenVertex, fluidFragment);
    const texture = gl.createTexture();
    const color = gl.getUniformLocation(program, "u_color");
    const secondary = gl.getUniformLocation(program, "u_secondaryColor");
    const intensity = gl.getUniformLocation(program, "u_intensity");
    gl.bindTexture(gl.TEXTURE_2D, texture);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
    gl.pixelStorei(gl.UNPACK_ALIGNMENT, 1);
    let field;
    let previous;
    let unsettled = 0;
    const impulses = [];
    return {
        pointerSensitive: true,
        get animating() { return unsettled > 0; },
        configure() {},
        move(point, event) {
            if (!event.isPrimary) return false;
            const last = event.type === "pointerdown" ? point : previous ?? point;
            const delta = point.map((coordinate, i) => number(coordinate - last[i], 0, -.12, .12));
            if (impulses.length >= 24) impulses.shift();
            impulses.push({ point, delta });
            previous = point;
            return true;
        },
        leave() { previous = undefined; },
        draw({ width, height, elapsed, settings }) {
            const scale = settings.budget.grid / Math.max(width, height);
            const columns = Math.max(16, Math.round(width * scale));
            const rows = Math.max(16, Math.round(height * scale));
            gl.bindTexture(gl.TEXTURE_2D, texture);
            if (field?.width !== columns || field?.height !== rows) {
                field = new FluidField(columns, rows, field);
                gl.texImage2D(gl.TEXTURE_2D, 0, gl.R8, columns, rows, 0, gl.RED, gl.UNSIGNED_BYTE, null);
            }
            if (impulses.length) unsettled = 3;
            for (const impulse of impulses) field.splat(impulse);
            impulses.length = 0;
            if (unsettled > 0 && settings.animate && settings.speed > 0) {
                const dt = Math.min(.05, (elapsed || 1 / 60) * settings.speed);
                field.step(dt, settings.budget.pressureSteps);
                unsettled -= dt;
            }
            for (let i = 0; i < field.pixels.length; i++) field.pixels[i] = Math.round(field.dye[i] * 255);
            gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, columns, rows, gl.RED, gl.UNSIGNED_BYTE, field.pixels);
            gl.useProgram(program);
            gl.uniform3fv(color, settings.color);
            gl.uniform3fv(secondary, settings.secondary);
            gl.uniform1f(intensity, settings.intensity);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
        },
        dispose() {
            gl.useProgram(null);
            gl.deleteProgram(program);
            gl.deleteTexture(texture);
            gl.pixelStorei(gl.UNPACK_ALIGNMENT, 4);
        }
    };
}

function backgroundRenderer(gl) {
    let renderer, fluid;
    return {
        get pointerSensitive() { return renderer?.pointerSensitive; },
        get animating() { return renderer?.animating ?? true; },
        configure(data, settings) {
            const nextFluid = !data.fragment?.trim() && data.background === "Fluid";
            if (!renderer || fluid !== nextFluid) {
                renderer?.dispose();
                renderer = undefined;
                renderer = nextFluid ? fluidRenderer(gl) : shaderRenderer(gl);
                fluid = nextFluid;
            }
            renderer.configure(data, settings);
        },
        move(point, event) { return renderer?.move?.(point, event) ?? true; },
        leave() { renderer?.leave?.(); },
        draw(frame) { renderer.draw(frame); },
        dispose() { renderer?.dispose(); }
    };
}

class GraphicsSurface extends HTMLElement {
    #factory;
    #lifetime;
    #canvasLifetime;
    #resize;
    #intersection;
    #mutations;
    #themeMutations;
    #motion;
    #forcedColors;
    #visible = false;
    #enabled = false;
    #canvas;
    #gl;
    #renderer;
    #settings;
    #dirty = true;
    #frame = 0;
    #previous;
    #time = 0;
    #pointer = [.5, .5];

    mount(factory) {
        if (!this.isConnected || this.#factory) return;
        surfaceStyles ??= createSurfaceStyles();
        const shadow = this.attachShadow({ mode: "open" });
        shadow.adoptedStyleSheets = [surfaceStyles];
        shadow.append(document.createElement("slot"));
        this.#factory = factory;
        this.connectedCallback();
    }

    connectedCallback() {
        if (!this.#factory || this.#lifetime) return;
        this.#lifetime = new AbortController();
        const options = { signal: this.#lifetime.signal, passive: true };
        this.#motion = matchMedia("(prefers-reduced-motion: reduce)");
        this.#forcedColors = matchMedia("(forced-colors: active)");
        const update = () => this.#update();
        this.#motion.addEventListener("change", update, options);
        this.#forcedColors.addEventListener("change", update, options);
        document.addEventListener("visibilitychange", update, options);
        window.addEventListener("resize", update, options);
        this.addEventListener("pointermove", event => this.#move(event), options);
        this.addEventListener("pointerdown", event => this.#move(event), options);
        this.addEventListener("pointerleave", () => this.#renderer?.leave?.(), options);
        this.addEventListener("pointercancel", () => this.#renderer?.leave?.(), options);
        this.addEventListener("pointerup", () => this.#renderer?.leave?.(), options);
        this.#resize = new ResizeObserver(update);
        this.#resize.observe(this);
        this.#intersection = new IntersectionObserver(([entry]) => {
            this.#visible = entry.isIntersecting;
            update();
        });
        this.#intersection.observe(this);
        this.#mutations = new MutationObserver(records => {
            if (records.every(record => record.attributeName === "data-graphics-ready")) return;
            if (this.#canvas && this.#canvas.parentElement !== this) this.#releaseCanvas();
            this.#dirty = true;
            update();
        });
        this.#mutations.observe(this, { attributes: true, childList: true });
        this.#themeMutations = new MutationObserver(update);
        for (let ancestor = this.parentElement; ancestor; ancestor = ancestor.parentElement) {
            this.#themeMutations.observe(ancestor, { attributes: true, attributeFilter: ["style", "class", "data-bzs-motion"] });
        }
        update();
    }

    disconnectedCallback() {
        queueMicrotask(() => {
            if (this.isConnected || !this.#lifetime) return;
            this.#lifetime.abort();
            this.#lifetime = undefined;
            this.#resize.disconnect();
            this.#intersection.disconnect();
            this.#mutations.disconnect();
            this.#themeMutations.disconnect();
            this.#visible = false;
            this.#stop();
            this.#fallback();
            this.#releaseCanvas();
        });
    }

    #update() {
        if (!this.isConnected || !this.#lifetime) return;
        this.#enabled = !this.#motion.matches && !this.#forcedColors.matches && this.dataset.motion !== "off"
            && getComputedStyle(this).getPropertyValue("--bzs-motion-enabled").trim() !== "0";
        if (!this.#enabled) this.#fallback();
        if (this.#canDraw) this.#request();
        else this.#stop();
    }

    get #canDraw() {
        return this.isConnected && this.#enabled && this.#visible && !document.hidden;
    }

    #move(event) {
        if (!this.#canDraw || !this.#renderer?.pointerSensitive) return;
        if (event.target.closest("button,input,textarea,select,a,[contenteditable],[role=button]")) return;
        const rect = this.getBoundingClientRect();
        if (!rect.width || !rect.height) return;
        this.#pointer = [number((event.clientX - rect.left) / rect.width, .5, 0, 1),
            number((rect.bottom - event.clientY) / rect.height, .5, 0, 1)];
        if (this.#renderer.move?.(this.#pointer, event) !== false) this.#request();
    }

    #request = () => {
        if (!this.#frame && this.#canDraw) this.#frame = requestAnimationFrame(this.#draw);
    };

    #stop() {
        cancelAnimationFrame(this.#frame);
        this.#frame = 0;
        this.#previous = undefined;
    }

    #setCanvas(canvas) {
        this.#releaseCanvas();
        this.#canvas = canvas;
        canvas.hidden = false;
        this.#canvasLifetime = new AbortController();
        const options = { signal: this.#canvasLifetime.signal };
        canvas.addEventListener("webglcontextlost", event => {
            event.preventDefault();
            this.#renderer?.dispose();
            this.#renderer = undefined;
            this.#stop();
            this.#fallback(this.dataset.graphicsLost);
        }, options);
        canvas.addEventListener("webglcontextrestored", () => {
            this.#gl = undefined;
            this.#dirty = true;
            this.#update();
        }, options);
    }

    #releaseCanvas() {
        this.#canvasLifetime?.abort();
        this.#renderer?.dispose();
        if (this.#gl && !this.#gl.isContextLost()) {
            this.#gl.getExtension("WEBGL_lose_context")?.loseContext();
        }
        this.#canvas = undefined;
        this.#renderer = undefined;
        this.#gl = undefined;
        this.#dirty = true;
    }

    #fallback(message = "") {
        this.removeAttribute("data-graphics-ready");
        if (this.#canvas?.width) this.#canvas.width = 0;
        if (this.#canvas?.height) this.#canvas.height = 0;
        const status = this.querySelector(":scope > [role=status]");
        if (status && status.textContent !== message) status.textContent = message;
    }

    #draw = now => {
        this.#frame = 0;
        if (!this.#canDraw) return;
        const canvas = this.querySelector(":scope > canvas");
        if (!canvas) return;
        if (canvas !== this.#canvas) this.#setCanvas(canvas);
        if (!canvas.clientWidth || !canvas.clientHeight) return;
        try {
            this.#gl ??= canvas.getContext("webgl2", {
                alpha: false, antialias: false, powerPreference: "low-power",
                // Keep one-off frames available for presentation and for consumers on the next RAF.
                preserveDrawingBuffer: true
            });
        } catch {
            this.#fallback(this.dataset.graphicsUnavailable);
            return;
        }
        const gl = this.#gl;
        if (!gl || gl.isContextLost()) {
            this.#fallback(gl ? this.dataset.graphicsLost : this.dataset.graphicsUnavailable);
            return;
        }

        const data = this.dataset;
        if (this.#dirty) {
            this.#settings = {
                color: colorVector(data.color, "3664c2"), secondary: colorVector(data.secondaryColor, "8edbd4"),
                intensity: number(data.intensity, .7, 0, 1), speed: number(data.speed, 1, 0, 4),
                budget: budgets[data.quality] ?? budgets.Medium, animate: data.animate === "true"
            };
        }
        const settings = this.#settings;
        const continuous = settings.animate && settings.speed > 0;
        if (!this.#dirty && continuous && this.#previous !== undefined && now - this.#previous < 1000 / settings.budget.rate - 1) {
            this.#request();
            return;
        }
        try {
            this.#renderer ??= this.#factory(gl, this, this.#request);
            if (this.#dirty) this.#renderer.configure(data, settings);
            this.#dirty = false;
            const scale = Math.min(settings.budget.scale * window.devicePixelRatio,
                2048 / Math.max(canvas.clientWidth, canvas.clientHeight));
            const width = Math.max(1, Math.round(canvas.clientWidth * scale));
            const height = Math.max(1, Math.round(canvas.clientHeight * scale));
            if (canvas.width !== width) canvas.width = width;
            if (canvas.height !== height) canvas.height = height;
            gl.viewport(0, 0, width, height);
            const elapsed = this.#previous === undefined ? 0 : Math.min(.05, (now - this.#previous) / 1000);
            if (continuous) this.#time += elapsed * settings.speed;
            const painted = this.#renderer.draw({ width, height, time: this.#time, elapsed, pointer: this.#pointer, settings });
            if (painted === false) {
                this.#previous = undefined;
                this.#fallback(data.graphicsTextureUnavailable);
                return;
            }
            const advance = continuous && this.#renderer.animating !== false;
            this.#previous = advance ? now : undefined;
            const status = this.querySelector(":scope > [role=status]");
            if (status?.textContent) status.textContent = "";
            this.setAttribute("data-graphics-ready", "");
            canvas.dispatchEvent(new Event("bzs-optical-frame"));
            if (advance) this.#request();
        } catch (error) {
            this.#previous = undefined;
            const details = String(error.message ?? error).replaceAll("\0", "").trim().slice(0, 2048);
            this.#fallback(`${data.graphicsInvalid}\n${details}`);
        }
    };
}

export function activateGraphics(element, factory) {
    if (!element?.isConnected) return;
    if (!customElements.get("bzs-graphics-surface")) customElements.define("bzs-graphics-surface", GraphicsSurface);
    element.mount(factory);
}

export function activate(element) {
    activateGraphics(element, backgroundRenderer);
}
