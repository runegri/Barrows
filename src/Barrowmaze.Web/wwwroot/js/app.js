// Small helpers called from Blazor through IJSRuntime.
window.barrowmaze = {
  // Copies text to the clipboard. Tries the Clipboard API first, then the older select-and-copy,
  // which still works where clipboard permission is denied. Returns true on success.
  copyText: async function (text) {
    try {
      if (navigator.clipboard && window.isSecureContext) {
        await navigator.clipboard.writeText(text);
        return true;
      }
    } catch (e) { /* fall through */ }
    const area = document.createElement("textarea");
    area.value = text;
    area.setAttribute("readonly", "");
    area.style.position = "fixed";
    area.style.opacity = "0";
    document.body.appendChild(area);
    area.select();
    let ok = false;
    try { ok = document.execCommand("copy"); } catch (e) { ok = false; }
    document.body.removeChild(area);
    return ok;
  }
};

// Rasterises an inline SVG map to a WebP file and downloads it. Unless withDetails is set (the GM map), elements
// marked data-export="omit" are left out (the player map).
// The SVG's styles come from app.css, which a standalone image cannot see, so the computed style of every
// element is copied inline first.
// Returns null on success, or a message saying what went wrong.
window.barrowmaze.exportMapWebp = async function (svg, width, height, fileName, withDetails = false) {
  const props = ["fill", "fill-opacity", "stroke", "stroke-width", "stroke-opacity", "stroke-dasharray",
    "stroke-linejoin", "stroke-linecap", "opacity", "font-family", "font-size", "font-weight",
    "text-anchor", "dominant-baseline", "visibility", "display"];

  const clone = svg.cloneNode(true);
  const src = [svg, ...svg.querySelectorAll("*")];
  const dst = [clone, ...clone.querySelectorAll("*")];
  for (let i = 0; i < src.length; i++) {
    const cs = getComputedStyle(src[i]);
    dst[i].setAttribute("style", props.map(p => `${p}:${cs.getPropertyValue(p)}`).join(";"));
  }
  // Tooltips are not part of the picture. The player map also leaves out room numbers and secret-door markers
  // (marked data-export="omit"), so it can go straight onto a virtual tabletop.
  clone.querySelectorAll(withDetails ? "title" : 'title, [data-export="omit"]').forEach(el => el.remove());
  clone.setAttribute("width", width);
  clone.setAttribute("height", height);
  clone.style.maxWidth = "none";

  const markup = new XMLSerializer().serializeToString(clone);
  const url = URL.createObjectURL(new Blob([markup], { type: "image/svg+xml;charset=utf-8" }));
  try {
    const img = new Image();
    img.decoding = "async";
    img.src = url;
    await img.decode();

    const canvas = document.createElement("canvas");
    canvas.width = width;
    canvas.height = height;
    const ctx = canvas.getContext("2d");
    if (!ctx) return `Your browser cannot make an image this large (${width} × ${height} px).`;
    ctx.fillStyle = getComputedStyle(document.body).backgroundColor || "#ffffff";
    ctx.fillRect(0, 0, width, height);
    ctx.drawImage(img, 0, 0, width, height);

    const blob = await new Promise(resolve => canvas.toBlob(resolve, "image/webp", 0.92));
    if (!blob) return `Your browser could not create an image this large (${width} × ${height} px).`;
    if (blob.type !== "image/webp") return "Your browser cannot save WebP images. Try a current Chrome, Edge or Firefox.";

    const link = document.createElement("a");
    link.href = URL.createObjectURL(blob);
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(link.href), 10000);
    return null;
  } catch (e) {
    return "Export failed: " + (e && e.message ? e.message : e);
  } finally {
    URL.revokeObjectURL(url);
  }
};
