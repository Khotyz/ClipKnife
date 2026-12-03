// ClipKnife Studio: player, subtitle editor, caption renderer and frame exporter.
'use strict';

const TEXT = {
  en: { setStart: 'Start here', setEnd: 'End here', start: 'Trim start (s)', end: 'Trim end (s)', reset: 'Reset', import: 'Import SRT', add: '+ Caption', addTitle: '+ Free text', saveSrt: 'Save SRT', shift: 'Shift all captions (s)', apply: 'Apply', hint: 'Click a caption to jump to it, then drag on the video to place it. Space: play/pause. N: new caption. Word timing is estimated from each caption’s duration.', preset: 'Viral presets', text: 'Text style', size: 'Size', height: 'Vertical position', words: 'Words on screen (0 = preset)', custom: 'Use my colors', color: 'Text', accent: 'Highlight', frame: 'Frame and crop', format: 'Format', original: 'Original', fit: 'Fit', fitBlur: 'Blurred background', fitBlack: 'Black bars', fitFill: 'Fill the frame', panX: 'Move horizontally', panY: 'Move vertically', crop: 'Manual edge crop (%)', left: 'Left', right: 'Right', top: 'Top', bottom: 'Bottom', export: 'Export', quality: 'Quality', high: 'High', mid: 'Balanced', low: 'Small file', exportBtn: 'Export video', cancel: 'Cancel', reveal: 'Show in folder', same: 'Global preset', free: 'free text', del: 'Delete', below: '+ Below', rendering: 'Rendering… keep this window open', done: 'Saved: ', cancelled: 'Cancelled.', proxy: 'Preparing a preview copy of this video…', replace: 'Replace the current captions?', newText: 'Your text', lost: 'Lost connection to ClipKnife. Is the app still open?' },
  'pt-BR': { setStart: 'Começar aqui', setEnd: 'Terminar aqui', start: 'Início do corte (s)', end: 'Fim do corte (s)', reset: 'Limpar', import: 'Importar SRT', add: '+ Legenda', addTitle: '+ Texto livre', saveSrt: 'Salvar SRT', shift: 'Deslocar todas as legendas (s)', apply: 'Aplicar', hint: 'Clique em uma legenda para ir até o momento dela e arraste sobre o vídeo para posicioná-la. Espaço: play/pause. N: nova legenda. O tempo de cada palavra é estimado pela duração da legenda.', preset: 'Presets virais', text: 'Estilo do texto', size: 'Tamanho', height: 'Posição vertical', words: 'Palavras na tela (0 = preset)', custom: 'Usar minhas cores', color: 'Texto', accent: 'Destaque', frame: 'Quadro e crop', format: 'Formato', original: 'Original', fit: 'Encaixe', fitBlur: 'Fundo desfocado', fitBlack: 'Barras pretas', fitFill: 'Preencher o quadro', panX: 'Mover na horizontal', panY: 'Mover na vertical', crop: 'Crop manual das bordas (%)', left: 'Esquerda', right: 'Direita', top: 'Cima', bottom: 'Baixo', export: 'Exportar', quality: 'Qualidade', high: 'Alta', mid: 'Equilibrada', low: 'Arquivo menor', exportBtn: 'Exportar vídeo', cancel: 'Cancelar', reveal: 'Mostrar na pasta', same: 'Preset geral', free: 'texto livre', del: 'Apagar', below: '+ Abaixo', rendering: 'Renderizando… mantenha esta janela aberta', done: 'Salvo: ', cancelled: 'Cancelado.', proxy: 'Preparando uma cópia de prévia deste vídeo…', replace: 'Substituir as legendas atuais?', newText: 'Seu texto', lost: 'Sem conexão com o ClipKnife. O app ainda está aberto?' },
};

const $ = id => document.getElementById(id);
const token = new URLSearchParams(location.search).get('t');
const video = $('video'), canvas = $('canvas'), ctx = canvas.getContext('2d');
const small = document.createElement('canvas');
const nodes = new Map();
let lastTime = 0, liveKey = '';
let info, T = TEXT.en, cues = [], selected = null, exporting = false, abort = false, saveTimer;
const settings = { preset: 'pop', scale: 1, posY: .72, words: 0, custom: false, color: '#ffffff', accent: '#ffe600',
  format: '9:16', fit: 'blur', zoom: 1.18, panX: 0, panY: 0, blur: 25, cropL: 0, cropR: 0, cropT: 0, cropB: 0,
  codec: 'h264', qp: '20', start: 0, end: 0 };

async function api(path, body, type) {
  let res;
  try {
    res = await fetch(`${path}?t=${token}`, body === undefined ? {} : { method: 'POST', body, headers: type ? { 'Content-Type': type } : {} });
  } catch (e) { throw new Error(T.lost); }
  const data = await res.json().catch(() => ({}));
  if (!res.ok) throw new Error(data.error || `HTTP ${res.status}`);
  return data;
}

// ---------- SRT ----------
function parseTime(s) {
  const m = s.trim().match(/(?:(\d+):)?(\d+):(\d+)[,.](\d+)/);
  return m ? (+(m[1] || 0)) * 3600 + (+m[2]) * 60 + (+m[3]) + (+('0.' + m[4])) : NaN;
}
function parseSrt(text) {
  const out = [];
  for (const block of text.replace(/^\uFEFF/, '').replace(/\r/g, '').split(/\n\s*\n/)) {
    const lines = block.split('\n');
    const i = lines.findIndex(l => l.includes('-->'));
    if (i < 0) continue;
    const [a, b] = lines[i].split('-->');
    const start = parseTime(a), end = parseTime(b);
    const body = lines.slice(i + 1).join(' ').replace(/<[^>]*>|\{\\[^}]*\}/g, '').trim();
    if (body && end > start) out.push({ start, end, text: body });
  }
  return out;
}
function srtTime(t) {
  const ms = Math.round(t * 1000), p = (v, n = 2) => String(v).padStart(n, '0');
  return `${p(Math.floor(ms / 3600000))}:${p(Math.floor(ms / 60000) % 60)}:${p(Math.floor(ms / 1000) % 60)},${p(ms % 1000, 3)}`;
}
const toSrt = list => [...list].sort((a, b) => a.start - b.start)
  .map((c, i) => `${i + 1}\n${srtTime(c.start)} --> ${srtTime(c.end)}\n${c.text}\n`).join('\n');

/** Splits a caption into words and spreads its duration across them by length. */
function timedWords(cue) {
  const words = cue.text.split(/\s+/).filter(Boolean);
  const weights = words.map(w => w.length + 2);
  const total = weights.reduce((a, b) => a + b, 0);
  let t = cue.start;
  return words.map((text, i) => {
    const d = (cue.end - cue.start) * weights[i] / total;
    const w = { text, start: t, end: t + d, i };
    t += d;
    return w;
  });
}

// ---------- Geometry (shared by preview and export) ----------
const even = v => Math.max(2, Math.round(v / 2) * 2);
function geometry() {
  const s = settings;
  const cw = Math.min(info.width, even(info.width * (1 - (s.cropL + s.cropR) / 100)));
  const ch = Math.min(info.height, even(info.height * (1 - (s.cropT + s.cropB) / 100)));
  const cx = Math.max(0, Math.min(info.width - cw, Math.round(info.width * s.cropL / 100)));
  const cy = Math.max(0, Math.min(info.height - ch, Math.round(info.height * s.cropT / 100)));
  const sizes = { '9:16': [1080, 1920], '4:5': [1080, 1350], '1:1': [1080, 1080], '16:9': [1920, 1080] };
  const [ow, oh] = sizes[s.format] || [even(cw), even(ch)];
  const original = !sizes[s.format];
  const base = s.fit === 'fill' ? Math.max(ow / cw, oh / ch) : Math.min(ow / cw, oh / ch);
  const k = base * (original ? 1 : s.zoom);
  const fw = even(cw * k), fh = even(ch * k);
  const x = Math.round((ow - fw) / 2 + (original ? 0 : s.panX * ow));
  const y = Math.round((oh - fh) / 2 + (original ? 0 : s.panY * oh));
  return { cx, cy, cw, ch, ow, oh, fw, fh, x, y };
}

// ---------- Caption renderer ----------
function drawCaption(g, cue, time, W, H) {
  const preset = PRESETS.find(p => p.id === (cue.preset || settings.preset)) || PRESETS[0];
  const words = timedWords(cue);
  if (!words.length) return;
  const per = cue.title ? words.length : (settings.words || preset.words);
  let current = words.findIndex(w => time < w.end);
  if (current < 0) current = words.length - 1;
  const first = Math.floor(current / per) * per;
  const group = words.slice(first, first + per);
  const color = settings.custom ? settings.color : preset.color;
  const accent = settings.custom ? settings.accent : preset.accent;

  let fs = Math.min(W, H) * preset.size * settings.scale * (cue.title ? .9 : 1);
  const label = w => preset.upper ? w.text.toLocaleUpperCase() : w.text;
  const setFont = () => { g.font = `bold ${fs}px ${preset.font}`; };
  setFont();
  const max = W * .86;
  const widest = Math.max(...group.map(w => g.measureText(label(w)).width));
  if (widest > max) { fs *= max / widest; setFont(); }
  const gap = fs * (preset.gap || .32), lineH = fs * 1.3;
  const lines = [{ items: [], width: 0 }];
  for (const w of group) {
    const width = g.measureText(label(w)).width;
    let line = lines[lines.length - 1];
    if (line.items.length && line.width + gap + width > max) lines.push(line = { items: [], width: 0 });
    line.width += (line.items.length ? gap : 0) + width;
    line.items.push({ w, width });
  }

  const px = W * (cue.x ?? .5), py = H * (cue.y ?? (cue.title ? .16 : settings.posY));
  const block = preset.block ? preset.block(time - group[0].start) : {};
  g.save();
  g.translate(px, py + (block.dy || 0) * H / 1920);
  g.scale(block.scale ?? 1, block.scale ?? 1);
  g.globalAlpha = block.alpha ?? 1;
  g.textBaseline = 'middle'; g.textAlign = 'left'; g.lineJoin = 'round';
  const total = lines.length * lineH;
  if (preset.panel) {
    const w = Math.max(...lines.map(l => l.width)) + fs;
    g.fillStyle = preset.panel;
    g.beginPath(); g.roundRect(-w / 2, -total / 2 - fs * .15, w, total + fs * .3, fs * .35); g.fill();
  }
  lines.forEach((line, row) => {
    let x = -line.width / 2;
    const y = -total / 2 + lineH * (row + .5);
    for (const { w, width } of line.items) {
      const active = !cue.title && w.i === current && time >= w.start;
      const past = cue.title || w.i < current;
      // Free text is shown complete, styled as if every word had already been spoken.
      const st = preset.word({ active, past, i: w.i, now: time, color, accent, fs,
        t: cue.title ? time - cue.start : Math.max(0, time - w.start),
        p: cue.title ? 1 : clamp((time - w.start) / Math.max(.01, w.end - w.start)) });
      drawWord(g, label(w), x + width / 2, y, width, fs, st);
      x += width + gap;
    }
  });
  g.restore();
}

function drawWord(g, text, cx, cy, width, fs, st) {
  const alpha = st.alpha ?? 1;
  if (alpha <= 0) return;
  g.save();
  g.translate(cx + (st.dx || 0), cy + (st.dy || 0));
  g.rotate(st.rot || 0);
  g.scale(st.scale ?? 1, st.scale ?? 1);
  g.globalAlpha *= alpha;
  const left = -width / 2;
  if (st.box) {
    const k = st.boxScale ?? 1;
    g.fillStyle = st.box;
    g.beginPath(); g.roundRect((left - fs * .14) * k, -fs * .62 * k, (width + fs * .28) * k, fs * 1.24 * k, fs * .2); g.fill();
  }
  let shown = text;
  if (st.reveal !== undefined) shown = text.slice(0, Math.ceil(text.length * st.reveal));
  if (st.glow) { g.shadowColor = st.glow; g.shadowBlur = fs * st.glowSize; }
  if (st.stroke) { g.strokeStyle = st.stroke; g.lineWidth = fs * st.line; g.strokeText(shown, left, 0); }
  g.fillStyle = st.fill; g.fillText(shown, left, 0);
  if (st.glow) g.fillText(shown, left, 0);
  if (st.wipe > 0) {
    g.beginPath(); g.rect(left, -fs, width * st.wipe, fs * 2); g.clip();
    g.fillStyle = st.wipeColor; g.fillText(shown, left, 0);
  }
  if (st.cursor) { g.fillStyle = st.fill; g.fillRect(left + g.measureText(shown).width + fs * .05, -fs * .45, fs * .09, fs * .9); }
  g.restore();
}

const activeCues = t => cues.filter(c => t >= c.start && t < c.end);
function drawCaptions(g, t, W, H) { for (const c of activeCues(t)) drawCaption(g, c, t, W, H); }

// ---------- Preview ----------
function drawPreview() {
  const q = geometry();
  if (canvas.width !== q.ow || canvas.height !== q.oh) { canvas.width = q.ow; canvas.height = q.oh; }
  ctx.fillStyle = '#000'; ctx.fillRect(0, 0, q.ow, q.oh);
  if (video.readyState >= 2) {
    // The browser may be playing a smaller proxy copy, so map the crop to its size.
    const rx = video.videoWidth / info.width, ry = video.videoHeight / info.height;
    const src = [q.cx * rx, q.cy * ry, q.cw * rx, q.ch * ry];
    if (settings.fit === 'blur' && settings.format !== 'original') {
      small.width = q.ow / 4; small.height = q.oh / 4;
      const s = small.getContext('2d');
      const k = Math.max(small.width / q.cw, small.height / q.ch);
      s.filter = `blur(${settings.blur / 4}px)`;
      s.drawImage(video, ...src, (small.width - q.cw * k) / 2, (small.height - q.ch * k) / 2, q.cw * k, q.ch * k);
      ctx.drawImage(small, 0, 0, q.ow, q.oh);
    }
    ctx.drawImage(video, ...src, q.x, q.y, q.fw, q.fh);
  }
  drawCaptions(ctx, video.currentTime, q.ow, q.oh);
}

function frameLoop() {
  if (!exporting) {
    // Loop only when playback crosses the trim end, so captions outside the trim can still be played.
    if (!video.paused && lastTime < settings.end && video.currentTime >= settings.end) video.currentTime = settings.start;
    lastTime = video.currentTime;
    followPlayback();
    drawPreview();
    $('seek').value = video.currentTime;
    $('clock').textContent = `${video.currentTime.toFixed(2)} / ${info.duration.toFixed(2)}`;
    $('play').textContent = video.paused ? '▶' : '❚❚';
  }
  requestAnimationFrame(frameLoop);
}

// ---------- Editor ----------
function changed() {
  clearTimeout(saveTimer);
  saveTimer = setTimeout(() => api('/api/project', JSON.stringify({ settings, cues }), 'application/json').catch(e => status(e.message)), 700);
  $('trimbar').style.left = `${settings.start / info.duration * 100}%`;
  $('trimbar').style.width = `${(settings.end - settings.start) / info.duration * 100}%`;
}

function el(tag, props = {}, ...children) {
  const e = Object.assign(document.createElement(tag), props);
  e.append(...children);
  return e;
}

function select(cue) {
  selected = cue;
  for (const [c, n] of nodes) n.classList.toggle('selected', c === cue);
}

/** Jumps to the moment a caption is spoken, keeping the player paused or playing as it was. */
function seekTo(cue) {
  // When paused, land slightly inside the caption so its entrance animation is already visible.
  const t = video.paused ? cue.start + Math.min(.35, (cue.end - cue.start) * .4) : cue.start;
  video.currentTime = Math.min(t, info.duration);
  lastTime = video.currentTime;
}

/** Marks the captions on screen and keeps them in view during playback. */
function followPlayback() {
  const live = activeCues(video.currentTime);
  const key = live.map(c => cues.indexOf(c)).join();
  if (key === liveKey) return;
  liveKey = key;
  for (const [c, n] of nodes) n.classList.toggle('live', live.includes(c));
  const spoken = live.find(c => !c.title);
  // Never scroll away from a caption the user is typing in.
  if (spoken && !video.paused && !$('list').contains(document.activeElement)) nodes.get(spoken)?.scrollIntoView({ block: 'nearest' });
}

function renderList() {
  cues.sort((a, b) => a.start - b.start);
  const scroll = $('list').scrollTop;
  nodes.clear(); liveKey = null;
  $('list').replaceChildren(...cues.map(cue => {
    const time = key => el('input', { type: 'number', step: .1, min: 0, value: +cue[key].toFixed(2), onchange: e => {
      cue[key] = Math.max(0, +e.target.value || 0);
      if (cue.end <= cue.start) cue.end = cue.start + .5;
      renderList(); changed();
    } });
    const preset = el('select', { onchange: e => { cue.preset = e.target.value; changed(); } },
      el('option', { value: '', textContent: T.same }), ...PRESETS.map(p => el('option', { value: p.id, textContent: p.name })));
    preset.value = cue.preset || '';
    const node = el('div', { className: 'cue' + (cue === selected ? ' selected' : '') },
      el('div', { className: 'row' }, time('start'), '→', time('end'), cue.title ? el('small', { textContent: T.free }) : ''),
      el('textarea', { rows: 2, value: cue.text, oninput: e => { cue.text = e.target.value; changed(); } }),
      el('div', { className: 'row' }, preset,
        el('button', { className: 'below', textContent: T.below, onclick: () => addCue(false, cue.end) }),
        el('button', { className: 'delete', textContent: T.del, onclick: () => {
          cues = cues.filter(c => c !== cue);
          if (selected === cue) selected = null;
          renderList(); changed();
        } })));
    let wasSelected = false;
    node.addEventListener('pointerdown', () => { wasSelected = selected === cue; });
    node.addEventListener('click', e => {
      if (e.target.closest('button')) return;
      select(cue);
      // Clicking again inside the same caption (to place the text cursor) must not rewind it.
      if (!wasSelected || !activeCues(video.currentTime).includes(cue)) seekTo(cue);
    });
    nodes.set(cue, node);
    return node;
  }));
  $('list').scrollTop = scroll;
}

/** Adds a caption at the playhead (or at a given time) without overlapping the spoken captions. */
function addCue(title, at) {
  video.pause();
  const length = title ? 4 : 2;
  let start = at ?? video.currentTime;
  // Cues are sorted, so one pass finds the first gap of at least 0.3 s.
  if (!title) for (const c of cues) if (!c.title && start > c.start - .3 && start < c.end - .001) start = c.end;
  start = Math.max(0, Math.min(start, info.duration - .5));
  let end = Math.min(info.duration, start + length);
  const next = title ? null : cues.find(c => !c.title && c.start >= start);
  if (next) end = Math.min(end, next.start);
  const cue = { start, end, text: T.newText, title };
  cues.push(cue);
  selected = cue;
  renderList(); changed(); seekTo(cue);
  const node = nodes.get(cue);
  node.scrollIntoView({ block: 'nearest' });
  const box = node.querySelector('textarea');
  box.focus({ preventScroll: true }); box.select();
}

function bindSettings() {
  for (const input of document.querySelectorAll('[data-s]')) {
    const key = input.dataset.s;
    if (input.type === 'checkbox') input.checked = settings[key]; else input.value = settings[key];
    input.oninput = () => {
      settings[key] = input.type === 'checkbox' ? input.checked : (input.type === 'range' || input.type === 'number') ? +input.value : input.value;
      if (key === 'color' || key === 'accent') { settings.custom = true; document.querySelector('[data-s=custom]').checked = true; }
      changed();
    };
  }
  $('start').value = settings.start; $('end').value = +settings.end.toFixed(2);
}

function renderPresets() {
  $('presets').replaceChildren(...PRESETS.map(p => el('button', { textContent: p.name, className: p.id === settings.preset ? 'on' : '',
    onclick: () => { settings.preset = p.id; renderPresets(); changed(); } })));
}

function setTrim(start, end) {
  settings.start = Math.max(0, Math.min(start, info.duration - .1));
  settings.end = Math.max(settings.start + .1, Math.min(end, info.duration));
  $('start').value = +settings.start.toFixed(2); $('end').value = +settings.end.toFixed(2);
  changed();
}

// ---------- Export ----------
const status = text => { $('status').textContent = text; };

async function exportVideo() {
  if (exporting) return;
  exporting = true; abort = false; video.pause();
  $('export').disabled = true; $('cancel').hidden = false; $('reveal').hidden = true; $('progress').value = 0;
  status(T.rendering);
  try {
    const q = geometry(), fps = Math.min(60, info.fps || 30);
    const start = settings.start, end = settings.end;
    await api('/api/export/start', JSON.stringify({ ...q, start, end, fps, blurBackground: settings.fit === 'blur' && settings.format !== 'original',
      blur: Math.round(settings.blur), codec: settings.codec, qp: +settings.qp }), 'application/json');
    const layer = el('canvas', { width: q.ow, height: q.oh }), g = layer.getContext('2d');
    const png = () => new Promise(resolve => layer.toBlob(resolve, 'image/png'));
    const blank = await png();
    const frames = Math.ceil((end - start) * fps);
    for (let i = 0; i < frames; i++) {
      if (abort) throw new Error(T.cancelled);
      const t = start + i / fps;
      let frame = blank;
      if (activeCues(t).length) { g.clearRect(0, 0, q.ow, q.oh); drawCaptions(g, t, q.ow, q.oh); frame = await png(); }
      await api('/api/export/frame', frame, 'image/png');
      $('progress').value = (i + 1) / frames * 100;
    }
    const result = await api('/api/export/finish', '');
    status(T.done + result.output);
    $('reveal').hidden = false;
  } catch (e) {
    await api('/api/export/cancel', '').catch(() => {});
    status(e.message);
    $('progress').value = 0;
  } finally {
    exporting = false; $('export').disabled = false; $('cancel').hidden = true;
  }
}

// ---------- Startup ----------
async function init() {
  info = await api('/api/state');
  T = TEXT[info.language] || TEXT.en;
  document.documentElement.lang = info.language;
  for (const e of document.querySelectorAll('[data-t]')) e.textContent = T[e.dataset.t];
  $('name').textContent = info.name;
  settings.end = info.duration;
  try {
    if (info.project) {
      const saved = JSON.parse(info.project);
      Object.assign(settings, saved.settings);
      cues = saved.cues || [];
    } else if (info.srt) cues = parseSrt(info.srt);
  } catch (e) { cues = []; }
  settings.end = Math.min(settings.end || info.duration, info.duration);
  $('seek').max = info.duration;
  bindSettings(); renderPresets(); renderList(); changed();

  let proxied = false;
  video.onerror = async () => {
    if (proxied) return;
    proxied = true; status(T.proxy);
    try { await api('/api/proxy', ''); video.src = `/media?t=${token}&proxy=1`; status(''); } catch (e) { status(e.message); }
  };
  video.src = `/media?t=${token}`;

  $('play').onclick = () => {
    if (!video.paused) return video.pause();
    if (video.ended || Math.abs(video.currentTime - settings.end) < .1) video.currentTime = settings.start;
    lastTime = video.currentTime;
    video.play();
  };
  $('seek').oninput = e => { video.currentTime = lastTime = +e.target.value; };
  addEventListener('keydown', e => {
    if (e.target.closest('input, textarea, select, button')) {
      if (e.key === 'Escape') e.target.blur();
      return;
    }
    if (e.code === 'Space') { e.preventDefault(); $('play').click(); }
    if (e.key.toLowerCase() === 'n') { e.preventDefault(); addCue(false); }
  });
  $('setStart').onclick = () => setTrim(video.currentTime, settings.end);
  $('setEnd').onclick = () => setTrim(settings.start, video.currentTime);
  $('resetTrim').onclick = () => setTrim(0, info.duration);
  $('start').onchange = e => setTrim(+e.target.value, settings.end);
  $('end').onchange = e => setTrim(settings.start, +e.target.value);
  $('file').onchange = async e => {
    const file = e.target.files[0];
    if (!file) return;
    const bytes = await file.arrayBuffer();
    let text;
    // Many SRT files are saved as Windows-1252 instead of UTF-8.
    try { text = new TextDecoder('utf-8', { fatal: true }).decode(bytes); } catch (x) { text = new TextDecoder('windows-1252').decode(bytes); }
    const parsed = parseSrt(text);
    e.target.value = '';
    if (!parsed.length || (cues.length && !confirm(T.replace))) return;
    cues = [...parsed, ...cues.filter(c => c.title)];
    selected = null; renderList(); changed();
  };
  $('add').onclick = () => addCue(false);
  $('addTitle').onclick = () => addCue(true);
  $('saveSrt').onclick = () => {
    const a = el('a', { href: URL.createObjectURL(new Blob([toSrt(cues)], { type: 'text/plain' })), download: info.name.replace(/\.[^.]+$/, '') + '.srt' });
    a.click(); URL.revokeObjectURL(a.href);
  };
  $('applyShift').onclick = () => {
    const d = +$('shift').value || 0;
    for (const c of cues) { const len = c.end - c.start; c.start = Math.max(0, c.start + d); c.end = c.start + len; }
    renderList(); changed();
  };
  let dragging = false;
  const drag = e => {
    if (!dragging || !selected) return;
    const r = canvas.getBoundingClientRect();
    selected.x = clamp((e.clientX - r.left) / r.width, .05, .95);
    selected.y = clamp((e.clientY - r.top) / r.height, .03, .97);
    changed();
  };
  canvas.onpointerdown = e => { dragging = true; canvas.setPointerCapture(e.pointerId); drag(e); };
  canvas.onpointermove = drag;
  canvas.onpointerup = () => { dragging = false; };
  $('export').onclick = exportVideo;
  $('cancel').onclick = () => { abort = true; };
  $('reveal').onclick = () => api('/api/reveal', '');
  addEventListener('pagehide', () => { if (exporting) navigator.sendBeacon(`/api/export/cancel?t=${token}`, ''); });
  requestAnimationFrame(frameLoop);
}

init().catch(e => status(e.message));
