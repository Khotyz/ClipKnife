'use strict';

const TEXT = {
  en: {
    setStart: 'Start here', setEnd: 'End here', start: 'Trim start (s)', end: 'Trim end (s)', reset: 'Reset',
    import: 'Import SRT / TXT', paste: 'Paste transcript', add: '+ Caption', addTitle: '+ Free text', saveSrt: 'Save SRT',
    shift: 'Shift all captions (s)', apply: 'Apply',
    hint: 'Click a caption to jump to it, then drag on the video to place it. Space or K: play/pause. J / L: back / forward 5 s. Arrows: one frame (Shift: 1 s). [ and ]: previous / next caption. N: new caption. M: mute. F: fullscreen.',
    preset: 'Viral presets', text: 'Text style', size: 'Size', height: 'Vertical position', words: 'Words on screen (0 = preset)',
    custom: 'Use my colors', color: 'Text', accent: 'Highlight',
    font: 'Font', fontSearch: 'Search fonts…', fontSaved: 'Added fonts', fontSuggested: 'Most used (free, from Google Fonts)', fontInstalled: 'Installed on this PC',
    fontReset: 'Use preset font', fontAdd: 'Add font file…', fontUsing: 'Font: ', fontPreset: 'preset font', fontFail: 'Could not load this font. Check your connection.',
    bold: 'Bold (installed fonts)', caseMode: 'Letter case', casePreset: 'Preset default', caseUpper: 'UPPERCASE', caseLower: 'lowercase', caseAsTyped: 'As typed', outline: 'Outline',
    sample: 'Your caption',
    frame: 'Frame and crop', format: 'Format', original: 'Original', fit: 'Fit', fitBlur: 'Blurred background', fitBlack: 'Black bars', fitFill: 'Fill the frame',
    panX: 'Move horizontally', panY: 'Move vertically', crop: 'Manual edge crop (%)', left: 'Left', right: 'Right', top: 'Top', bottom: 'Bottom',
    export: 'Export', resolution: 'Output resolution', resAuto: 'Auto (1080p or source)', quality: 'Quality', high: 'High', mid: 'Balanced', low: 'Small file',
    exportBtn: 'Export video', cancel: 'Cancel', reveal: 'Show in folder',
    same: 'Global preset', free: 'free text', del: 'Delete', below: '+ Below',
    rendering: 'Rendering frame {0} of {1} ({2}%) — keep this window open', encoding: 'Finishing the file…',
    done: 'Saved: ', result: '{0}×{1} ({2}) · {3} frames · {4} s · {5}',
    summary: '{0}×{1} · {2} · {3} fps · {4} frames · {5} s · {6} captions',
    cancelled: 'Cancelled.', proxy: 'Preparing a preview copy of this video…', replace: 'Replace the current captions?', newText: 'Your text',
    lost: 'Lost connection to ClipKnife. Is the app still open?',
    prevCue: 'Previous caption', nextCue: 'Next caption', frameBack: 'Previous frame', frameFwd: 'Next frame', speed: 'Speed', loop: 'Loop trim', mute: 'Mute', fullscreen: 'Fullscreen',
    pasteTitle: 'Paste a transcript', pasteHint: 'Accepts SRT, VTT, lines like [00:01:02.500 --> 00:01:05.000] text, lines starting with a time (00:12 text), speaker lines such as Speaker 1 (00:12): text, or plain text that is spread evenly across the trim.',
    importBtn: 'Import', closeBtn: 'Close', imported: '{0} captions imported.', nothing: 'No text found.'
  },
  'pt-BR': {
    setStart: 'Começar aqui', setEnd: 'Terminar aqui', start: 'Início do corte (s)', end: 'Fim do corte (s)', reset: 'Limpar',
    import: 'Importar SRT / TXT', paste: 'Colar transcrição', add: '+ Legenda', addTitle: '+ Texto livre', saveSrt: 'Salvar SRT',
    shift: 'Deslocar todas as legendas (s)', apply: 'Aplicar',
    hint: 'Clique em uma legenda para ir até o momento dela e arraste sobre o vídeo para posicioná-la. Espaço ou K: play/pause. J / L: voltar / avançar 5 s. Setas: um quadro (Shift: 1 s). [ e ]: legenda anterior / próxima. N: nova legenda. M: mudo. F: tela cheia.',
    preset: 'Presets virais', text: 'Estilo do texto', size: 'Tamanho', height: 'Posição vertical', words: 'Palavras na tela (0 = preset)',
    custom: 'Usar minhas cores', color: 'Texto', accent: 'Destaque',
    font: 'Fonte', fontSearch: 'Buscar fontes…', fontSaved: 'Fontes adicionadas', fontSuggested: 'Mais usadas (grátis, do Google Fonts)', fontInstalled: 'Instaladas neste PC',
    fontReset: 'Usar a fonte do preset', fontAdd: 'Adicionar arquivo de fonte…', fontUsing: 'Fonte: ', fontPreset: 'fonte do preset', fontFail: 'Não foi possível carregar esta fonte. Verifique sua conexão.',
    bold: 'Negrito (fontes instaladas)', caseMode: 'Maiúsculas/minúsculas', casePreset: 'Padrão do preset', caseUpper: 'MAIÚSCULAS', caseLower: 'minúsculas', caseAsTyped: 'Como digitado', outline: 'Contorno',
    sample: 'Sua legenda',
    frame: 'Quadro e crop', format: 'Formato', original: 'Original', fit: 'Encaixe', fitBlur: 'Fundo desfocado', fitBlack: 'Barras pretas', fitFill: 'Preencher o quadro',
    panX: 'Mover na horizontal', panY: 'Mover na vertical', crop: 'Crop manual das bordas (%)', left: 'Esquerda', right: 'Direita', top: 'Cima', bottom: 'Baixo',
    export: 'Exportar', resolution: 'Resolução de saída', resAuto: 'Auto (1080p ou original)', quality: 'Qualidade', high: 'Alta', mid: 'Equilibrada', low: 'Arquivo menor',
    exportBtn: 'Exportar vídeo', cancel: 'Cancelar', reveal: 'Mostrar na pasta',
    same: 'Preset geral', free: 'texto livre', del: 'Apagar', below: '+ Abaixo',
    rendering: 'Renderizando quadro {0} de {1} ({2}%) — mantenha esta janela aberta', encoding: 'Finalizando o arquivo…',
    done: 'Salvo: ', result: '{0}×{1} ({2}) · {3} quadros · {4} s · {5}',
    summary: '{0}×{1} · {2} · {3} fps · {4} quadros · {5} s · {6} legendas',
    cancelled: 'Cancelado.', proxy: 'Preparando uma cópia de prévia deste vídeo…', replace: 'Substituir as legendas atuais?', newText: 'Seu texto',
    lost: 'Sem conexão com o ClipKnife. O app ainda está aberto?',
    prevCue: 'Legenda anterior', nextCue: 'Próxima legenda', frameBack: 'Quadro anterior', frameFwd: 'Próximo quadro', speed: 'Velocidade', loop: 'Repetir o corte', mute: 'Mudo', fullscreen: 'Tela cheia',
    pasteTitle: 'Colar uma transcrição', pasteHint: 'Aceita SRT, VTT, linhas como [00:01:02.500 --> 00:01:05.000] texto, linhas que começam com o tempo (00:12 texto), linhas de falante como Falante 1 (00:12): texto, ou texto simples, que é distribuído igualmente pelo corte.',
    importBtn: 'Importar', closeBtn: 'Fechar', imported: '{0} legendas importadas.', nothing: 'Nenhum texto encontrado.'
  },
};

const $ = id => document.getElementById(id);
const token = new URLSearchParams(location.search).get('t');
const video = $('video'), canvas = $('canvas'), ctx = canvas.getContext('2d');
const small = document.createElement('canvas');
const nodes = new Map();
const loadedFonts = new Map();
let lastTime = 0, liveKey = '';
let info, T = TEXT.en, cues = [], selected = null, exporting = false, abort = false, saveTimer;
let fontCatalog = { installed: [], popular: [], saved: [] };
const settings = { preset: 'pop', scale: 1, posY: .72, words: 0, custom: false, color: '#ffffff', accent: '#ffe600',
  font: '', fontBold: true, caseMode: 'preset', outline: 1,
  format: '9:16', fit: 'blur', zoom: 1.18, panX: 0, panY: 0, blur: 25, cropL: 0, cropR: 0, cropT: 0, cropB: 0,
  res: 'auto', codec: 'h264', qp: '20', start: 0, end: 0, loop: true };

const fmt = (text, ...args) => text.replace(/\{(\d+)\}/g, (m, i) => args[i]);

async function api(path, body, type) {
  let res;
  const sep = path.includes('?') ? '&' : '?';
  try {
    res = await fetch(`${path}${sep}t=${token}`, body === undefined ? {} : { method: 'POST', body, headers: type ? { 'Content-Type': type } : {} });
  } catch (e) { throw new Error(T.lost); }
  const data = await res.json().catch(() => ({}));
  if (!res.ok) throw new Error(data.error || `HTTP ${res.status}`);
  return data;
}

const TIME = '(?:\\d{1,2}:)?\\d{1,2}:\\d{2}(?:[.,]\\d{1,3})?';
const RANGE = new RegExp(`^\\s*[\\[(]?\\s*(${TIME})\\s*(?:-->|->|–|—|-|to)\\s*(${TIME})\\s*[\\])]?\\s*[:\\-–—]?\\s*(.*)$`, 'i');
const NAMED = new RegExp(`^\\s*[^\\[\\]()]{1,30}?\\s*[\\[(]\\s*(${TIME})\\s*[\\])]\\s*:?\\s*(.*)$`);
const LEAD = new RegExp(`^\\s*[\\[(]\\s*(${TIME})\\s*[\\])]\\s*[:\\-–—]?\\s*(.*)$`);
const ONLY = new RegExp(`^\\s*[\\[(]?\\s*(${TIME})\\s*[\\])]?\\s*$`);
const HEADER = new RegExp(`^\\s*[^\\s\\[\\]()]+(?:\\s[^\\s\\[\\]()]+){0,2}\\s+(${TIME})\\s*$`);
const BARE = new RegExp(`^\\s*(${TIME})\\s*[:\\-–—]?\\s+(.*)$`);
const SPEAKER = /^(?:speaker|orador|falante|locutor|participante|host|guest)\s*\w{0,3}\s*:\s*/i;

function parseTime(s) {
  const m = s.trim().match(/(?:(\d+):)?(\d+):(\d+)(?:[,.](\d+))?/);
  return m ? (+(m[1] || 0)) * 3600 + (+m[2]) * 60 + (+m[3]) + (+('0.' + (m[4] || '0'))) : NaN;
}

function parseSrt(text) {
  const out = [];
  for (const block of text.replace(/^﻿/, '').replace(/\r/g, '').split(/\n\s*\n/)) {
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

function splitChunks(text, maxWords = 7) {
  const sentences = text.split(/(?<=[.!?…;:])\s+/).map(s => s.trim()).filter(Boolean);
  const parts = [];
  for (const s of sentences) {
    const words = s.split(/\s+/);
    if (words.length <= maxWords) { parts.push(words); continue; }
    const n = Math.ceil(words.length / maxWords), size = Math.ceil(words.length / n);
    for (let i = 0; i < words.length; i += size) parts.push(words.slice(i, i + size));
  }
  const chunks = [];
  for (const words of parts) {
    const last = chunks[chunks.length - 1];
    if (last && last.length + words.length <= maxWords) last.push(...words); else chunks.push([...words]);
  }
  return chunks.map(c => c.join(' '));
}

function spread(entry, out, maxWords) {
  const chunks = splitChunks(entry.text, maxWords);
  if (!chunks.length) return;
  const weights = chunks.map(c => c.length + 2), total = weights.reduce((a, b) => a + b, 0);
  let t = entry.start;
  chunks.forEach((text, i) => {
    const d = (entry.end - entry.start) * weights[i] / total;
    out.push({ start: t, end: t + d, text });
    t += d;
  });
}

function parseTranscript(raw, opts = {}) {
  const maxWords = opts.maxWords || 7;
  const lines = raw.replace(/^﻿/, '').replace(/\r/g, '').split('\n');
  const entries = [];
  let current = null, pending = false;
  const open = (start, end, text) => { current = { start, end, lines: text ? [text] : [] }; entries.push(current); };
  for (const line of lines) {
    let m;
    if (!line.trim()) { pending = false; continue; }
    if (/^WEBVTT|^NOTE\b|^\d+$/.test(line.trim())) continue;
    if ((m = line.match(RANGE))) { open(parseTime(m[1]), parseTime(m[2]), m[3].trim()); pending = !m[3].trim(); }
    else if ((m = line.match(NAMED))) { open(parseTime(m[1]), null, m[2].trim()); pending = !m[2].trim(); }
    else if ((m = line.match(LEAD))) { open(parseTime(m[1]), null, m[2].trim()); pending = !m[2].trim(); }
    else if ((m = line.match(ONLY))) { open(parseTime(m[1]), null, ''); pending = true; }
    else if ((m = line.match(HEADER))) { open(parseTime(m[1]), null, ''); pending = true; }
    else if ((m = line.match(BARE))) { open(parseTime(m[1]), null, m[2].trim()); pending = false; }
    else if (current && (current.start !== null || !pending)) current.lines.push(line.trim());
    else open(null, null, line.trim());
  }
  for (const e of entries) e.text = e.lines.join(' ').replace(SPEAKER, '').replace(/<[^>]*>/g, '').replace(/\s+/g, ' ').trim();
  const timed = entries.filter(e => e.start !== null && !isNaN(e.start) && e.text);
  const out = [];
  const limit = opts.duration || Infinity;
  if (timed.length) {
    timed.sort((a, b) => a.start - b.start);
    timed.forEach((e, i) => {
      const words = e.text.split(/\s+/).length;
      const reading = Math.max(1.2, words * .5 + .8);
      const next = timed[i + 1] ? timed[i + 1].start : Infinity;
      if (e.end === null || isNaN(e.end) || e.end <= e.start) e.end = Math.min(next, e.start + reading);
      e.end = Math.min(e.end, limit);
      if (e.end > e.start) spread(e, out, maxWords);
    });
    return out;
  }
  const text = entries.map(e => e.text).filter(Boolean).join(' ');
  if (!text) return out;
  const a = opts.start || 0, b = opts.end || opts.duration || a + 10;
  spread({ start: a, end: Math.max(b, a + .5), text }, out, maxWords);
  return out;
}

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

const even = v => Math.max(2, Math.round(v / 2) * 2);
const RATIOS = { '9:16': [9, 16], '4:5': [4, 5], '1:1': [1, 1], '16:9': [16, 9] };

function geometry(preview) {
  const s = settings;
  const cw = Math.min(info.width, even(info.width * (1 - (s.cropL + s.cropR) / 100)));
  const ch = Math.min(info.height, even(info.height * (1 - (s.cropT + s.cropB) / 100)));
  const cx = Math.max(0, Math.min(info.width - cw, Math.round(info.width * s.cropL / 100)));
  const cy = Math.max(0, Math.min(info.height - ch, Math.round(info.height * s.cropT / 100)));
  const ratio = RATIOS[s.format];
  const original = !ratio;
  let ow, oh;
  if (ratio) {
    const short = preview || s.res === 'auto' ? 1080 : +s.res;
    const k = short / Math.min(ratio[0], ratio[1]);
    ow = even(ratio[0] * k); oh = even(ratio[1] * k);
  } else {
    const base = Math.min(cw, ch);
    const target = s.res === 'auto' ? base : +s.res;
    const k = (preview ? Math.min(1080, target) : target) / base;
    ow = even(cw * k); oh = even(ch * k);
  }
  const fit = s.fit === 'fill' ? Math.max(ow / cw, oh / ch) : Math.min(ow / cw, oh / ch);
  const k = fit * (original ? 1 : s.zoom);
  const fw = even(cw * k), fh = even(ch * k);
  const x = Math.round((ow - fw) / 2 + (original ? 0 : s.panX * ow));
  const y = Math.round((oh - fh) / 2 + (original ? 0 : s.panY * oh));
  return { cx, cy, cw, ch, ow, oh, fw, fh, x, y };
}

const resolutionLabel = (w, h) => Math.min(w, h) >= 2160 ? '4K' : `${Math.min(w, h)}p`;
const frameCount = fps => Math.max(1, Math.ceil((settings.end - settings.start) * fps));
const exportFps = () => Math.min(60, info.fps || 30);
const megabytes = bytes => bytes >= 1048576 ? `${(bytes / 1048576).toFixed(1)} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`;

function summarize() {
  const q = geometry(false), fps = exportFps();
  const count = cues.filter(c => c.end > settings.start && c.start < settings.end).length;
  $('summary').textContent = fmt(T.summary, q.ow, q.oh, resolutionLabel(q.ow, q.oh), +fps.toFixed(2), frameCount(fps), (settings.end - settings.start).toFixed(2), count);
}

function fontString(preset, fs) {
  const f = settings.font, meta = f && loadedFonts.get(f);
  const stack = f ? `"${f}", ${preset.font}` : preset.font;
  const weight = meta ? meta.weight : settings.fontBold && preset.bold !== false ? 'bold' : 'normal';
  return `${weight} ${fs}px ${stack}`;
}

function caseOf(text, preset) {
  const m = settings.caseMode;
  if (m === 'upper' || (m === 'preset' && preset.upper)) return text.toLocaleUpperCase();
  if (m === 'lower') return text.toLocaleLowerCase();
  return text;
}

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
  const label = w => caseOf(w.text, preset);
  const setFont = () => { g.font = fontString(preset, fs); };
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
  if (st.blur > .3) g.filter = `blur(${st.blur}px)`;
  const left = -width / 2;
  if (st.box) {
    const k = st.boxScale ?? 1;
    g.fillStyle = st.box;
    g.beginPath(); g.roundRect((left - fs * .14) * k, -fs * .62 * k, (width + fs * .28) * k, fs * 1.24 * k, fs * (st.radius ?? .2)); g.fill();
  }
  let shown = text;
  if (st.reveal !== undefined) shown = text.slice(0, Math.ceil(text.length * st.reveal));
  if (st.ghost) for (const [gx, gy, color] of st.ghost) { g.fillStyle = color; g.fillText(shown, left + gx * fs, gy * fs); }
  if (st.glow) { g.shadowColor = st.glow; g.shadowBlur = fs * st.glowSize; }
  else if (st.shadow) {
    g.shadowOffsetX = st.shadow[0] * fs; g.shadowOffsetY = st.shadow[1] * fs; g.shadowColor = st.shadow[2]; g.shadowBlur = st.shadow[3] * fs;
  }
  const line = (st.line || 0) * settings.outline;
  if (st.stroke && line > 0) { g.strokeStyle = st.stroke; g.lineWidth = fs * line; g.strokeText(shown, left, 0); }
  if (st.gradient) {
    const gr = g.createLinearGradient(0, -fs * .55, 0, fs * .55);
    gr.addColorStop(0, st.gradient[0]); gr.addColorStop(1, st.gradient[1]);
    g.fillStyle = gr;
  } else g.fillStyle = st.fill;
  g.fillText(shown, left, 0);
  if (st.glow) g.fillText(shown, left, 0);
  g.shadowColor = 'transparent'; g.shadowBlur = 0; g.shadowOffsetX = 0; g.shadowOffsetY = 0;
  if (st.underline) { g.fillStyle = st.underline; g.fillRect(left, fs * .42, width * (st.underlineP ?? 1), fs * .09); }
  if (st.wipe > 0) {
    g.beginPath(); g.rect(left, -fs, width * st.wipe, fs * 2); g.clip();
    g.fillStyle = st.wipeColor; g.fillText(shown, left, 0);
  }
  if (st.cursor) { g.fillStyle = st.fill; g.fillRect(left + g.measureText(shown).width + fs * .05, -fs * .45, fs * .09, fs * .9); }
  g.restore();
}

const activeCues = t => cues.filter(c => t >= c.start && t < c.end);
function drawCaptions(g, t, W, H) { for (const c of activeCues(t)) drawCaption(g, c, t, W, H); }

function drawPreview() {
  const q = geometry(true);
  if (canvas.width !== q.ow || canvas.height !== q.oh) { canvas.width = q.ow; canvas.height = q.oh; }
  ctx.fillStyle = '#000'; ctx.fillRect(0, 0, q.ow, q.oh);
  if (video.readyState >= 2) {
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

const clock = t => `${String(Math.floor(t / 60)).padStart(2, '0')}:${(t % 60).toFixed(2).padStart(5, '0')}`;

function frameLoop() {
  if (!exporting) {
    if (!video.paused && lastTime < settings.end && video.currentTime >= settings.end) {
      if (settings.loop) video.currentTime = settings.start;
      else { video.pause(); video.currentTime = settings.end; }
    }
    lastTime = video.currentTime;
    followPlayback();
    drawPreview();
    $('seek').value = video.currentTime;
    $('clock').textContent = `${clock(video.currentTime)} / ${clock(info.duration)}`;
    $('play').textContent = video.paused ? '▶' : '❚❚';
  }
  requestAnimationFrame(frameLoop);
}

function changed() {
  clearTimeout(saveTimer);
  saveTimer = setTimeout(() => api('/api/project', JSON.stringify({ settings, cues }), 'application/json').catch(e => status(e.message)), 700);
  $('trimbar').style.left = `${settings.start / info.duration * 100}%`;
  $('trimbar').style.width = `${(settings.end - settings.start) / info.duration * 100}%`;
  renderMarks();
  summarize();
}

function renderMarks() {
  $('marks').replaceChildren(...cues.map(c => el('i', { className: c.title ? 'mark free' : 'mark',
    style: `left:${c.start / info.duration * 100}%;width:${Math.max(.3, (c.end - c.start) / info.duration * 100)}%` })));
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

function seekTo(cue) {
  const t = video.paused ? cue.start + Math.min(.35, (cue.end - cue.start) * .4) : cue.start;
  video.currentTime = Math.min(t, info.duration);
  lastTime = video.currentTime;
}

function jumpCue(direction) {
  const spoken = cues.filter(c => !c.title).sort((a, b) => a.start - b.start);
  const t = video.currentTime;
  const target = direction > 0 ? spoken.find(c => c.start > t + .05) : [...spoken].reverse().find(c => c.start < t - .4);
  if (!target) return;
  select(target); seekTo(target);
  nodes.get(target)?.scrollIntoView({ block: 'nearest' });
}

function stepFrames(n) {
  video.pause();
  video.currentTime = clamp(video.currentTime + n / exportFps(), 0, info.duration);
  lastTime = video.currentTime;
}

function nudge(seconds) {
  video.currentTime = clamp(video.currentTime + seconds, 0, info.duration);
  lastTime = video.currentTime;
}

function followPlayback() {
  const live = activeCues(video.currentTime);
  const key = live.map(c => cues.indexOf(c)).join();
  if (key === liveKey) return;
  liveKey = key;
  for (const [c, n] of nodes) n.classList.toggle('live', live.includes(c));
  const spoken = live.find(c => !c.title);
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
      if (!wasSelected || !activeCues(video.currentTime).includes(cue)) seekTo(cue);
    });
    nodes.set(cue, node);
    return node;
  }));
  $('list').scrollTop = scroll;
}

function addCue(title, at) {
  video.pause();
  const length = title ? 4 : 2;
  let start = at ?? video.currentTime;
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

const idOf = family => family.trim().toLowerCase().replace(/\s+/g, '-');

async function registerFont(family, url, weight) {
  if (loadedFonts.has(family)) return loadedFonts.get(family);
  const face = new FontFace(family, `url(${url})`, { weight: String(weight) });
  await face.load();
  document.fonts.add(face);
  const meta = { weight, url };
  loadedFonts.set(family, meta);
  return meta;
}

async function ensureFont(family) {
  if (loadedFonts.has(family)) return loadedFonts.get(family);
  const saved = fontCatalog.saved.find(f => idOf(f.family) === idOf(family));
  if (saved) return registerFont(family, saved.url, saved.weight);
  if (fontCatalog.installed.includes(family)) return null;
  const got = await api('/api/fonts/get', JSON.stringify({ family }), 'application/json');
  if (!fontCatalog.saved.some(f => f.family === got.family)) fontCatalog.saved.push(got);
  return registerFont(family, got.url, got.weight);
}

async function chooseFont(family) {
  try {
    if (family) await ensureFont(family);
    settings.font = family;
    $('fontStatus').textContent = T.fontUsing + (family || T.fontPreset);
    changed();
  } catch (e) { $('fontStatus').textContent = T.fontFail; }
}

let fontObserver;

function fontRow(family, kind) {
  const sample = el('span', { className: 'sample', textContent: cues.find(c => !c.title)?.text.slice(0, 28) || T.sample });
  const row = el('button', { className: 'font' + (settings.font === family ? ' on' : ''), onclick: () => chooseFont(family).then(renderFonts) },
    el('b', { textContent: family }), sample);
  row.dataset.family = family;
  if (kind === 'installed') sample.style.fontFamily = `"${family}"`;
  else if (loadedFonts.has(family)) sample.style.fontFamily = `"${family}"`;
  else { row.dataset.lazy = '1'; fontObserver?.observe(row); }
  return row;
}

function renderFonts() {
  const query = $('fontSearch').value.trim().toLowerCase();
  const match = n => !query || n.toLowerCase().includes(query);
  fontObserver?.disconnect();
  fontObserver = new IntersectionObserver(entries => {
    for (const e of entries) {
      if (!e.isIntersecting) continue;
      fontObserver.unobserve(e.target);
      const family = e.target.dataset.family;
      ensureFont(family).then(() => { e.target.querySelector('.sample').style.fontFamily = `"${family}"`; }).catch(() => {});
    }
  }, { root: $('fontList'), rootMargin: '120px' });
  const saved = fontCatalog.saved.map(f => f.family).filter(match);
  const popular = fontCatalog.popular.filter(match).filter(f => !saved.includes(f));
  const installed = fontCatalog.installed.filter(match).slice(0, 80);
  const section = (title, items, kind) => items.length ? [el('h4', { textContent: title }), ...items.map(f => fontRow(f, kind))] : [];
  $('fontList').replaceChildren(...section(T.fontSaved, saved, 'saved'), ...section(T.fontSuggested, popular, 'popular'), ...section(T.fontInstalled, installed, 'installed'));
}

async function loadFonts() {
  fontCatalog = await api('/api/fonts');
  fontCatalog.saved = fontCatalog.saved || [];
  if (settings.font) await ensureFont(settings.font).catch(() => {});
  $('fontStatus').textContent = T.fontUsing + (settings.font || T.fontPreset);
  renderFonts();
  if (!fontCatalog.fresh) {
    try {
      const live = await api('/api/fonts/refresh', '');
      fontCatalog.popular = live.popular;
      renderFonts();
    } catch (e) {}
  }
}

async function uploadFont(file) {
  const bytes = await file.arrayBuffer();
  const got = await api(`/api/fonts/upload?name=${encodeURIComponent(file.name)}`, bytes, 'application/octet-stream');
  fontCatalog.saved = fontCatalog.saved.filter(f => f.family !== got.family).concat(got);
  await registerFont(got.family, got.url, got.weight);
  await chooseFont(got.family);
  renderFonts();
}

const status = text => { $('status').textContent = text; };

async function exportVideo() {
  if (exporting) return;
  exporting = true; abort = false; video.pause();
  $('export').disabled = true; $('cancel').hidden = false; $('reveal').hidden = true; $('progress').value = 0;
  try {
    const q = geometry(false), fps = exportFps();
    const start = settings.start, end = settings.end;
    const frames = frameCount(fps);
    status(fmt(T.rendering, 0, frames, 0));
    await api('/api/export/start', JSON.stringify({ ...q, start, end, fps, blurBackground: settings.fit === 'blur' && settings.format !== 'original',
      blur: Math.round(settings.blur * q.ow / 1080), codec: settings.codec, qp: +settings.qp }), 'application/json');
    const layer = el('canvas', { width: q.ow, height: q.oh }), g = layer.getContext('2d');
    const png = () => new Promise(resolve => layer.toBlob(resolve, 'image/png'));
    const blank = await png();
    for (let i = 0; i < frames; i++) {
      if (abort) throw new Error(T.cancelled);
      const t = start + i / fps;
      let frame = blank;
      if (activeCues(t).length) { g.clearRect(0, 0, q.ow, q.oh); drawCaptions(g, t, q.ow, q.oh); frame = await png(); }
      await api('/api/export/frame', frame, 'image/png');
      $('progress').value = (i + 1) / frames * 100;
      status(fmt(T.rendering, i + 1, frames, Math.round((i + 1) / frames * 100)));
    }
    status(T.encoding);
    const r = await api('/api/export/finish', '');
    const detail = r.width ? ` — ${fmt(T.result, r.width, r.height, r.label, r.frames, r.seconds.toFixed(2), megabytes(r.bytes))}` : ` — ${megabytes(r.bytes)}`;
    status(T.done + r.output + detail);
    $('reveal').hidden = false;
  } catch (e) {
    await api('/api/export/cancel', '').catch(() => {});
    status(e.message);
    $('progress').value = 0;
  } finally {
    exporting = false; $('export').disabled = false; $('cancel').hidden = true;
  }
}

function applyImported(parsed) {
  if (!parsed.length) { status(T.nothing); return false; }
  if (cues.some(c => !c.title) && !confirm(T.replace)) return false;
  cues = [...parsed, ...cues.filter(c => c.title)];
  selected = null; renderList(); renderFonts(); changed();
  status(fmt(T.imported, parsed.length));
  return true;
}

function transcriptOptions() {
  return { start: settings.start, end: settings.end, duration: info.duration };
}

async function readText(file) {
  const bytes = await file.arrayBuffer();
  try { return new TextDecoder('utf-8', { fatal: true }).decode(bytes); } catch (x) { return new TextDecoder('windows-1252').decode(bytes); }
}

function setVolume() {
  video.volume = +$('volume').value;
  video.muted = video.volume === 0 ? true : video.muted;
  $('mute').textContent = video.muted ? '🔇' : '🔊';
  try { localStorage.setItem('clipknife.volume', String(video.volume)); } catch (e) {}
}

async function init() {
  info = await api('/api/state');
  T = TEXT[info.language] || TEXT.en;
  document.documentElement.lang = info.language;
  for (const e of document.querySelectorAll('[data-t]')) e.textContent = T[e.dataset.t];
  for (const e of document.querySelectorAll('[data-p]')) e.placeholder = T[e.dataset.p];
  for (const e of document.querySelectorAll('[data-title]')) e.title = T[e.dataset.title];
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
  $('codec').replaceChildren(...info.codecs.map(c => el('option', { value: c.id, textContent: c.label })));
  if (!info.codecs.some(c => c.id === settings.codec) && info.codecs.length) settings.codec = info.codecs[0].id;
  $('seek').max = info.duration;
  bindSettings(); renderPresets(); renderList(); changed();
  loadFonts().catch(() => { $('fontStatus').textContent = T.fontFail; });

  let proxied = false;
  video.onerror = async () => {
    if (proxied) return;
    proxied = true; status(T.proxy);
    try { await api('/api/proxy', ''); video.src = `/media?t=${token}&proxy=1`; status(''); } catch (e) { status(e.message); }
  };
  video.src = `/media?t=${token}`;
  try { const v = parseFloat(localStorage.getItem('clipknife.volume')); if (v >= 0 && v <= 1) $('volume').value = v; } catch (e) {}
  setVolume();

  $('play').onclick = () => {
    if (!video.paused) return video.pause();
    if (video.ended || Math.abs(video.currentTime - settings.end) < .1) video.currentTime = settings.start;
    lastTime = video.currentTime;
    video.play();
  };
  $('seek').oninput = e => { video.currentTime = lastTime = +e.target.value; };
  $('prevCue').onclick = () => jumpCue(-1);
  $('nextCue').onclick = () => jumpCue(1);
  $('frameBack').onclick = () => stepFrames(-1);
  $('frameFwd').onclick = () => stepFrames(1);
  $('rate').onchange = e => { video.playbackRate = +e.target.value; };
  $('volume').oninput = () => { if (video.muted && +$('volume').value > 0) video.muted = false; setVolume(); };
  $('mute').onclick = () => { video.muted = !video.muted; setVolume(); };
  $('full').onclick = () => { if (document.fullscreenElement) document.exitFullscreen(); else $('view').requestFullscreen(); };
  addEventListener('keydown', e => {
    if (e.target.closest('input, textarea, select, button')) {
      if (e.key === 'Escape') e.target.blur();
      return;
    }
    if (e.ctrlKey || e.metaKey || e.altKey) return;
    const k = e.key.toLowerCase();
    if (e.code === 'Space' || k === 'k') { e.preventDefault(); $('play').click(); }
    else if (k === 'n') { e.preventDefault(); addCue(false); }
    else if (k === 'j') nudge(-5);
    else if (k === 'l') nudge(5);
    else if (k === 'arrowleft') { e.preventDefault(); if (e.shiftKey) nudge(-1); else stepFrames(-1); }
    else if (k === 'arrowright') { e.preventDefault(); if (e.shiftKey) nudge(1); else stepFrames(1); }
    else if (k === '[') jumpCue(-1);
    else if (k === ']') jumpCue(1);
    else if (k === 'm') $('mute').click();
    else if (k === 'f') $('full').click();
  });
  $('setStart').onclick = () => setTrim(video.currentTime, settings.end);
  $('setEnd').onclick = () => setTrim(settings.start, video.currentTime);
  $('resetTrim').onclick = () => setTrim(0, info.duration);
  $('start').onchange = e => setTrim(+e.target.value, settings.end);
  $('end').onchange = e => setTrim(settings.start, +e.target.value);
  $('file').onchange = async e => {
    const file = e.target.files[0];
    e.target.value = '';
    if (!file) return;
    const text = await readText(file);
    let parsed = /\.txt$/i.test(file.name) ? [] : parseSrt(text);
    if (!parsed.length) parsed = parseTranscript(text, transcriptOptions());
    applyImported(parsed);
  };
  $('paste').onclick = () => { $('pasteText').value = ''; $('pasteDialog').showModal(); $('pasteText').focus(); };
  $('pasteCancel').onclick = () => $('pasteDialog').close();
  $('pasteOk').onclick = () => {
    const text = $('pasteText').value;
    let parsed = parseSrt(text);
    if (!parsed.length) parsed = parseTranscript(text, transcriptOptions());
    if (applyImported(parsed)) $('pasteDialog').close();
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
  $('fontSearch').oninput = renderFonts;
  $('fontReset').onclick = () => chooseFont('').then(renderFonts);
  $('fontFile').onchange = async e => {
    const file = e.target.files[0];
    e.target.value = '';
    if (file) await uploadFont(file).catch(x => { $('fontStatus').textContent = x.message; });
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
