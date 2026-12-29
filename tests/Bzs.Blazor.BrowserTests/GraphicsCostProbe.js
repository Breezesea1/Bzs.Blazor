(() => {
    const nextFrame = window.requestAnimationFrame.bind(window);
    const contexts = [];
    const byContext = new WeakMap();
    const byCanvas = new WeakMap();
    const resources = new WeakMap();
    const inducedLosses = new Map();
    let sample;
    document.addEventListener('pointermove', () => {
        if (sample) sample.pointerMoves++;
    }, { capture: true, passive: true });

    const setProperty = CSSStyleDeclaration.prototype.setProperty;
    CSSStyleDeclaration.prototype.setProperty = function (name, ...args) {
        if (sample && name === '--bzs-light-power') sample.lightWrites++;
        return setProperty.call(this, name, ...args);
    };

    window.requestAnimationFrame = function (callback) {
        if (sample) sample.pageFrameRequests++;
        return nextFrame(callback);
    };

    const getContext = HTMLCanvasElement.prototype.getContext;
    HTMLCanvasElement.prototype.getContext = function (kind, ...args) {
        const gl = getContext.call(this, kind, ...args);
        if (!gl || !['webgl', 'webgl2', 'experimental-webgl'].includes(kind) || byContext.has(gl)) return gl;
        const info = {
            id: contexts.length + 1, kind, ref: new WeakRef(gl), handles: {},
            created: 0, deleted: 0, losses: 0, restorations: 0,
        };
        contexts.push(info);
        byContext.set(gl, info);
        byCanvas.set(this, info);
        this.addEventListener('webglcontextlost', () => {
            info.losses++;
            info.handles = {};
        });
        this.addEventListener('webglcontextrestored', () => info.restorations++);
        return gl;
    };

    function monitor(prototype, name, observe) {
        if (!Object.hasOwn(prototype, name)) return;
        const original = prototype[name];
        prototype[name] = function (...args) {
            const result = original.apply(this, args);
            const info = byContext.get(this);
            if (info) observe(info, result, args);
            return result;
        };
    }

    for (const prototype of [WebGLRenderingContext.prototype, WebGL2RenderingContext.prototype]) {
        for (const name of ['drawArrays', 'drawElements', 'drawArraysInstanced', 'drawElementsInstanced', 'drawRangeElements']) {
            monitor(prototype, name, info => {
                if (!sample) return;
                const draws = sample.byRenderer[info.id] ??= [];
                draws.push(performance.now());
                if (window.graphicsCostTraceDraws) performance.mark(`graphics-cost:draw:${info.id}`);
                sample.draws++;
            });
        }
        for (const name of ['texImage2D', 'texSubImage2D']) {
            monitor(prototype, name, () => {
                if (sample) sample.textureUploads++;
            });
        }
        for (const kind of ['Buffer', 'Framebuffer', 'Program', 'Renderbuffer', 'Sampler', 'Shader', 'Texture', 'VertexArray']) {
            monitor(prototype, `create${kind}`, (info, handle) => {
                if (!handle) return;
                resources.set(handle, kind);
                info.handles[kind] = (info.handles[kind] ?? 0) + 1;
                info.created++;
            });
            monitor(prototype, `delete${kind}`, (info, _, [handle]) => {
                if (!resources.delete(handle)) return;
                if (info.handles[kind] > 0) info.handles[kind]--;
                info.deleted++;
            });
        }
    }

    function snapshot() {
        const renderers = contexts.map(({ ref, ...info }) => {
            const gl = ref.deref();
            const live = gl ? !gl.isContextLost() : false;
            return {
                ...info, live, collected: !gl, canvasId: gl?.canvas.id || null, connected: gl?.canvas.isConnected ?? false,
                width: gl?.drawingBufferWidth ?? 0, height: gl?.drawingBufferHeight ?? 0,
                handles: live ? Object.values(info.handles).reduce((total, count) => total + count, 0) : 0,
            };
        });
        return {
            timeOrigin: performance.timeOrigin,
            liveContexts: renderers.filter(renderer => renderer.live).length,
            liveHandles: renderers.reduce((total, renderer) => total + renderer.handles, 0),
            bufferPixels: renderers.reduce((total, renderer) => total + renderer.width * renderer.height, 0),
            renderers,
        };
    }

    function intervals(timestamps) {
        const gaps = timestamps.slice(1).map((time, index) => time - timestamps[index]);
        const elapsedMs = gaps.length ? timestamps.at(-1) - timestamps[0] : 0;
        const sorted = gaps.toSorted((left, right) => left - right);
        const percentile = fraction => sorted[Math.ceil(fraction * sorted.length) - 1] ?? null;
        return {
            count: timestamps.length,
            elapsedMs,
            fps: elapsedMs ? gaps.length * 1000 / elapsedMs : null,
            meanMs: elapsedMs ? elapsedMs / gaps.length : null,
            medianMs: percentile(.5),
            p95Ms: percentile(.95),
            maxMs: sorted.at(-1) ?? null,
            over25ms: gaps.filter(gap => gap > 25).length,
        };
    }

    function record(label, durationMs) {
        if (sample) throw new Error('A graphics sample is already running.');
        return new Promise(resolve => {
            const startedAt = performance.now();
            const marks = [];
            const counters = { pointerMoves: 0, lightWrites: 0, pageFrameRequests: 0, draws: 0, textureUploads: 0, byRenderer: {} };
            performance.mark(`graphics-cost:${label}:start`);
            sample = counters;
            const deadline = setTimeout(finish, durationMs + 2000);
            function finish() {
                clearTimeout(deadline);
                if (sample !== counters) return;
                sample = undefined;
                performance.mark(`graphics-cost:${label}:end`);
                const { byRenderer, ...totals } = counters;
                const renderers = Object.fromEntries(Object.entries(byRenderer).map(([id, frames]) => [id, intervals(frames)]));
                resolve({ label, durationMs: performance.now() - startedAt, ...totals, renderers, frames: intervals(marks) });
            }
            function frame(now) {
                if (sample !== counters) return;
                marks.push(now);
                if (now >= startedAt + durationMs) finish();
                else nextFrame(frame);
            }
            nextFrame(frame);
        });
    }

    window.graphicsCost = {
        sample: record,
        snapshot,
        rendererId: canvas => byCanvas.get(canvas)?.id ?? null,
        changeContext(id, restore) {
            if (restore) {
                // A lost context cannot supply the extension again. Release the test's reference on restoration.
                const extension = inducedLosses.get(id);
                if (!extension) return false;
                inducedLosses.delete(id);
                extension.restoreContext();
                return true;
            }
            const extension = contexts[id - 1]?.ref.deref()?.getExtension('WEBGL_lose_context');
            if (!extension) return false;
            inducedLosses.set(id, extension);
            extension.loseContext();
            return true;
        },
    };
})();
