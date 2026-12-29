import { activateGraphics, link, number } from "../Graphics/BzsShaderSurface.razor.js";

const vertex = `#version 300 es
precision highp float;
layout(location = 0) in vec4 a_particle;
uniform float u_time, u_pixelRatio;
uniform int u_presentation;
out float v_opacity;

void main() {
    vec2 position = a_particle.xy;
    float phase = 6.2831853 * a_particle.w;
    float size = mix(2.0, 4.5, a_particle.z);
    v_opacity = mix(.43, .94, a_particle.w);

    if (u_presentation == 1) {
        float depth = fract(a_particle.z - u_time * .17);
        position = .5 + (position - .5) / (.38 + depth * 1.12);
        size = mix(5.9, 2.0, depth);
        v_opacity = .92 * smoothstep(0.0, .14, depth) * (1.0 - smoothstep(.76, 1.0, depth));
    } else if (u_presentation == 2) {
        position += .0038 * vec2(sin(phase + u_time * 2.4), cos(phase + u_time * 1.7));
        size = mix(2.7, 5.0, a_particle.z);
        v_opacity = mix(.75, 1.0, .5 + .5 * sin(phase + u_time * 2.1));
    } else {
        position = fract(position + vec2(u_time * (.024 + .027 * a_particle.z),
                         .042 * (sin(phase + u_time * .9) - sin(phase))));
        vec2 edge = min(position, 1.0 - position);
        v_opacity *= smoothstep(0.0, .035, min(edge.x, edge.y));
    }

    gl_Position = vec4(2.0 * position - 1.0, 0.0, 1.0);
    gl_PointSize = size * u_pixelRatio;
}`;

const fragment = `#version 300 es
precision mediump float;
uniform vec3 u_color;
in float v_opacity;
out vec4 color;
void main() {
    float circle = 1.0 - smoothstep(.19, .5, length(gl_PointCoord - .5));
    color = vec4(u_color, v_opacity * circle);
}`;

const presentations = ["Particles", "Stars", "Text"];
const maximumCounts = { Low: 900, Medium: 1800, High: 4000 };
let labelStyles;

function randomField() {
    let seed = 702191;
    return () => {
        seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0;
        return seed / 4294967296;
    };
}

function rasterizeText(root, text, width, height) {
    if (!text || text.length > 120) return null;

    // Keep the glyph mask bounded independently from the drawing buffer resolution.
    const scale = Math.min(1, 768 / width, 320 / height);
    const mask = root.ownerDocument.createElement("canvas");
    mask.width = Math.max(1, Math.round(width * scale));
    mask.height = Math.max(1, Math.round(height * scale));
    const context = mask.getContext("2d", { willReadFrequently: true });
    if (!context) return null;

    try {
        const initialSize = mask.height * .49;
        const direction = getComputedStyle(root).direction;
        context.direction = direction === "rtl" ? "rtl" : "ltr";
        context.textAlign = "center";
        context.textBaseline = "alphabetic";
        context.fillStyle = "#fff";
        context.font = "700 " + initialSize + "px system-ui, sans-serif";
        const measured = context.measureText(text);
        const size = Math.min(initialSize, initialSize * mask.width * .8 / Math.max(1, measured.width));
        if (size < 10) return null;
        context.font = "700 " + size + "px system-ui, sans-serif";
        const glyph = context.measureText(text);
        const baseline = .42 * mask.height + (glyph.actualBoundingBoxAscent - glyph.actualBoundingBoxDescent) / 2;
        context.fillText(text, mask.width / 2, baseline);

        const { data } = context.getImageData(0, 0, mask.width, mask.height);
        const points = [];
        for (let y = 0; y < mask.height; y += 2) {
            for (let x = 0; x < mask.width; x += 2) {
                if (data[(y * mask.width + x) * 4 + 3] > 127) {
                    points.push([(x + .5) / mask.width, 1 - (y + .5) / mask.height]);
                }
            }
        }
        return points;
    } finally {
        mask.width = mask.height = 0;
    }
}

function buildField(count, points) {
    const length = points ? Math.min(count, points.length) : count;
    const vertices = new Float32Array(length * 4);
    const random = randomField();
    // A stratified sample covers every row of a glyph even when the count is low.
    const stride = points ? points.length / length : 0;
    for (let index = 0; index < length; index++) {
        const point = points?.[Math.floor((index + random()) * stride)];
        vertices.set([point?.[0] ?? random(), point?.[1] ?? random(), random(), random()], index * 4);
    }
    return vertices;
}

function particleRenderer(gl, root) {
    const program = link(gl, vertex, fragment);
    const buffer = gl.createBuffer();
    const array = gl.createVertexArray();
    gl.bindVertexArray(array);
    gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
    gl.enableVertexAttribArray(0);
    gl.vertexAttribPointer(0, 4, gl.FLOAT, false, 0, 0);
    gl.bindVertexArray(null);

    const presentationUniform = gl.getUniformLocation(program, "u_presentation");
    const timeUniform = gl.getUniformLocation(program, "u_time");
    const pixelRatioUniform = gl.getUniformLocation(program, "u_pixelRatio");
    const colorUniform = gl.getUniformLocation(program, "u_color");
    let presentation, text, count, hasText, visibleParticles = 0;
    let bufferDirty = true, rasterDirty = true, points, rasterWidth, rasterHeight;

    return {
        get animating() { return visibleParticles > 0; },
        configure(data) {
            const nextPresentation = Math.max(0, presentations.indexOf(data.particlePresentation));
            const suppliedText = nextPresentation === 2 ? data.particleText?.trim() ?? "" : "";
            const nextText = suppliedText.replace(/\s+/gu, " ");
            const cap = maximumCounts[data.quality] ?? maximumCounts.Medium;
            const nextCount = Math.round(number(data.particleCount, Math.min(cap, 900), 32, cap));
            rasterDirty ||= nextPresentation !== presentation || nextText !== text;
            bufferDirty ||= rasterDirty || nextCount !== count;
            presentation = nextPresentation;
            text = nextText;
            hasText = suppliedText.length > 0;
            count = nextCount;
        },
        draw({ width, height, time, settings }) {
            const textMode = presentation === 2;
            if (rasterDirty || (textMode && (width !== rasterWidth || height !== rasterHeight))) {
                points = textMode && text ? rasterizeText(root, text, width, height) : undefined;
                rasterWidth = width;
                rasterHeight = height;
                rasterDirty = false;
                bufferDirty = true;
            }

            if (bufferDirty) {
                const vertices = !textMode || points?.length ? buildField(count, points) : new Float32Array();
                gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
                gl.bufferData(gl.ARRAY_BUFFER, vertices, gl.STATIC_DRAW);
                visibleParticles = vertices.length / 4;
                bufferDirty = false;
            }
            if (hasText && !visibleParticles) return false;

            gl.clearColor(...settings.secondary, 1);
            gl.clear(gl.COLOR_BUFFER_BIT);
            gl.enable(gl.BLEND);
            gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA);
            gl.useProgram(program);
            gl.uniform1i(presentationUniform, presentation);
            gl.uniform1f(timeUniform, time);
            gl.uniform1f(pixelRatioUniform, width / gl.canvas.clientWidth);
            gl.uniform3fv(colorUniform, settings.color);
            gl.bindVertexArray(array);
            gl.drawArrays(gl.POINTS, 0, visibleParticles);
        },
        dispose() {
            points = undefined;
            gl.bindVertexArray(null);
            gl.bindBuffer(gl.ARRAY_BUFFER, null);
            gl.useProgram(null);
            gl.deleteVertexArray(array);
            gl.deleteBuffer(buffer);
            gl.deleteProgram(program);
        }
    };
}

export function activate(element) {
    activateGraphics(element, particleRenderer);
    const shadow = element?.shadowRoot;
    if (!shadow) return;
    if (!labelStyles) {
        labelStyles = new CSSStyleSheet();
        labelStyles.replaceSync(`
            :host { color: var(--bzs-text, #172033); }
            ::slotted(.bzs-particle-label) {
                margin: 0;
                padding: 1rem;
                font-size: 1.5rem;
                font-weight: 700;
                overflow-wrap: anywhere;
            }
            :host([data-graphics-ready]) ::slotted(.bzs-particle-label) {
                clip-path: inset(50%);
                pointer-events: none;
            }
        `);
    }
    if (!shadow.adoptedStyleSheets.includes(labelStyles)) {
        shadow.adoptedStyleSheets = [...shadow.adoptedStyleSheets, labelStyles];
    }
}
