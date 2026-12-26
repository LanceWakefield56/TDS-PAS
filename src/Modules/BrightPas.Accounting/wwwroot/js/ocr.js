// Reads text from photos and PDFs inside the browser. Nothing is sent to an outside service.
const at = p => new URL(p, document.baseURI).href;
let worker, pdfjs;

async function reader() {
  if (worker) return worker;
  if (!window.Tesseract) await new Promise((ok, no) => { const s = document.createElement('script'); s.src = at('lib/tesseract/tesseract.min.js'); s.onload = ok; s.onerror = () => no(new Error("The text reader didn't load.")); document.head.append(s); });
  worker = window.Tesseract.createWorker('eng', 1, { workerPath: at('lib/tesseract/worker.min.js'), corePath: at('lib/tesseract').replace(/\/$/, ''), langPath: at('lib/tesseract').replace(/\/$/, ''), workerBlobURL: false, gzip: true, cacheMethod: 'none' });
  try { return await worker; } catch (e) { worker = null; throw new Error(`The text reader couldn't start. ${e?.message ?? e ?? ''}`); }
}

/** Grey, contrast-stretched and big enough for small print: what the reader copes with best. */
function prepare(source, w, hgt) {
  const scale = Math.min(3, Math.max(0.3, 2200 / Math.max(w, hgt))), c = document.createElement('canvas'); c.width = Math.round(w * scale); c.height = Math.round(hgt * scale); const x = c.getContext('2d', { willReadFrequently: true }); x.fillStyle = '#fff'; x.fillRect(0, 0, c.width, c.height); x.drawImage(source, 0, 0, c.width, c.height);
  const img = x.getImageData(0, 0, c.width, c.height), d = img.data, hist = new Uint32Array(256); for (let i = 0; i < d.length; i += 4) { const g = (d[i] * 77 + d[i + 1] * 150 + d[i + 2] * 29) >> 8; d[i] = g; hist[g]++; }
  const cut = d.length / 4 * .02; let lo = 0, hi = 255, n = 0; while ((n += hist[lo]) < cut && lo < 254) lo++; n = 0; while ((n += hist[hi]) < cut && hi > lo + 1) hi--; for (let i = 0; i < d.length; i += 4) d[i] = d[i + 1] = d[i + 2] = Math.max(0, Math.min(255, (d[i] - lo) * 255 / (hi - lo))); x.putImageData(img, 0, 0); return c;
}
async function recognise(canvas) { const { data } = await (await reader()).recognize(canvas); return data.text; }

async function openPdf(blob) {
  pdfjs ??= await import(at('lib/pdfjs/pdf.min.mjs')); pdfjs.GlobalWorkerOptions.workerSrc = at('lib/pdfjs/pdf.worker.min.mjs');
  return pdfjs.getDocument({ data: new Uint8Array(await blob.arrayBuffer()), wasmUrl: at('lib/pdfjs/wasm/'), standardFontDataUrl: at('lib/pdfjs/standard_fonts/') }).promise;
}
async function draw(page, scale) { const v = page.getViewport({ scale }), c = document.createElement('canvas'); c.width = v.width; c.height = v.height; await page.render({ canvas: c, canvasContext: c.getContext('2d'), viewport: v }).promise; return c; }

/** Returns canvases or an image for showing beside the form. */
export async function preview(blob) {
  if (blob.type !== 'application/pdf') { const i = new Image(); i.src = URL.createObjectURL(blob); i.alt = 'The receipt'; return [i]; }
  const pdf = await openPdf(blob), out = []; for (let n = 1; n <= Math.min(pdf.numPages, 5); n++) out.push(await draw(await pdf.getPage(n), 1.4)); return out;
}

export async function readText(blob) {
  if (blob.type !== 'application/pdf') { const b = await createImageBitmap(blob); return recognise(prepare(b, b.width, b.height)); }
  const pdf = await openPdf(blob); let text = '';
  for (let n = 1; n <= Math.min(pdf.numPages, 5); n++) {
    const page = await pdf.getPage(n), items = (await page.getTextContent()).items.filter(i => i.str?.trim()); let own = '';
    if (items.length > 5) {
      // Emailed bills hold real text. Rebuild its lines by position, so labels stay beside their amounts.
      const rows = []; for (const i of items) { const y = i.transform[5], r = rows.find(r => Math.abs(r.y - y) < 4); if (r) r.items.push(i); else rows.push({ y, items: [i] }); }
      own = rows.sort((a, b) => b.y - a.y).map(r => r.items.sort((a, b) => a.transform[4] - b.transform[4]).map(i => i.str.trim()).join(' ')).join('\n');
    }
    if (!own) { const c = await draw(page, 2.5); own = await recognise(prepare(c, c.width, c.height)); } text += own + '\n';
  }
  return text;
}
