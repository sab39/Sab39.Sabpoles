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

// Downloads what's in a .NET stream as a file with this name. Always as plain binary data, so that no
// browser changes the name's extension to suit a more particular type.
export async function download(name, stream) {
    const url = URL.createObjectURL(new Blob([await stream.arrayBuffer()], { type: "application/octet-stream" }));

    const link = document.createElement("a");
    link.href = url;
    link.download = name;
    link.click();

    URL.revokeObjectURL(url);
}

// Keeps something in the browser for next time, by name, and gets it back, or null if there isn't any. A browser that
// won't keep anything just has nothing to give back.
export function remember(key, value) {
    try {
        localStorage.setItem(key, value);
    } catch {
    }
}

export function recall(key) {
    try {
        return localStorage.getItem(key);
    } catch {
        return null;
    }
}
