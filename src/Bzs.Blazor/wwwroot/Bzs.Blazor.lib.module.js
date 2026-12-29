import { startStaticResizeControllers } from './Components/Layout/BzsNavigationDrawer.razor.js';

import { startInteractionLight } from './Components/Surface/BzsSurface.razor.js';

import { startChoiceTracking } from './Components/Form/BzsCheckbox.razor.js';

import { startPanelFocusTracking } from './bzs.focus.js';

let compositionEventRegistered = false;

function registerCompositionEvent(blazor) {
    if (compositionEventRegistered) {
        return;
    }

    blazor.registerCustomEventType("bzscompositionend", {
        browserEventName: "compositionend",
        createEventArgs: event => ({ value: event.target?.value ?? null }),
    });
    compositionEventRegistered = true;
}

export function afterStarted(blazor) {
    registerCompositionEvent(blazor);
    startStaticResizeControllers();
    startInteractionLight();
    startPanelFocusTracking();
    startChoiceTracking();
}

export function afterWebStarted(blazor) {
    registerCompositionEvent(blazor);
    startStaticResizeControllers();
    startInteractionLight();
    startPanelFocusTracking();
    startChoiceTracking();
}
