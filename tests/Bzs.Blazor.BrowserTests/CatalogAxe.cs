using Deque.AxeCore.Commons;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

internal static class CatalogAxe
{
    // axe 4.12 copies external sheets to a detached document as inline styles.
    // Its copy inherits the page CSP. Supply the existing nonce or parse
    // axe's import-free rules with CSSOM. Never change the active stylesheet,
    // the policy or the collection of browser errors.
    internal static async Task<AxeResult> RunCatalogAxeAsync(this IPage page)
    {
        var installed = await page.EvaluateAsync<bool>("""
            () => {
                const nonce = document.querySelector('meta[name="bzs-lab-style"]')?.nonce;
                const impl = document.implementation;
                const createDocument = impl.createHTMLDocument;
                impl.createHTMLDocument = function(title) {
                    const copy = createDocument.call(this, title);
                    if (title === 'Dynamic document for loading cssom') {
                        const append = copy.head.appendChild;
                        copy.head.appendChild = function(element) {
                            if (element.localName === 'style') {
                                if (nonce) {
                                    element.nonce = nonce;
                                } else if (!/@import\b/i.test(element.textContent)) {
                                    const sheet = new CSSStyleSheet();
                                    sheet.replaceSync(element.textContent);
                                    Object.defineProperty(element, 'sheet', { value: sheet });
                                    return element;
                                }
                            }
                            return append.call(this, element);
                        };
                    }
                    return copy;
                };
                return true;
            }
            """);
        try
        {
            return await page.RunAxe();
        }
        finally
        {
            if (installed)
                await page.EvaluateAsync("delete document.implementation.createHTMLDocument");
        }
    }
}
