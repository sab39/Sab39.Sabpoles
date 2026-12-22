// Where an element sits on screen, in CSS pixels: what turning a pointer position into a point in
// the SVG's view needs, and which Blazor doesn't surface itself.
export function screenRect(element) {
    const rect = element.getBoundingClientRect();
    return [rect.left, rect.top, rect.width, rect.height];
}

// Tells receiver's OnViewResized the element's size in CSS pixels, now and whenever it changes.
// Returns the observer, for stopObserving.
export function observeSize(element, receiver) {
    const observer = new ResizeObserver(() => {
        const rect = element.getBoundingClientRect();
        receiver.invokeMethodAsync("OnViewResized", rect.width, rect.height);
    });

    observer.observe(element);
    return observer;
}

export function stopObserving(observer) {
    observer.disconnect();
}
