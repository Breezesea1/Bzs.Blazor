import { activateGraphics, link, number } from "./BzsShaderSurface.razor.js";

const cubeVertex = `#version 300 es
precision highp float;
layout(location = 0) in vec3 a_position;
layout(location = 1) in vec2 a_uv;
layout(location = 2) in vec3 a_normal;
uniform vec2 u_rotation;
uniform float u_aspect;
out vec2 v_uv;
out float v_light;
vec3 rotate(vec3 p) {
    float sy = sin(u_rotation.y), cy = cos(u_rotation.y);
    float sx = sin(u_rotation.x), cx = cos(u_rotation.x);
    vec3 yaw = vec3(cy * p.x + sy * p.z, p.y, cy * p.z - sy * p.x);
    return vec3(yaw.x, cx * yaw.y - sx * yaw.z, sx * yaw.y + cx * yaw.z);
}
void main() {
    vec3 view = rotate(a_position) - vec3(0.0, 0.0, 4.65);
    float focal = 1.82 * min(1.0, u_aspect);
    gl_Position = vec4(view.x * focal / u_aspect, view.y * focal,
                       -1.002 * view.z - .2002, -view.z);
    v_uv = a_uv;
    v_light = .46 + .54 * max(0.0, dot(rotate(a_normal), normalize(vec3(-.28, .64, 1.0))));
}`;

const cubeFragment = `#version 300 es
precision highp float;
uniform sampler2D u_texture;
in vec2 v_uv;
in float v_light;
out vec4 color;
void main() {
    vec3 texel = texture(u_texture, v_uv).rgb;
    float edge = min(min(v_uv.x, 1.0 - v_uv.x), min(v_uv.y, 1.0 - v_uv.y));
    float bevel = mix(.67, 1.0, smoothstep(0.0, .035, edge));
    color = vec4(texel * v_light * bevel, 1.0);
}`;

function cubeGeometry(gl) {
    const faces = [
        { normal: [0, 0, 1], points: [[-1, -1, 1], [1, -1, 1], [1, 1, 1], [-1, 1, 1]] },
        { normal: [0, 0, -1], points: [[1, -1, -1], [-1, -1, -1], [-1, 1, -1], [1, 1, -1]] },
        { normal: [1, 0, 0], points: [[1, -1, 1], [1, -1, -1], [1, 1, -1], [1, 1, 1]] },
        { normal: [-1, 0, 0], points: [[-1, -1, -1], [-1, -1, 1], [-1, 1, 1], [-1, 1, -1]] },
        { normal: [0, 1, 0], points: [[-1, 1, 1], [1, 1, 1], [1, 1, -1], [-1, 1, -1]] },
        { normal: [0, -1, 0], points: [[-1, -1, -1], [1, -1, -1], [1, -1, 1], [-1, -1, 1]] }
    ];
    const uv = [[0, 0], [1, 0], [1, 1], [0, 1]];
    const vertices = faces.flatMap(({ normal, points }) => points.flatMap((point, i) => [...point, ...uv[i], ...normal]));
    const indices = faces.flatMap((_, i) => [0, 1, 2, 0, 2, 3].map(index => i * 4 + index));
    const array = gl.createVertexArray();
    const verticesBuffer = gl.createBuffer();
    const indicesBuffer = gl.createBuffer();
    gl.bindVertexArray(array);
    gl.bindBuffer(gl.ARRAY_BUFFER, verticesBuffer);
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(vertices), gl.STATIC_DRAW);
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, indicesBuffer);
    gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, new Uint16Array(indices), gl.STATIC_DRAW);
    for (const [location, size, offset] of [[0, 3, 0], [1, 2, 12], [2, 3, 20]]) {
        gl.enableVertexAttribArray(location);
        gl.vertexAttribPointer(location, size, gl.FLOAT, false, 32, offset);
    }
    gl.bindVertexArray(null);
    return {
        draw() {
            gl.bindVertexArray(array);
            gl.drawElements(gl.TRIANGLES, indices.length, gl.UNSIGNED_SHORT, 0);
        },
        dispose() {
            gl.bindVertexArray(null);
            gl.deleteVertexArray(array);
            gl.deleteBuffer(verticesBuffer);
            gl.deleteBuffer(indicesBuffer);
        }
    };
}

function localPattern(canvas, time) {
    const ctx = canvas.getContext("2d");
    ctx.fillStyle = "#20395a";
    ctx.fillRect(0, 0, 128, 128);
    ctx.fillStyle = "#3db8a6";
    for (let row = 0; row < 8; row++) {
        const drift = row % 2 ? time * 22 : -time * 22;
        const offset = ((drift % 32) + 32) % 32;
        for (let x = offset - 32; x < 128; x += 32) ctx.fillRect(x, row * 16 + 4, 18, 7);
    }
    ctx.beginPath();
    ctx.arc(64 + 16 * Math.sin(time), 64 + 13 * Math.cos(time * 1.3), 19, 0, 2 * Math.PI);
    ctx.fillStyle = "#ffcf81";
    ctx.fill();
    ctx.strokeStyle = "#121e38";
    ctx.lineWidth = 3;
    ctx.stroke();
}

function cubeRenderer(gl, root, invalidate) {
    const program = link(gl, cubeVertex, cubeFragment);
    const mesh = cubeGeometry(gl);
    const rotation = gl.getUniformLocation(program, "u_rotation");
    const aspect = gl.getUniformLocation(program, "u_aspect");
    const textureLimit = gl.getParameter(gl.MAX_TEXTURE_SIZE);
    let id = "", canvas, local, sourceLifetime, texture, textureWidth, textureHeight;
    let sourceState = "ready", stale = true, localTime;
    let pitch = 18, yaw = 28, pitchOffset = 0, yawOffset = 0, interactive = true, drag;
    const sources = new MutationObserver(findSource);
    const dimensions = new MutationObserver(() => markStale());

    function markStale() {
        stale = true;
        invalidate();
    }

    function hasTextureDimensions(source) {
        return source?.width > 0 && source.height > 0 && Math.max(source.width, source.height) <= textureLimit;
    }

    function replaceSource(next) {
        sourceLifetime?.abort();
        dimensions.disconnect();
        if (texture) gl.deleteTexture(texture);
        texture = undefined;
        textureWidth = textureHeight = undefined;
        canvas = next;
        sourceState = "ready";
        stale = true;
        if (!canvas) return;
        sourceLifetime = new AbortController();
        const options = { signal: sourceLifetime.signal };
        const lose = () => {
            sourceState = "lost";
            markStale();
        };
        const restore = () => { sourceState = "awaitingFrame"; };
        canvas.addEventListener("webglcontextlost", lose, options);
        canvas.addEventListener("webglcontextrestored", restore, options);
        canvas.addEventListener("contextlost", lose, options);
        canvas.addEventListener("contextrestored", restore, options);
        canvas.addEventListener("bzs-optical-frame", () => {
            if (sourceState === "lost") return;
            if (hasTextureDimensions(canvas)) sourceState = "ready";
            markStale();
        }, options);
        dimensions.observe(canvas, { attributes: true, attributeFilter: ["width", "height"] });
    }

    function findSource() {
        const element = document.getElementById(id);
        const next = element instanceof HTMLCanvasElement && element !== gl.canvas ? element : undefined;
        if (next === canvas) return;
        replaceSource(next);
        invalidate();
    }

    function upload(time) {
        if (!id) {
            if (!local) {
                local = root.ownerDocument.createElement("canvas");
                local.width = local.height = 128;
            }
            if (time !== localTime) {
                localPattern(local, time);
                localTime = time;
                stale = true;
            }
        }
        const source = id ? canvas : local;
        if (sourceState !== "ready" || !hasTextureDimensions(source)) return false;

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
        if (!stale) return true;

        gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true);
        try {
            if (textureWidth === source.width && textureHeight === source.height) {
                gl.texSubImage2D(gl.TEXTURE_2D, 0, 0, 0, gl.RGBA, gl.UNSIGNED_BYTE, source);
            } else {
                gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, source);
                textureWidth = source.width;
                textureHeight = source.height;
            }
            stale = false;
        } finally {
            gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false);
        }
        return true;
    }

    return {
        get pointerSensitive() { return interactive; },
        get animating() { return !id; },
        configure(data) {
            const nextPitch = number(data.rotationX, 18, -3600, 3600);
            const nextYaw = number(data.rotationY, 28, -3600, 3600);
            if (nextPitch !== pitch) pitchOffset = 0;
            if (nextYaw !== yaw) yawOffset = 0;
            pitch = nextPitch;
            yaw = nextYaw;
            interactive = data.interactive === "true";
            if (!interactive) drag = undefined;
            const nextId = data.textureSource?.trim() ?? "";
            if (id !== nextId) {
                id = nextId;
                replaceSource(undefined);
                sources.disconnect();
                if (id) {
                    findSource();
                    sources.observe(document.documentElement, { subtree: true, childList: true, attributes: true, attributeFilter: ["id"] });
                }
            }
        },
        move(point, event) {
            if (!event.isPrimary) return false;
            if (event.type === "pointerdown" && event.button === 0) {
                drag = { id: event.pointerId, point };
                return false;
            }
            if (drag?.id !== event.pointerId || !event.buttons) return false;
            yawOffset = (yawOffset + (point[0] - drag.point[0]) * 230) % 360;
            pitchOffset = number(pitchOffset + (drag.point[1] - point[1]) * 160, 0, -80, 80);
            drag.point = point;
            return true;
        },
        leave() { drag = undefined; },
        draw({ width, height, time }) {
            if (!upload(time)) return false;
            gl.enable(gl.DEPTH_TEST);
            gl.enable(gl.CULL_FACE);
            gl.clearColor(.04, .07, .125, 1);
            gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
            gl.useProgram(program);
            const radians = Math.PI / 180;
            gl.uniform2f(rotation, (pitch + pitchOffset) * radians, (yaw + yawOffset) * radians);
            gl.uniform1f(aspect, width / height);
            mesh.draw();
        },
        dispose() {
            sources.disconnect();
            replaceSource(undefined);
            if (local) local.width = local.height = 0;
            mesh.dispose();
            gl.useProgram(null);
            gl.deleteProgram(program);
        }
    };
}

export function activate(element) {
    activateGraphics(element, cubeRenderer);
}
