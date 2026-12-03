// Caption presets. To create a new one, add an object to PRESETS.
//
//   size     font size as a fraction of the frame's short side
//   words    maximum words on screen at once
//   upper    force upper case
//   gap      space between words, as a fraction of the font size (default .32)
//   block(t) optional transform of the whole group; t = seconds since the group appeared
//   word(w)  style of each word. w = { active, past, t (seconds since the word started),
//            p (0..1 progress through the word), i, now, color, accent, fs (font size in px) }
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
];
