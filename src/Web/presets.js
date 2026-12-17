'use strict';

const clamp = (v, a = 0, b = 1) => Math.max(a, Math.min(b, v));
const easeOut = v => 1 - Math.pow(1 - clamp(v), 3);
const backOut = v => { v = clamp(v) - 1; return 1 + v * v * (2.7 * v + 1.7); };

const PRESETS = [
  { id: 'pop', name: 'Pop Punch', font: 'Impact, "Arial Black", sans-serif', size: .095, words: 3, upper: true, gap: .55,
    color: '#ffffff', accent: '#ffe600',
    block: t => ({ scale: .75 + .25 * backOut(t / .18) }),
    word: w => ({ fill: w.active ? w.accent : w.color, stroke: '#000', line: .17, scale: w.active ? 1 + .14 * backOut(w.t / .15) : 1 }) },

  { id: 'karaoke', name: 'Karaoke', font: '"Arial Black", "Segoe UI Black", sans-serif', size: .066, words: 6,
    color: '#ffffff', accent: '#39ff88',
    word: w => ({ fill: w.color, stroke: '#000', line: .16, wipe: w.past ? 1 : w.active ? w.p : 0, wipeColor: w.accent }) },

  { id: 'box', name: 'Word Box', font: '"Segoe UI Black", "Arial Black", sans-serif', size: .072, words: 4, upper: true,
    color: '#ffffff', accent: '#7c3aed',
    word: w => ({ fill: '#fff', stroke: w.active ? null : '#000', line: .15, box: w.active ? w.accent : null,
      boxScale: .8 + .2 * backOut(w.t / .16) }) },

  { id: 'single', name: 'One Word', font: 'Impact, "Arial Black", sans-serif', size: .15, words: 1, upper: true,
    color: '#ffffff', accent: '#ff3d71',
    word: w => ({ fill: w.i % 3 === 2 ? w.accent : w.color, stroke: '#000', line: .15,
      scale: .4 + .6 * backOut(w.t / .2), rot: (w.i % 2 ? 1 : -1) * .05 * (1 - easeOut(w.t / .25)) }) },

  { id: 'neon', name: 'Neon Glow', font: '"Bahnschrift", "Trebuchet MS", sans-serif', size: .075, words: 4, upper: true,
    color: '#ffffff', accent: '#00e5ff',
    word: w => ({ fill: w.active ? '#fff' : w.color, glow: w.accent, glowSize: w.active ? .55 + .15 * Math.sin(w.now * 12) : .22,
      stroke: w.accent, line: .04, alpha: w.active || w.past ? 1 : .55 }) },

  { id: 'type', name: 'Typewriter', font: 'Consolas, "Courier New", monospace', size: .058, words: 7,
    color: '#f5f5f5', accent: '#4ade80', panel: 'rgba(8,10,14,.82)',
    word: w => ({ fill: w.active ? w.accent : w.color, reveal: w.past ? 1 : w.active ? clamp(w.p * 1.6) : 0, cursor: w.active }) },

  { id: 'rise', name: 'Rise Up', font: '"Segoe UI Black", "Arial Black", sans-serif', size: .074, words: 4,
    color: '#ffffff', accent: '#ffb020',
    word: w => ({ fill: w.active ? w.accent : w.color, stroke: '#111', line: .12,
      alpha: w.active || w.past ? easeOut(w.t / .22) : 0, dy: w.active ? (1 - easeOut(w.t / .25)) * w.fs * .8 : 0 }) },

  { id: 'clean', name: 'Clean Pill', font: '"Segoe UI Semibold", "Segoe UI", Arial, sans-serif', size: .05, words: 9,
    color: '#ffffff', accent: '#ffd54a', panel: 'rgba(0,0,0,.66)',
    block: t => ({ alpha: easeOut(t / .15), dy: (1 - easeOut(t / .2)) * 18 }),
    word: w => ({ fill: w.active ? w.accent : w.color }) },

  { id: 'shake', name: 'Impact Shake', font: 'Impact, "Arial Black", sans-serif', size: .11, words: 2, upper: true, gap: .55,
    color: '#ffffff', accent: '#ff2d2d',
    word: w => { const k = w.active ? Math.max(0, 1 - w.t / .3) : 0;
      return { fill: w.active ? w.accent : w.color, stroke: w.active ? '#fff' : '#000', line: .13,
        dx: Math.sin(w.now * 95) * k * w.fs * .09, dy: Math.cos(w.now * 78) * k * w.fs * .07, scale: 1 + .3 * k }; } },

  { id: 'wave', name: 'Rainbow Wave', font: '"Comic Sans MS", "Segoe UI Black", sans-serif', size: .074, words: 4, gap: .5,
    color: '#ffffff', accent: '#ff5fd2',
    word: w => ({ fill: `hsl(${(w.now * 140 + w.i * 55) % 360} 95% 64%)`, stroke: '#1b1030', line: .17,
      dy: Math.sin(w.now * 7 + w.i * .9) * w.fs * .1, scale: w.active ? 1.14 : 1 }) },

  { id: 'marker', name: 'Highlighter', font: '"Segoe UI Black", "Arial Black", sans-serif', size: .068, words: 4, upper: true,
    color: '#ffffff', accent: '#ffe600',
    word: w => ({ fill: w.active ? '#111' : w.color, stroke: w.active ? null : '#000', line: .14, box: w.active ? w.accent : null,
      boxScale: .9 + .1 * easeOut(w.t / .12), radius: .08 }) },

  { id: 'sunset', name: 'Sunset Gradient', font: '"Segoe UI Black", "Arial Black", sans-serif', size: .078, words: 3, upper: true,
    color: '#ff9a3c', accent: '#ff3d8b',
    block: t => ({ scale: .85 + .15 * backOut(t / .2) }),
    word: w => ({ gradient: w.active ? ['#fff176', w.accent] : [w.color, w.accent], stroke: '#2a0b1f', line: .15, shadow: [0, .05, '#000a', .08] }) },

  { id: 'hollow', name: 'Hollow Outline', font: 'Impact, "Arial Black", sans-serif', size: .092, words: 2, upper: true,
    color: '#ffffff', accent: '#00f0ff',
    word: w => ({ fill: w.active ? w.accent : 'rgba(0,0,0,0)', stroke: w.active ? '#fff' : w.color, line: .07,
      scale: w.active ? 1 + .1 * backOut(w.t / .15) : 1 }) },

  { id: 'retro', name: 'Retro 3D', font: '"Arial Black", Impact, sans-serif', size: .08, words: 3, upper: true,
    color: '#fff3b0', accent: '#ff5d8f',
    word: w => ({ fill: w.active ? w.accent : w.color, stroke: '#1a1033', line: .1,
      shadow: [.06, .06, '#5b2bd9', 0], dy: w.active ? -w.fs * .04 * Math.sin(w.now * 10) : 0 }) },

  { id: 'glitch', name: 'Glitch', font: '"Bahnschrift", "Arial Black", sans-serif', size: .075, words: 3, upper: true,
    color: '#ffffff', accent: '#00ffd5',
    word: w => { const k = w.active ? Math.max(0, 1 - w.t / .35) : 0, j = Math.sin(w.now * 120) * k;
      return { fill: w.color, stroke: '#000', line: .1, ghost: [[-.05 * k - .015, j * .03, '#ff2a6d'], [.05 * k + .015, -j * .03, '#05d9e8']],
        dx: j * w.fs * .05 }; } },

  { id: 'bounce', name: 'Bounce', font: '"Segoe UI Black", "Arial Black", sans-serif', size: .076, words: 3, upper: true, gap: .45,
    color: '#ffffff', accent: '#5eead4',
    word: w => { const k = w.active || w.past ? backOut(w.t / .3) : 0;
      return { fill: w.active ? w.accent : w.color, stroke: '#0b3b36', line: .15, alpha: w.active || w.past ? 1 : 0,
        dy: (w.active ? -Math.abs(Math.sin(w.t * 9)) * w.fs * .22 * Math.max(0, 1 - w.t / .7) : 0), scale: .6 + .4 * clamp(k, 0, 1.3) }; } },

  { id: 'cinema', name: 'Cinema', font: 'Georgia, "Times New Roman", serif', size: .052, words: 8,
    color: '#f4f1e8', accent: '#ffd479', bold: false,
    block: t => ({ alpha: easeOut(t / .3) }),
    word: w => ({ fill: w.active ? w.accent : w.color, shadow: [0, .04, '#000d', .1] }) },

  { id: 'comic', name: 'Comic Pop', font: 'Bangers, "Comic Sans MS", "Arial Black", sans-serif', size: .092, words: 3, upper: true, gap: .4,
    color: '#fff200', accent: '#ff3b3b',
    word: w => ({ fill: w.active ? w.accent : w.color, stroke: '#000', line: .16, shadow: [.045, .045, '#000', 0],
      rot: (w.i % 2 ? 1 : -1) * .045, scale: w.active ? 1 + .18 * backOut(w.t / .15) : 1 }) },

  { id: 'underline', name: 'Underline Sweep', font: '"Segoe UI Semibold", "Segoe UI", Arial, sans-serif', size: .06, words: 5,
    color: '#ffffff', accent: '#ff5a5f',
    word: w => ({ fill: w.color, shadow: [0, .03, '#000b', .06], underline: w.active ? w.accent : w.past ? 'rgba(255,255,255,.35)' : null, underlineP: w.active ? easeOut(w.p * 3) : 1 }) },

  { id: 'focus', name: 'Focus In', font: '"Segoe UI Black", "Arial Black", sans-serif', size: .072, words: 3, upper: true,
    color: '#ffffff', accent: '#a5f3fc',
    word: w => ({ fill: w.active ? w.accent : w.color, stroke: '#000', line: .12, blur: w.active || w.past ? (1 - easeOut(w.t / .25)) * w.fs * .25 : 0,
      alpha: w.active || w.past ? easeOut(w.t / .2) : 0, scale: 1.25 - .25 * easeOut(w.t / .25) }) },

  { id: 'spotlight', name: 'Spotlight', font: '"Segoe UI Black", "Arial Black", sans-serif', size: .07, words: 5, upper: true,
    color: '#ffffff', accent: '#ffffff',
    word: w => ({ fill: '#fff', glow: w.active ? '#fff' : null, glowSize: .4, stroke: '#000', line: .1,
      alpha: w.active ? 1 : .32, scale: w.active ? 1.18 : 1 }) },

  { id: 'label', name: 'Soft Label', font: '"Segoe UI Semibold", "Segoe UI", Arial, sans-serif', size: .056, words: 4,
    color: '#ffffff', accent: '#2dd4bf',
    word: w => ({ fill: w.active ? '#04201c' : '#fff', box: w.active ? w.accent : 'rgba(10,12,16,.7)', radius: .3,
      boxScale: w.active ? .92 + .08 * backOut(w.t / .15) : 1 }) },

  { id: 'fire', name: 'Fire', font: 'Impact, "Arial Black", sans-serif', size: .098, words: 2, upper: true,
    color: '#ffd23f', accent: '#ff3b00',
    word: w => ({ gradient: w.active ? ['#fff3a0', '#ff3b00'] : ['#ffd23f', '#ff6a00'], stroke: '#3a0a00', line: .14,
      glow: '#ff5a00', glowSize: w.active ? .5 + .12 * Math.sin(w.now * 18) : .18, dy: w.active ? Math.sin(w.now * 25) * w.fs * .015 : 0 }) },

  { id: 'subtitle', name: 'Classic Subtitle', font: 'Arial, "Segoe UI", sans-serif', size: .05, words: 9,
    color: '#ffffff', accent: '#ffe27a',
    word: w => ({ fill: w.active ? w.accent : w.color, shadow: [0, .035, '#000c', .09], stroke: '#000', line: .06 }) },

  { id: 'block', name: 'Block Highlight', font: '"Segoe UI Black", "Arial Black", sans-serif', size: .07, words: 4, upper: true,
    color: '#ffffff', accent: '#ffffff',
    word: w => ({ fill: w.active ? '#111' : '#fff', box: w.active ? '#fff' : null, radius: .08, stroke: w.active ? null : '#000', line: .12,
      boxScale: w.active ? .94 + .06 * backOut(w.t / .12) : 1 }) },

  { id: 'fade', name: 'Soft Fade', font: '"Segoe UI Light", "Segoe UI", Arial, sans-serif', size: .062, words: 6, bold: false,
    color: '#ffffff', accent: '#ffffff', gap: .4,
    block: t => ({ alpha: easeOut(t / .2) }),
    word: w => ({ fill: '#fff', alpha: easeOut(w.t / .28), dy: (1 - easeOut(w.t / .28)) * w.fs * .12, shadow: [0, .05, '#0009', .14] }) },

  { id: 'duo', name: 'Duotone', font: '"Segoe UI Black", "Arial Black", sans-serif', size: .076, words: 3, upper: true,
    color: '#ff4fa3', accent: '#39e1ff',
    word: w => ({ fill: w.active ? w.accent : w.color, stroke: '#1a0b2e', line: .16, shadow: [.04, .04, '#1a0b2e', 0],
      scale: w.active ? 1 + .12 * backOut(w.t / .14) : 1 }) },
];
