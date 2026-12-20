window.bindHistoryGallery = (gallery, source) => gallery.bind(source);

function releaseImage(image) {
  if (!image.hasAttribute("src")) return;
  URL.revokeObjectURL(image.src);
  image.removeAttribute("src");
}

function enableImageDrag(viewport, image, options) {
  let drag;
  viewport.addEventListener(
    "pointerdown",
    (event) => {
      if (event.button !== 0 || !event.isPrimary || event.target !== image)
        return;
      viewport.setPointerCapture(event.pointerId);
      drag = {
        x: event.clientX + viewport.scrollLeft,
        y: event.clientY + viewport.scrollTop,
      };
    },
    options,
  );
  viewport.addEventListener(
    "pointermove",
    (event) => {
      if (!drag || !viewport.hasPointerCapture(event.pointerId)) return;
      viewport.scrollLeft = drag.x - event.clientX;
      viewport.scrollTop = drag.y - event.clientY;
    },
    options,
  );
  viewport.addEventListener(
    "lostpointercapture",
    () => {
      drag = null;
    },
    options,
  );
}

class HistoryGallery extends HTMLElement {
  constructor() {
    super();
    this.addEventListener("click", (event) => {
      const thumbnail = event.target.closest(".thumbnail");
      if (thumbnail && this.source) this.openPreview(thumbnail);
    });
  }

  bind(source) {
    if (!this.isConnected) return;
    this.source = source;
    this.pending = new Set();
    this.removals = new MutationObserver((changes) =>
      this.removeThumbnails(changes),
    );
    this.removals.observe(this, { childList: true });
    this.observer = new IntersectionObserver(
      (entries) => this.updateThumbnails(entries),
      { root: this, rootMargin: "200px 0px" },
    );
    this.querySelectorAll(".thumbnail img").forEach((image) =>
      this.observer.observe(image),
    );
  }

  removeThumbnails(changes) {
    for (const change of changes) {
      for (const card of change.removedNodes) {
        if (!(card instanceof Element)) continue;
        for (const image of card.querySelectorAll(".thumbnail img")) {
          this.observer.unobserve(image);
          this.pending.delete(image);
          releaseImage(image);
        }
      }
    }
  }

  updateThumbnails(entries) {
    const visible = this.offsetWidth > 0;
    for (const { target, isIntersecting } of entries) {
      if (!target.isConnected) continue;
      if (isIntersecting) {
        if (!target.hasAttribute("src")) this.pending.add(target);
      } else {
        this.pending.delete(target);
        // Keep the current row cached when switching tabs.
        if (visible) releaseImage(target);
      }
    }
    this.loadThumbnails();
  }

  async readImage(card, version, thumbnail) {
    const bytes = await this.source.invokeMethodAsync(
      "ReadHistoryImage",
      card.dataset.id,
      version,
      thumbnail,
    );
    if (!bytes?.length) throw new Error("Missing history image");
    const type = bytes[0] === 255 ? "image/jpeg" : "image/png";
    return new Blob([bytes], { type });
  }

  async loadThumbnails() {
    if (this.loading) return;
    this.loading = true;
    for (const image of this.pending) {
      try {
        const blob = await this.readImage(
          image.closest(".history-card"),
          Number(image.dataset.version),
          true,
        );
        if (image.isConnected && this.pending.has(image)) {
          image.classList.remove("unavailable");
          image.alt = image.nextElementSibling.textContent;
          image.src = URL.createObjectURL(blob);
        }
      } catch {
        image.classList.add("unavailable");
        image.alt = "Miniatura niedostępna";
      }
      this.pending.delete(image);
    }
    this.loading = false;
  }

  disconnectedCallback() {
    this.removals?.disconnect();
    this.observer?.disconnect();
    this.pending?.clear();
    this.querySelectorAll(".thumbnail img").forEach(releaseImage);
    this.querySelector(":scope > dialog[open]")?.close();
    this.source = null;
  }

  openPreview(thumbnail) {
    const dialog = this.querySelector(":scope > dialog");
    const viewport = dialog.querySelector(".viewport");
    const image = viewport.querySelector("img");
    const cards = [...this.querySelectorAll(".history-card")];
    const versions = dialog.querySelectorAll("[data-version]");
    const control = (name) =>
      dialog.querySelector('[data-action="' + name + '"]');
    let index = cards.indexOf(thumbnail.closest(".history-card"));
    let version = Number(thumbnail.querySelector("img").dataset.version);
    let scale = 1;
    let fitted = true;

    const fitScale = () =>
      Math.min(
        (viewport.clientWidth - 2) / image.naturalWidth,
        (viewport.clientHeight - 2) / image.naturalHeight,
      );

    function zoom(
      target,
      x = viewport.clientWidth / 2,
      y = viewport.clientHeight / 2,
    ) {
      if (!image.naturalWidth) return;
      const fit = Math.max(0.0001, fitScale());
      const bounds = viewport.getBoundingClientRect();
      const rect = image.getBoundingClientRect();
      const u = (bounds.left + x - rect.left) / rect.width;
      const v = (bounds.top + y - rect.top) / rect.height;
      fitted = target === "fit";
      const min = Math.min(fit, 1);
      const max = Math.max(8, fit * 4);
      scale = fitted ? fit : Math.max(min, Math.min(max, target));
      image.style.width = image.naturalWidth * scale + "px";
      image.style.height = image.naturalHeight * scale + "px";
      viewport.classList.toggle("zoomed", scale > fit);
      viewport.scrollLeft = fitted ? 0 : u * image.width - x;
      viewport.scrollTop = fitted ? 0 : v * image.height - y;
      dialog.querySelector("output").value = Math.round(scale * 100) + "%";
      control("out").disabled = scale <= min;
      control("in").disabled = scale >= max;
    }

    const status = viewport.querySelector('[role="status"]');
    const previews = new Map();
    function updateControls(card) {
      const filename = card.querySelector("strong").textContent;
      image.alt = versions[version].textContent + " – " + filename;
      dialog.querySelector("strong").textContent = filename;
      dialog.querySelector(".position").textContent =
        index + 1 + " / " + cards.length;
      versions.forEach((button, i) =>
        button.setAttribute("aria-pressed", i === version),
      );
      control("prev").disabled = index === 0;
      control("next").disabled = index === cards.length - 1;
    }

    let request = 0;
    const show = async (nextIndex, nextVersion) => {
      if (!cards[nextIndex]) return;
      if (index !== nextIndex) {
        fitted = true;
        previews.clear();
      }
      const current = ++request;
      index = nextIndex;
      version = nextVersion;
      const card = cards[index];
      updateControls(card);
      image.style.visibility = "hidden";
      status.textContent = "";
      try {
        if (!previews.has(version))
          previews.set(version, this.readImage(card, version, false));
        const blob = await previews.get(version);
        if (!dialog.open || request !== current || events.signal.aborted)
          return;
        releaseImage(image);
        image.src = URL.createObjectURL(blob);
      } catch {
        if (request === current && !events.signal.aborted) unavailable();
      }
    };

    function unavailable() {
      previews.delete(version);
      releaseImage(image);
      status.textContent = "Nie udało się wczytać obrazu.";
      dialog.querySelector("output").value = "";
    }

    const events = new AbortController();
    const options = { signal: events.signal };
    const previous = () => show(index - 1, version);
    const next = () => show(index + 1, version);
    versions.forEach((button, i) =>
      button.addEventListener("click", () => show(index, i), options),
    );
    control("prev").addEventListener("click", previous, options);
    control("next").addEventListener("click", next, options);
    control("out").addEventListener("click", () => zoom(scale / 1.25), options);
    control("in").addEventListener("click", () => zoom(scale * 1.25), options);
    control("fit").addEventListener("click", () => zoom("fit"), options);
    control("actual").addEventListener("click", () => zoom(1), options);
    dialog.addEventListener(
      "keydown",
      (event) => {
        if (event.ctrlKey || event.altKey || event.metaKey) return;
        if (event.key === "+" || event.key === "=") zoom(scale * 1.25);
        else if (event.key === "-") zoom(scale / 1.25);
        else if (event.key === "0") zoom("fit");
        else if (
          event.target === viewport &&
          viewport.classList.contains("zoomed")
        )
          return;
        else if (event.key === "ArrowLeft") previous();
        else if (event.key === "ArrowRight") next();
        else return;
        event.preventDefault();
      },
      options,
    );

    image.addEventListener(
      "load",
      () => {
        zoom(fitted ? "fit" : scale);
        image.style.visibility = "visible";
      },
      options,
    );
    image.addEventListener("error", unavailable, options);
    viewport.addEventListener(
      "wheel",
      (event) => {
        if (event.ctrlKey || !event.deltaY) return;
        event.preventDefault();
        const bounds = viewport.getBoundingClientRect();
        zoom(
          scale * (event.deltaY < 0 ? 1.2 : 1 / 1.2),
          event.clientX - bounds.left,
          event.clientY - bounds.top,
        );
      },
      { ...options, passive: false },
    );
    enableImageDrag(viewport, image, options);
    const resize = new ResizeObserver(() => {
      if (dialog.open && fitted) zoom("fit");
    });
    dialog.addEventListener(
      "close",
      () => {
        events.abort();
        previews.clear();
        resize.disconnect();
        releaseImage(image);
      },
      { once: true },
    );
    dialog.showModal();
    resize.observe(viewport);
    show(index, version);
  }
}

customElements.define("history-gallery", HistoryGallery);
