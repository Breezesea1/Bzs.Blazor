import { activateGraphics, link, number } from "../Graphics/BzsShaderSurface.razor.js";

const vertex = `#version 300 es
out vec2 v_uv;
void main() {
    v_uv = vec2((gl_VertexID << 1) & 2, gl_VertexID & 2);
    gl_Position = vec4(v_uv * 2.0 - 1.0, 0.0, 1.0);
}`;

const fragment = `#version 300 es
precision highp float;
in vec2 v_uv;
uniform sampler2D u_source;
uniform vec2 u_light, u_size;
uniform float u_strength, u_time;
uniform int u_treatment;
out vec4 color;

void main() {
    float aspect = u_size.x / u_size.y;
    vec2 radii = vec2(min(.448, .62 / aspect), min(.435, .46 * aspect));
    vec2 dome = (v_uv - .5) / radii;
    if (u_treatment == 0) {
        // Slightly asymmetric thickness, with a slow travelling ripple.
        dome += vec2(.08 * dome.y, .06 * dome.x * dome.x);
    }
    float radius = length(dome);
    float edgeWidth = max(.004, fwidth(radius) * 1.6);
    if (radius >= 1.0 || u_strength == 0.0) {
        color = vec4(texture(u_source, v_uv).rgb, 1.0);
        return;
    }

    vec2 slope = dome * .88;
    if (u_treatment == 0) {
        float wave = sin(dot(dome, vec2(3.2, 5.4)) - u_time * 1.25);
        slope += vec2(.016, .026) * wave * (1.0 - dot(dome, dome));
    }
    vec3 normal = vec3(slope, sqrt(1.0 - dot(slope, slope)));
    vec3 viewRay = vec3(0.0, 0.0, -1.0);
    vec3 transmitted = refract(viewRay, normal, 1.0 / 1.49);
    // Shorten the ray at the bevel as the glass thins toward the edge.
    float thickness = (u_treatment == 1 ? 1.76 : 1.68) - .68 * radius * radius;
    vec2 travel = (transmitted.xy / -transmitted.z) * radii * (u_strength * thickness);
    vec2 sampleAt = v_uv + travel;
    vec3 material = texture(u_source, sampleAt).rgb;
    float grazing = pow(1.0 - normal.z, 1.7);

    if (u_treatment == 0 || u_treatment == 2) {
        float dispersion = u_treatment == 2 ? .13 : .031;
        vec2 spread = travel * dispersion * smoothstep(.3, 1.0, radius);
        vec3 warmer = texture(u_source, sampleAt - spread).rgb;
        vec3 cooler = texture(u_source, sampleAt + spread).rgb;
        vec3 spectrum = vec3(warmer.r, material.g, cooler.b);
        // Transmitted detail stays clear in the center and softens through the bevel.
        float softness = (u_treatment == 0 ? .72 : .25) * smoothstep(.55, 1.0, radius);
        material = mix(spectrum, (warmer + 2.0 * material + cooler) * .25, softness);
    } else if (u_treatment >= 3) {
        vec2 bounce = reflect(viewRay, normal).xy * radii;
        vec3 reflected = texture(u_source, vec2(1.0 - sampleAt.x, sampleAt.y) + .17 * bounce).rgb;
        if (u_treatment == 3) {
            material = mix(material, reflected, u_strength * (.28 + 1.18 * grazing));
        } else {
            float grainPhase = dome.y * 220.0 + 8.0 * sin(dome.x * 5.0 + dome.y * 7.0);
            float phasePerPixel = 220.0 / (radii.y * u_size.y);
            float grain = sin(grainPhase) * (1.0 - smoothstep(1.4, 3.1, phasePerPixel));
            float luma = dot(reflected, vec3(.2126, .7152, .0722));
            vec3 metal = vec3(.14, .155, .19) + vec3(luma * .58 + grain * .017);
            material = mix(material, metal, u_strength);
        }
    }

    vec2 drift = .075 * vec2(sin(u_time * .63), sin(u_time * .41));
    vec2 light = (u_light - .5) * vec2(1.65, 1.45) + vec2(-.16, .15) + drift;
    vec2 direction = light / max(.14, length(light));
    float facing = dot(normal.xy, direction);
    float bevel = smoothstep(.59, 1.0, radius);
    float brightArc = bevel * pow(max(facing, 0.0), 3.0);
    float farArc = bevel * pow(max(-facing, 0.0), 4.0);
    float alignment = max(dot(normal, normalize(vec3(light * 1.7, .86))), 0.0);
    float sheen = pow(alignment, 9.0);
    float glint = pow(alignment, 58.0);
    material *= 1.0 - u_strength * (.09 * grazing + .36 * farArc);
    float reflection = .10 * sheen + .40 * glint + .83 * brightArc;
    material = mix(material, vec3(.985, .99, 1.0), reflection * u_strength);
    material += vec3(.095, .125, .195) * farArc * u_strength;

    float coverage = 1.0 - smoothstep(1.0 - edgeWidth, 1.0, radius);
    if (coverage < 1.0) {
        material = mix(texture(u_source, v_uv).rgb, material, coverage);
    }
    color = vec4(material, 1.0);
}`;

const treatments = ["LiquidGlass", "Lens", "Dispersion", "Reflection", "Metallic"];
const maxTextureSide = 2048;
let lensStyles;

function lensRenderer(gl, root, invalidate) {
    const program = link(gl, vertex, fragment);
    const strengthUniform = gl.getUniformLocation(program, "u_strength");
    const timeUniform = gl.getUniformLocation(program, "u_time");
    const lightUniform = gl.getUniformLocation(program, "u_light");
    const sizeUniform = gl.getUniformLocation(program, "u_size");
    const treatmentUniform = gl.getUniformLocation(program, "u_treatment");
    const textureLimit = Math.min(maxTextureSide, gl.getParameter(gl.MAX_TEXTURE_SIZE));
    const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
    const forcedColors = matchMedia("(forced-colors: active)");
    const reducedTransparency = matchMedia("(prefers-reduced-transparency: reduce)");
    reducedTransparency.addEventListener("change", invalidate);
    let sourceId, source, sourceEvents, sourceLost, texture, staging;
    let textureWidth = 0, textureHeight = 0;
    let ready = false, deferredCapture = false;
    let treatment = 0, strength = .7, lightX = .3, lightY = .25;

    function clearTexture() {
        if (texture) gl.deleteTexture(texture);
        texture = undefined;
        textureWidth = textureHeight = 0;
        ready = false;
    }

    function capture() {
        ready = false;
        deferredCapture = false;
        if (!source?.isConnected || sourceLost || !source.width || !source.height || gl.isContextLost()) {
            clearTexture();
            return;
        }

        let frame = source;
        const scale = Math.min(1, textureLimit / Math.max(source.width, source.height));
        try {
            if (scale < 1) {
                staging ??= root.ownerDocument.createElement("canvas");
                const width = Math.max(1, Math.round(source.width * scale));
                const height = Math.max(1, Math.round(source.height * scale));
                if (staging.width !== width) staging.width = width;
                if (staging.height !== height) staging.height = height;
                const context = staging.getContext("2d");
                if (!context) return;
                context.globalCompositeOperation = "copy";
                context.drawImage(source, 0, 0, width, height);
                frame = staging;
            }
            if (!texture) {
                texture = gl.createTexture();
                gl.bindTexture(gl.TEXTURE_2D, texture);
                gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
                gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
                gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
                gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
            } else {
                gl.bindTexture(gl.TEXTURE_2D, texture);
            }
            gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true);
            if (textureWidth === frame.width && textureHeight === frame.height) {
                gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, gl.RGBA, gl.UNSIGNED_BYTE, frame);
            } else {
                gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, frame);
                textureWidth = frame.width;
                textureHeight = frame.height;
            }
            ready = true;
        } catch {
            clearTexture();
            if (staging) staging.width = staging.height = 0;
        } finally {
            gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false);
        }
    }

    function publish() {
        if (!root.isConnected || root.ownerDocument.hidden || (!gl.canvas.width && (
            reducedMotion.matches || forcedColors.matches || root.dataset.motion === "off" ||
            getComputedStyle(root).getPropertyValue("--bzs-motion-enabled").trim() === "0"))) {
            deferredCapture = true;
            return;
        }
        // Copy while the producer's drawing buffer is available, including non-preserved WebGL buffers.
        capture();
        invalidate();
    }

    function replaceSource(next) {
        sourceEvents?.abort();
        sourceEvents = undefined;
        dimensions.disconnect();
        clearTexture();
        if (staging) staging.width = staging.height = 0;
        source = next;
        sourceLost = false;
        deferredCapture = false;
        if (!source) return;

        sourceEvents = new AbortController();
        const options = { signal: sourceEvents.signal };
        const lose = () => {
            sourceLost = true;
            clearTexture();
            invalidate();
        };
        const restore = () => { sourceLost = false; };
        source.addEventListener("bzs-optical-frame", publish, options);
        source.addEventListener("webglcontextlost", lose, options);
        // A producer can publish its only restored frame during this event.
        const restoreOptions = { ...options, capture: true };
        source.addEventListener("webglcontextrestored", restore, restoreOptions);
        source.addEventListener("contextlost", lose, options);
        source.addEventListener("contextrestored", restore, restoreOptions);
        dimensions.observe(source, { attributes: true, attributeFilter: ["width", "height"] });
        capture();
    }

    function findSource() {
        const element = sourceId ? root.ownerDocument.getElementById(sourceId) : null;
        const next = element instanceof HTMLCanvasElement && element !== gl.canvas ? element : undefined;
        if (next !== source) {
            replaceSource(next);
            invalidate();
        }
    }

    const sources = new MutationObserver(findSource);
    const dimensions = new MutationObserver(() => {
        if (!source?.width || !source.height) {
            clearTexture();
            invalidate();
        }
    });

    return {
        get animating() {
            return treatment !== 1 && treatment !== 2 && strength > 0 && !reducedTransparency.matches;
        },
        configure(data, settings) {
            treatment = Math.max(0, treatments.indexOf(data.treatment));
            strength = settings.intensity;
            lightX = number(data.lightX, .3, 0, 1);
            lightY = number(data.lightY, .25, 0, 1);
            const nextId = data.lensSource?.trim() ?? "";
            if (nextId === sourceId) return;
            sourceId = nextId;
            sources.disconnect();
            findSource();
            if (sourceId) {
                sources.observe(root.ownerDocument.documentElement, {
                    subtree: true, childList: true, attributes: true, attributeFilter: ["id"]
                });
            }
        },
        draw({ width, height, time }) {
            if (deferredCapture) capture();
            if (!ready) return false;
            gl.useProgram(program);
            gl.bindTexture(gl.TEXTURE_2D, texture);
            gl.uniform1i(treatmentUniform, treatment);
            gl.uniform1f(strengthUniform, reducedTransparency.matches ? 0 : strength);
            gl.uniform1f(timeUniform, time);
            gl.uniform2f(lightUniform, lightX, 1 - lightY);
            gl.uniform2f(sizeUniform, width, height);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
        },
        dispose() {
            reducedTransparency.removeEventListener("change", invalidate);
            sources.disconnect();
            replaceSource(undefined);
            gl.useProgram(null);
            gl.deleteProgram(program);
        }
    };
}

export function activate(element) {
    activateGraphics(element, lensRenderer);
    const shadow = element?.shadowRoot;
    if (!shadow) return;
    if (!lensStyles) {
        lensStyles = new CSSStyleSheet();
        lensStyles.replaceSync(":host { color: var(--bzs-text, #172033); }");
    }
    if (!shadow.adoptedStyleSheets.includes(lensStyles)) {
        shadow.adoptedStyleSheets = [...shadow.adoptedStyleSheets, lensStyles];
    }
}
