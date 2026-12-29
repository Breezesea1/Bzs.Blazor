using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

/// <summary>Delays real Interactive Server messages on a single test page, without relaying or closing the transport.</summary>
internal sealed class RenderGate(IPage page)
{
    public Task InstallAsync() => page.AddInitScriptAsync(
        """
        (() => {
            const gate = window.renderGate = { replies: null, requests: null, hasRender: false };
            window.WebSocket = class extends WebSocket {
                constructor(...args) {
                    super(...args);
                    const url = new URL(this.url);
                    if (url.host !== location.host || url.pathname !== '/_blazor') return;
                    this.addEventListener('message', event => {
                        if (!gate.replies) return;
                        event.stopImmediatePropagation();
                        const { data, origin } = event;
                        gate.replies.push(() => this.dispatchEvent(new MessageEvent('message', { data, origin })));
                        const text = typeof data === 'string' ? data : new TextDecoder().decode(data);
                        if (text.includes('JS.RenderBatch')) gate.hasRender = true;
                    }, true);
                    this.send = data => {
                        if (gate.requests) gate.requests.push(() => super.send(data));
                        else super.send(data);
                    };
                }
            };
            gate.release = key => {
                const queue = gate[key];
                gate[key] = null;
                for (const forward of queue) forward();
            };
        })();
        """);

    public Task HoldRepliesAsync() =>
        page.EvaluateAsync("() => { renderGate.hasRender = false; renderGate.replies = []; }");

    public Task WaitForRenderAsync() =>
        page.WaitForFunctionAsync("() => renderGate.hasRender", null, new() { Timeout = 10_000 });

    public Task HoldRequestsAsync() =>
        page.EvaluateAsync("() => { renderGate.requests = []; }");

    public Task ReleaseRepliesAsync() =>
        page.EvaluateAsync("() => renderGate.release('replies')");

    public Task ReleaseRequestsAsync() =>
        page.EvaluateAsync("() => renderGate.release('requests')");
}
