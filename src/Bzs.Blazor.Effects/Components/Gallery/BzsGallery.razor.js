import { activateGraphics, link } from "../Graphics/BzsShaderSurface.razor.js";

const vertex = `#version 300 es
precision highp float;
uniform float side, aspect, clock;
out vec2 uv;
void main() {
    vec2 corner = vec2(gl_VertexID & 1, gl_VertexID >> 1);
    uv = vec2(corner.x, 1.0 - corner.y);
    vec2 local = (corner - .5) * vec2(1.2, 1.0);
    float yaw = -.76 * side + .09 * sin(clock);
    float depth = 2.0 + abs(side) * .56 - local.x * sin(yaw);
    float x = local.x * cos(yaw) + 1.07 * side;
    float y = local.y + .035 * sin(clock + side);
    float scale = min(1.0, aspect / 1.78);
    gl_Position = vec4(x * 2.06 * scale / aspect, y * 2.06 * scale, 0.0, depth);
}`;

const fragment = `#version 300 es
precision highp float;
uniform sampler2D card;
uniform float side;
in vec2 uv;
out vec4 color;
void main() {
    color = vec4(texture(card, uv).rgb * (1.0 - .32 * abs(side)), 1.0);
}`;

function galleryRenderer(gl, surface) {
    const program = link(gl, vertex, fragment);
    const side = gl.getUniformLocation(program, "side");
    const aspect = gl.getUniformLocation(program, "aspect");
    const clock = gl.getUniformLocation(program, "clock");
    const paper = document.createElement("canvas");
    const ctx = paper.getContext("2d");
    const cards = new Map();

    function paint(position, label, index, size) {
        const previous = cards.get(position);
        if (previous?.label === label && previous.index === index && previous.size === size) return;
        paper.width = size;
        paper.height = Math.round(size / 1.2);
        const hue = index * 137.5 + 195;
        const sky = ctx.createLinearGradient(0, 0, size, paper.height);
        sky.addColorStop(0, `hsl(${hue} 62% 27%)`);
        sky.addColorStop(1, `hsl(${hue + 50} 72% 62%)`);
        ctx.fillStyle = sky;
        ctx.fillRect(0, 0, size, paper.height);
        ctx.fillStyle = "#ffffff38";
        for (let i = 0; i < 6; i++) {
            ctx.beginPath();
            ctx.arc(size * (.1 + i * .15), size * (.31 + .12 * Math.sin(index + i)), size * .11, 0, 2 * Math.PI);
            ctx.fill();
        }
        ctx.fillStyle = "#10192b";
        ctx.fillRect(0, size * .57, size, size * .27);
        ctx.fillStyle = "#ffffff";
        ctx.font = `600 ${size * .077}px system-ui`;
        ctx.textAlign = "center";
        ctx.textBaseline = "middle";
        ctx.direction = getComputedStyle(surface).direction;
        ctx.fillText(label, size / 2, size * .7, size * .91);

        const texture = previous?.texture ?? gl.createTexture();
        gl.bindTexture(gl.TEXTURE_2D, texture);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
        gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, paper);
        cards.set(position, { texture, label, index, size });
    }

    return {
        configure(data) {
            const count = Number(data.count);
            const index = Number(data.index);
            const direction = getComputedStyle(surface).direction === "rtl" ? -1 : 1;
            const size = { Low: 256, Medium: 512, High: 1024 }[data.quality] ?? 512;
            if (count > 1) {
                paint(-direction, data.before, (index + count - 1) % count, size);
                paint(direction, data.after, (index + 1) % count, size);
            } else {
                for (const [position, card] of cards) {
                    if (position === 0) continue;
                    gl.deleteTexture(card.texture);
                    cards.delete(position);
                }
            }
            paint(0, data.current, index, size);
        },
        draw({ width, height, time }) {
            gl.clearColor(.035, .065, .12, 1);
            gl.clear(gl.COLOR_BUFFER_BIT);
            gl.useProgram(program);
            gl.uniform1f(aspect, width / height);
            gl.uniform1f(clock, time);
            for (const position of [-1, 1, 0]) {
                const card = cards.get(position);
                if (!card) continue;
                gl.bindTexture(gl.TEXTURE_2D, card.texture);
                gl.uniform1f(side, position);
                gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
            }
        },
        dispose() {
            for (const card of cards.values()) gl.deleteTexture(card.texture);
            paper.width = paper.height = 0;
            gl.useProgram(null);
            gl.deleteProgram(program);
        }
    };
}

export function activate(element) {
    activateGraphics(element, galleryRenderer);
}
