# Bzs.Blazor

- Passive markup must remain useful under static SSR; consumer apps choose render modes and own theme persistence.
- Parameters flow down and `EventCallback<T>` events flow up.
- Draw borders only where depth cannot carry the edge.
- Test public behavior, not internal DOM shape or CSS class strings.
- Run `scripts/verify-fast.ps1` for verification. Visual baselines are owned by Linux CI.
