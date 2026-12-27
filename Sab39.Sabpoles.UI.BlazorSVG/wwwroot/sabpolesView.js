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

// Lets things in a list be put in another order by dragging them by their handles, or with the arrow keys while one of
// those has focus. Each thing has a data-item saying what it's called, and a data-handle somewhere in it. Tells receiver's
// OnItemMoved which was dragged and which it was dropped on. One without a handle can be dropped on but not dragged.
// With pointer events rather than the browser's own dragging, which would be lost whenever what's being dragged is drawn again.
export function dragToReorder(list, receiver) {
    let dragged = null;
    let target = null;

    const itemWith = element => {
        const item = element?.closest("[data-item]");
        return item && list.contains(item) ? item : null;
    };

    const aimAt = item => {
        target?.classList.remove("is-target");
        target = item && item !== dragged ? item : null;
        target?.classList.add("is-target");
    };

    const finish = () => {
        aimAt(null);
        dragged?.classList.remove("is-dragged");
        dragged = null;
    };

    list.addEventListener("pointerdown", event => {
        const handle = event.target.closest("[data-handle]");
        if (!handle || event.button !== 0) return;

        dragged = itemWith(handle);
        dragged?.classList.add("is-dragged");
        handle.setPointerCapture(event.pointerId);
    });

    list.addEventListener("pointermove", event => {
        if (!dragged) return;

        aimAt(itemWith(document.elementFromPoint(event.clientX, event.clientY)));

        // Near the top or bottom, it scrolls to what's past there.
        const scroller = list.parentElement;
        const { top, bottom } = scroller.getBoundingClientRect();
        if (event.clientY < top + 40) scroller.scrollBy(0, -20); else if (event.clientY > bottom - 40) scroller.scrollBy(0, 20);
    });

    list.addEventListener("pointerup", () => {
        const [from, to] = [dragged, target];
        finish();
        if (from && to) receiver.invokeMethodAsync("OnItemMoved", from.dataset.item, to.dataset.item);
    });

    list.addEventListener("pointercancel", finish);

    list.addEventListener("keydown", event => {
        const by = { ArrowLeft: -1, ArrowUp: -1, ArrowRight: 1, ArrowDown: 1 }[event.key];
        const handle = event.target.closest("[data-handle]");
        if (!by || !handle) return;

        event.preventDefault();

        const items = [...list.querySelectorAll("[data-item]")].filter(item => item.querySelector("[data-handle]"));
        const from = itemWith(handle);
        const to = items[items.indexOf(from) + by];
        if (to) receiver.invokeMethodAsync("OnItemMoved", from.dataset.item, to.dataset.item);
    });
}
