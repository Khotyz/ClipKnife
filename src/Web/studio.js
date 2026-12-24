'use strict';

const TEXT = {
  en: {
    setStart: 'Start here', setEnd: 'End here', start: 'Start (s)', end: 'End (s)', reset: 'Reset',
    import: 'Import SRT / TXT', paste: 'Paste transcript', add: 'Caption', addTitle: 'Free text', saveSrt: 'Save SRT',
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
normalize: 'Normalize loudness', denoise: 'Reduce background noise', cutSilence: 'Remove silent parts', analyzing: 'Looking for silence…', tip_s_normalize: 'Evens out the volume of the exported video', tip_s_denoise: 'Cleans steady noise such as hiss, fans and hum. Voices keep their quality', tip_s_cutSilence: 'Cuts every pause longer than half a second from the export. The captions stay in sync',
    exportBtn: 'Export video', cancel: 'Cancel', reveal: 'Show in folder',
    same: 'Global preset', free: 'free text', del: 'Delete', below: '+ Below',
    rendering: 'Rendering frame {0} of {1} ({2}%) — keep this window open', encoding: 'Finishing the file…',
    done: 'Saved: ', result: '{0}×{1} ({2}) · {3} frames · {4} s · {5}',
    summary: '{0}×{1} · {2} · {3} fps · {4} frames · {5} s · {6} captions',
    cancelled: 'Cancelled.', proxy: 'Preparing a preview copy of this video…', replace: 'Replace the current captions?', newText: 'Your text',
    lost: 'Lost connection to ClipKnife. Is the app still open?',
    prevCue: 'Previous caption', nextCue: 'Next caption', frameBack: 'Previous frame', frameFwd: 'Next frame', speed: 'Speed', loop: 'Loop trim', mute: 'Mute', fullscreen: 'Fullscreen',
    captions: 'Captions', timing: 'Timing', colors: 'Colors', tab_style: 'Style', tab_font: 'Font', tab_frame: 'Frame', tab_export: 'Export',
    keysTitle: 'Keyboard shortcuts', k_undo: 'Undo or redo', tip_theme: 'Theme', theme_system: 'Follow the system', theme_light: 'Light', theme_dark: 'Dark', heavyTitle: 'Large video: optimizing the preview', heavyBody: 'This file is heavy for a browser, so ClipKnife is making a lighter copy for smooth editing. You can keep working, and the export always uses your original file.', heavySkip: 'Keep the original', heavySkipTip: 'Stop making the lighter copy and keep using the original file', heavyReady: 'Smooth preview ready. The export still uses the original file.', heavyFail: 'Could not create the lighter preview.', undone: 'Undone', redone: 'Redone', k_play: 'Play or pause', k_jump: 'Back or forward 5 seconds', k_frame: 'Previous or next frame', k_second: 'Back or forward 1 second',
    k_cue: 'Previous or next caption', k_drag: 'Turn dragging on the video on or off', k_new: 'New caption at the current time', k_mute: 'Mute', k_full: 'Fullscreen', k_help: 'This list',
    tip_play: 'Play or pause · Space or K', tip_prevCue: 'Previous caption · [', tip_nextCue: 'Next caption · ]', tip_frameBack: 'Previous frame · Left arrow', tip_frameFwd: 'Next frame · Right arrow',
    tip_rate: 'Playback speed', tip_mute: 'Mute · M', tip_volume: 'Volume', tip_loop: 'Loop the trimmed part while playing', tip_full: 'Fullscreen · F', tip_seek: 'Drag to move through the video',
    tip_setStart: 'Use the current time as the start of the clip', tip_setEnd: 'Use the current time as the end of the clip', tip_start: 'Where the clip starts, in seconds', tip_end: 'Where the clip ends, in seconds',
    tip_resetTrim: 'Use the whole video again', tip_help: 'Keyboard shortcuts · ?',
    tip_add: 'Add a caption at the current time · N', tip_addTitle: 'Add free text that stays on screen, such as a title', tip_file: 'Import captions from an SRT, VTT or TXT file', tip_paste: 'Paste a transcript or subtitles from the clipboard',
    tip_saveSrt: 'Save the captions as an SRT file', tip_shift: 'Seconds to move every caption. Negative values move them earlier', tip_applyShift: 'Move all captions by this amount',
    tip_tab_style: 'Preset, size, position and colors of the captions', tip_tab_font: 'Pick, search or add the caption font', tip_tab_frame: 'Format, fit, zoom, position and crop of the video', tip_tab_export: 'Resolution, codec and quality of the final file',
    tip_fontSearch: 'Search the font lists', tip_fontReset: 'Go back to the font of the preset', tip_fontFile: 'Add your own font file (TTF, OTF, WOFF or WOFF2)', tip_fontBold: 'Use bold for preset and installed fonts',
    tip_s_scale: 'Makes all captions bigger or smaller', tip_s_posY: 'Moves captions up or down. You can also drag a caption on the video', tip_s_outline: 'Thickness of the text outline', tip_s_words: 'How many words show at once. 0 uses the preset value',
    tip_s_caseMode: 'Force uppercase or lowercase, or keep the text as typed', tip_s_custom: 'Ignore the preset colors and use the two colors below', tip_s_color: 'Main text color', tip_s_accent: 'Color of the highlighted word',
    tip_s_format: 'Shape of the exported video', tip_s_fit: 'What to do when the video does not match the format', tip_s_zoom: 'Enlarge the video inside the frame', tip_s_panX: 'Move the video left or right', tip_s_panY: 'Move the video up or down',
    tip_s_blur: 'Strength of the blurred background', tip_s_crop: 'Cut this edge off the video before framing', tip_s_res: 'Height of the short side of the exported video', tip_s_codec: 'Video codec and the encoder that will be used', tip_s_qp: 'Higher quality makes bigger files',
    tip_export: 'Render the captions and save the video', tip_cancel: 'Stop the export', tip_reveal: 'Show the exported file in its folder', tip_summary: 'What the exported file will be',
    tip_preset: 'Apply the {0} look to all captions', tip_cueStart: 'When this caption appears, in seconds', tip_cueEnd: 'When this caption disappears, in seconds', tip_cuePreset: 'Use another preset only for this caption',
    tip_below: 'Add a caption right after this one', tip_delete: 'Delete this caption', tip_font: 'Use {0} for the captions',
    posX: 'Horizontal position',     fxExtra: 'Extra effects', fxHint: 'Stacks on top of any preset', fxShake: 'Shake', fxMisalign: 'Misalignment', fxFloat: 'Float', fxSpeed: 'Effect speed', fxTarget: 'Apply to',
    fxTargetWords: 'Every word', fxTargetActive: 'Active word only', fxTargetBlock: 'Whole caption',
    tip_s_fxShake: 'Makes the text tremble, like a hand-held, hyper-edited caption', tip_s_fxMisalign: 'Scatters each word a little (position, tilt and size) so the caption is not perfectly aligned',
    tip_s_fxFloat: 'Words bob up and down smoothly', tip_s_fxSpeed: 'How fast shake and float move', tip_s_fxTarget: 'Which text the shake and float act on. Misalignment always affects each word',
    fxTitle: 'Outline, shadow and background', outlineOn: 'Custom outline color', shadow: 'Shadow', shadowPreset: 'Preset default', shadowNone: 'None', shadowSoft: 'Soft (modern)', shadowDrop: 'Hard drop', shadowGlow: 'Glow',
    shadowAmount: 'Shadow strength', backdrop: 'Background', backdropPreset: 'Preset default', backdropNone: 'None', backdropBox: 'Box', backdropRounded: 'Rounded box', backdropPill: 'Pill per line',
    backdropColor: 'Background color', backdropOpacity: 'Background opacity',
    tip_s_outlineOn: 'Use your own outline color instead of the preset one', tip_s_outlineColor: 'Outline color', tip_s_shadow: 'Shadow style behind the text or background. Soft is a layered, modern shadow',
    tip_s_shadowAmount: 'How big and dark the shadow is', tip_s_backdrop: 'Draw a box behind the caption to keep it readable on busy video', tip_s_backdropColor: 'Background color', tip_s_backdropOpacity: 'How solid the background is',
    posTitle: 'Position', resetPosition: 'Reset position',
    tip_dragMode: 'Drag captions directly on the video. Hold Shift to move freely, without snapping', tip_resetPosition: 'Put the selected caption back at the default position. With none selected, resets the default position',
    tip_anchor: 'Place the caption here. With a caption selected it moves only that one, otherwise it moves them all', tip_s_posX: 'Moves captions left or right',
    pasteTitle: 'Paste a transcript', pasteHint: 'Accepts SRT, VTT, lines like [00:01:02.500 --> 00:01:05.000] text, lines starting with a time (00:12 text), speaker lines such as Speaker 1 (00:12): text, or plain text that is spread evenly across the trim.',
    importBtn: 'Import', closeBtn: 'Close', imported: '{0} captions imported.', nothing: 'No text found.'
  },
  'pt-BR': {
    setStart: 'Começar aqui', setEnd: 'Terminar aqui', start: 'Início (s)', end: 'Fim (s)', reset: 'Limpar',
    import: 'Importar SRT / TXT', paste: 'Colar transcrição', add: 'Legenda', addTitle: 'Texto livre', saveSrt: 'Salvar SRT',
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
normalize: 'Normalizar o volume', denoise: 'Reduzir ruído de fundo', cutSilence: 'Remover trechos em silêncio', analyzing: 'Procurando silêncio…', tip_s_normalize: 'Equaliza o volume do vídeo exportado', tip_s_denoise: 'Limpa ruídos constantes como chiado, ventoinhas e zumbido. As vozes mantêm a qualidade', tip_s_cutSilence: 'Corta da exportação toda pausa maior que meio segundo. As legendas continuam sincronizadas',
    exportBtn: 'Exportar vídeo', cancel: 'Cancelar', reveal: 'Mostrar na pasta',
    same: 'Preset geral', free: 'texto livre', del: 'Apagar', below: '+ Abaixo',
    rendering: 'Renderizando quadro {0} de {1} ({2}%) — mantenha esta janela aberta', encoding: 'Finalizando o arquivo…',
    done: 'Salvo: ', result: '{0}×{1} ({2}) · {3} quadros · {4} s · {5}',
    summary: '{0}×{1} · {2} · {3} fps · {4} quadros · {5} s · {6} legendas',
    cancelled: 'Cancelado.', proxy: 'Preparando uma cópia de prévia deste vídeo…', replace: 'Substituir as legendas atuais?', newText: 'Seu texto',
    lost: 'Sem conexão com o ClipKnife. O app ainda está aberto?',
    prevCue: 'Legenda anterior', nextCue: 'Próxima legenda', frameBack: 'Quadro anterior', frameFwd: 'Próximo quadro', speed: 'Velocidade', loop: 'Repetir o corte', mute: 'Mudo', fullscreen: 'Tela cheia',
    captions: 'Legendas', timing: 'Tempo', colors: 'Cores', tab_style: 'Estilo', tab_font: 'Fonte', tab_frame: 'Quadro', tab_export: 'Exportar',
    keysTitle: 'Atalhos de teclado', k_undo: 'Desfazer ou refazer', tip_theme: 'Tema', theme_system: 'Seguir o sistema', theme_light: 'Claro', theme_dark: 'Escuro', heavyTitle: 'Vídeo grande: otimizando a prévia', heavyBody: 'Este arquivo é pesado para o navegador, então o ClipKnife está criando uma cópia mais leve para editar sem travar. Você pode continuar trabalhando, e a exportação sempre usa o arquivo original.', heavySkip: 'Manter o original', heavySkipTip: 'Para de criar a cópia leve e continua usando o arquivo original', heavyReady: 'Prévia fluida pronta. A exportação continua usando o original.', heavyFail: 'Não foi possível criar a prévia mais leve.', undone: 'Desfeito', redone: 'Refeito', k_play: 'Play ou pausa', k_jump: 'Voltar ou avançar 5 segundos', k_frame: 'Quadro anterior ou próximo', k_second: 'Voltar ou avançar 1 segundo',
    k_cue: 'Legenda anterior ou próxima', k_drag: 'Liga ou desliga o arrastar no vídeo', k_new: 'Nova legenda no tempo atual', k_mute: 'Mudo', k_full: 'Tela cheia', k_help: 'Esta lista',
    tip_play: 'Play ou pausa · Espaço ou K', tip_prevCue: 'Legenda anterior · [', tip_nextCue: 'Próxima legenda · ]', tip_frameBack: 'Quadro anterior · Seta esquerda', tip_frameFwd: 'Próximo quadro · Seta direita',
    tip_rate: 'Velocidade de reprodução', tip_mute: 'Mudo · M', tip_volume: 'Volume', tip_loop: 'Repetir a parte cortada durante a reprodução', tip_full: 'Tela cheia · F', tip_seek: 'Arraste para percorrer o vídeo',
    tip_setStart: 'Usa o tempo atual como início do trecho', tip_setEnd: 'Usa o tempo atual como fim do trecho', tip_start: 'Onde o trecho começa, em segundos', tip_end: 'Onde o trecho termina, em segundos',
    tip_resetTrim: 'Voltar a usar o vídeo inteiro', tip_help: 'Atalhos de teclado · ?',
    tip_add: 'Adiciona uma legenda no tempo atual · N', tip_addTitle: 'Adiciona um texto livre que fica na tela, como um título', tip_file: 'Importa legendas de um arquivo SRT, VTT ou TXT', tip_paste: 'Cola uma transcrição ou legendas da área de transferência',
    tip_saveSrt: 'Salva as legendas em um arquivo SRT', tip_shift: 'Segundos para mover todas as legendas. Valores negativos adiantam', tip_applyShift: 'Move todas as legendas por esse valor',
    tip_tab_style: 'Preset, tamanho, posição e cores das legendas', tip_tab_font: 'Escolha, busque ou adicione a fonte das legendas', tip_tab_frame: 'Formato, encaixe, zoom, posição e crop do vídeo', tip_tab_export: 'Resolução, codec e qualidade do arquivo final',
    tip_fontSearch: 'Buscar nas listas de fontes', tip_fontReset: 'Voltar para a fonte do preset', tip_fontFile: 'Adicione seu próprio arquivo de fonte (TTF, OTF, WOFF ou WOFF2)', tip_fontBold: 'Usar negrito nas fontes do preset e instaladas',
    tip_s_scale: 'Deixa todas as legendas maiores ou menores', tip_s_posY: 'Move as legendas para cima ou para baixo. Também dá para arrastar a legenda no vídeo', tip_s_outline: 'Espessura do contorno do texto', tip_s_words: 'Quantas palavras aparecem de uma vez. 0 usa o valor do preset',
    tip_s_caseMode: 'Força maiúsculas ou minúsculas, ou mantém o texto como digitado', tip_s_custom: 'Ignora as cores do preset e usa as duas cores abaixo', tip_s_color: 'Cor principal do texto', tip_s_accent: 'Cor da palavra em destaque',
    tip_s_format: 'Formato do vídeo exportado', tip_s_fit: 'O que fazer quando o vídeo não combina com o formato', tip_s_zoom: 'Amplia o vídeo dentro do quadro', tip_s_panX: 'Move o vídeo para a esquerda ou direita', tip_s_panY: 'Move o vídeo para cima ou para baixo',
    tip_s_blur: 'Intensidade do fundo desfocado', tip_s_crop: 'Corta esta borda do vídeo antes de enquadrar', tip_s_res: 'Altura do lado menor do vídeo exportado', tip_s_codec: 'Codec de vídeo e o encoder que será usado', tip_s_qp: 'Qualidade maior gera arquivos maiores',
    tip_export: 'Renderiza as legendas e salva o vídeo', tip_cancel: 'Interrompe a exportação', tip_reveal: 'Mostra o arquivo exportado na pasta', tip_summary: 'Como será o arquivo exportado',
    tip_preset: 'Aplica o visual {0} em todas as legendas', tip_cueStart: 'Quando esta legenda aparece, em segundos', tip_cueEnd: 'Quando esta legenda some, em segundos', tip_cuePreset: 'Usa outro preset só nesta legenda',
    tip_below: 'Adiciona uma legenda logo depois desta', tip_delete: 'Apaga esta legenda', tip_font: 'Usar {0} nas legendas',
    posX: 'Posição horizontal',     fxExtra: 'Efeitos extras', fxHint: 'Funcionam por cima de qualquer preset', fxShake: 'Tremor', fxMisalign: 'Desalinhamento', fxFloat: 'Flutuar', fxSpeed: 'Velocidade do efeito', fxTarget: 'Aplicar em',
    fxTargetWords: 'Cada palavra', fxTargetActive: 'Só a palavra ativa', fxTargetBlock: 'Legenda inteira',
    tip_s_fxShake: 'Faz o texto tremer, como uma legenda de edição frenética', tip_s_fxMisalign: 'Espalha cada palavra um pouco (posição, inclinação e tamanho) para a legenda não ficar perfeitamente alinhada',
    tip_s_fxFloat: 'As palavras sobem e descem suavemente', tip_s_fxSpeed: 'Velocidade do tremor e do flutuar', tip_s_fxTarget: 'Em qual texto o tremor e o flutuar agem. O desalinhamento sempre afeta cada palavra',
    fxTitle: 'Contorno, sombra e fundo', outlineOn: 'Cor de contorno própria', shadow: 'Sombra', shadowPreset: 'Padrão do preset', shadowNone: 'Nenhuma', shadowSoft: 'Suave (moderna)', shadowDrop: 'Projetada dura', shadowGlow: 'Brilho',
    shadowAmount: 'Força da sombra', backdrop: 'Fundo', backdropPreset: 'Padrão do preset', backdropNone: 'Nenhum', backdropBox: 'Caixa', backdropRounded: 'Caixa arredondada', backdropPill: 'Pílula por linha',
    backdropColor: 'Cor do fundo', backdropOpacity: 'Opacidade do fundo',
    tip_s_outlineOn: 'Usa uma cor de contorno sua no lugar da do preset', tip_s_outlineColor: 'Cor do contorno', tip_s_shadow: 'Estilo da sombra atrás do texto ou do fundo. Suave é uma sombra moderna em camadas',
    tip_s_shadowAmount: 'Tamanho e intensidade da sombra', tip_s_backdrop: 'Desenha uma caixa atrás da legenda para ler bem em vídeos movimentados', tip_s_backdropColor: 'Cor do fundo', tip_s_backdropOpacity: 'Quão sólido é o fundo',
    posTitle: 'Posição', resetPosition: 'Restaurar posição',
    tip_dragMode: 'Arraste as legendas direto no vídeo. Segure Shift para mover livremente, sem encaixe', tip_resetPosition: 'Volta a legenda selecionada para a posição padrão. Sem nenhuma selecionada, restaura a posição padrão',
    tip_anchor: 'Coloca a legenda aqui. Com uma legenda selecionada move só ela, senão move todas', tip_s_posX: 'Move as legendas para a esquerda ou direita',
    pasteTitle: 'Colar uma transcrição', pasteHint: 'Aceita SRT, VTT, linhas como [00:01:02.500 --> 00:01:05.000] texto, linhas que começam com o tempo (00:12 texto), linhas de falante como Falante 1 (00:12): texto, ou texto simples, que é distribuído igualmente pelo corte.',
    importBtn: 'Importar', closeBtn: 'Fechar', imported: '{0} legendas importadas.', nothing: 'Nenhum texto encontrado.'
  },
};

const $ = id => document.getElementById(id);
const token = new URLSearchParams(location.search).get('t');
const video = $('video'), canvas = $('canvas'), ctx = canvas.getContext('2d');
const small = document.createElement('canvas');
const nodes = new Map();
const boxes = new WeakMap();
let drag = null, hoverCue = null;
const ANCHOR_X = [.1, 1 / 3, .5, 2 / 3, .9], ANCHOR_Y = [.12, 1 / 3, .5, 2 / 3, .72, .88], SNAP = .022;
const loadedFonts = new Map();
let lastTime = 0, liveKey = '';
let info, T = TEXT.en, cues = [], selected = null, exporting = false, abort = false, saveTimer;
let fontCatalog = { installed: [], popular: [], saved: [] };
const settings = { preset: 'pop', scale: 1, posX: .5, posY: .72, dragMode: true, words: 0, custom: false, color: '#ffffff', accent: '#ffe600',
  font: '', fontBold: true, caseMode: 'preset', outline: 1, outlineOn: false, outlineColor: '#000000',
  shadow: 'preset', shadowAmount: 1, backdrop: 'preset', backdropColor: '#000000', backdropOpacity: .55,
  fxShake: 0, fxMisalign: 0, fxFloat: 0, fxSpeed: 1, fxTarget: 'words',
  format: '9:16', fit: 'blur', zoom: 1.18, panX: 0, panY: 0, blur: 25, cropL: 0, cropR: 0, cropT: 0, cropB: 0,
  res: 'auto', codec: 'h264', qp: '20', normalize: false, denoise: false, cutSilence: false, start: 0, end: 0, loop: true };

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

  const px = W * (cue.x ?? (cue.title ? .5 : settings.posX)), py = H * (cue.y ?? (cue.title ? .16 : settings.posY));
  const block = preset.block ? preset.block(time - group[0].start) : {};
  g.save();
  g.translate(px, py + (block.dy || 0) * H / 1920);
  g.scale(block.scale ?? 1, block.scale ?? 1);
  g.globalAlpha = block.alpha ?? 1;
  g.textBaseline = 'middle'; g.textAlign = 'left'; g.lineJoin = 'round';
  const total = lines.length * lineH;
  const scaleBlock = block.scale ?? 1;
  const boxW = (Math.max(...lines.map(l => l.width)) + fs * .5) * scaleBlock, boxH = (total + fs * .2) * scaleBlock;
  boxes.set(cue, { x: px / W, y: py / H, w: boxW / W, h: boxH / H });
  const effect = shadowFilter(fs, accent);
  const backed = settings.backdrop !== 'preset' ? settings.backdrop !== 'none' : !!preset.panel;
  textFilter = backed ? '' : effect;
  if (backed) {
    g.save();
    if (effect) g.filter = effect;
    g.fillStyle = settings.backdrop === 'preset' ? preset.panel : rgba(settings.backdropColor, settings.backdropOpacity);
    const shape = settings.backdrop;
    const padX = fs * (shape === 'pill' ? .5 : .5), padY = fs * .15;
    if (shape === 'pill') {
      lines.forEach((line, row) => {
        const w = line.width + padX * 2, h = lineH * .98;
        g.beginPath(); g.roundRect(-w / 2, -total / 2 + lineH * row + (lineH - h) / 2, w, h, h / 2); g.fill();
      });
    } else {
      const w = Math.max(...lines.map(l => l.width)) + padX * 2;
      g.beginPath(); g.roundRect(-w / 2, -total / 2 - padY, w, total + padY * 2, fs * (shape === 'box' ? .1 : .35)); g.fill();
    }
    g.restore();
  }
  const wholeBlock = settings.fxTarget === 'block';
  const blockFx = wholeBlock ? motion(cue.start + 7, time, fs, true) : null;
  if (blockFx) { g.translate(blockFx.dx, blockFx.dy); g.rotate(blockFx.rot); }
  lines.forEach((line, row) => {
    let x = -line.width / 2;
    const y = -total / 2 + lineH * (row + .5);
    for (const { w, width } of line.items) {
      const active = !cue.title && w.i === current && time >= w.start;
      const past = cue.title || w.i < current;
      const st = preset.word({ active, past, i: w.i, now: time, color, accent, fs,
        t: cue.title ? time - cue.start : Math.max(0, time - w.start),
        p: cue.title ? 1 : clamp((time - w.start) / Math.max(.01, w.end - w.start)) });
      const fx = motion(w.i * 13 + cue.start * 100, time, fs, !wholeBlock && (settings.fxTarget === 'words' || active));
      if (fx.any) {
        g.save();
        g.translate(x + width / 2 + fx.dx, y + fx.dy);
        g.rotate(fx.rot); g.scale(fx.scale, fx.scale);
        g.translate(-(x + width / 2), -y);
      }
      drawWord(g, label(w), x + width / 2, y, width, fs, st);
      if (fx.any) g.restore();
      x += width + gap;
    }
  });
  g.restore();
}

let textFilter = '';

function noise(n) {
  const v = Math.sin(n * 127.1 + 311.7) * 43758.5453;
  return v - Math.floor(v);
}

function motion(seed, time, fs, moving) {
  const out = { dx: 0, dy: 0, rot: 0, scale: 1, any: false };
  const speed = settings.fxSpeed;
  if (settings.fxMisalign > 0 && settings.fxTarget !== 'block') {
    const m = settings.fxMisalign;
    out.dx += (noise(seed + 1) - .5) * 2 * fs * .1 * m;
    out.dy += (noise(seed + 2) - .5) * 2 * fs * .14 * m;
    out.rot += (noise(seed + 3) - .5) * 2 * .13 * m;
    out.scale *= 1 + (noise(seed + 4) - .5) * .24 * m;
    out.any = true;
  }
  if (moving && settings.fxShake > 0) {
    const s = settings.fxShake, k = Math.floor(time * 24 * speed);
    out.dx += (noise(seed * 3 + k * 2.1) - .5) * 2 * fs * .055 * s;
    out.dy += (noise(seed * 5 + k * 3.7) - .5) * 2 * fs * .055 * s;
    out.rot += (noise(seed * 7 + k * 1.3) - .5) * 2 * .05 * s;
    out.any = true;
  }
  if (moving && settings.fxFloat > 0) {
    const f = settings.fxFloat, phase = time * 3.2 * speed + seed * .7;
    out.dy += Math.sin(phase) * fs * .07 * f;
    out.rot += Math.sin(phase * .6 + 1) * .035 * f;
    out.any = true;
  }
  return out;
}

function rgba(hex, alpha) {
  if (!/^#[0-9a-f]{6}$/i.test(hex)) return hex;
  const n = parseInt(hex.slice(1), 16);
  return `rgba(${n >> 16 & 255},${n >> 8 & 255},${n & 255},${alpha})`;
}

function shadowFilter(fs, accent) {
  const a = settings.shadowAmount;
  const k = v => (v * fs * a).toFixed(2);
  const o = v => Math.min(1, v * a).toFixed(2);
  if (settings.shadow === 'soft') return `drop-shadow(0 ${k(.015)}px ${k(.035)}px rgba(0,0,0,${o(.5)})) drop-shadow(0 ${k(.09)}px ${k(.22)}px rgba(0,0,0,${o(.4)}))`;
  if (settings.shadow === 'drop') return `drop-shadow(${k(.05)}px ${k(.05)}px 0 rgba(0,0,0,${o(.85)}))`;
  if (settings.shadow === 'glow') return `drop-shadow(0 0 ${k(.1)}px ${accent}) drop-shadow(0 0 ${k(.3)}px ${rgba(accent, o(.7))})`;
  return '';
}

function drawWord(g, text, cx, cy, width, fs, st) {
  const alpha = st.alpha ?? 1;
  if (alpha <= 0) return;
  g.save();
  g.translate(cx + (st.dx || 0), cy + (st.dy || 0));
  g.rotate(st.rot || 0);
  g.scale(st.scale ?? 1, st.scale ?? 1);
  g.globalAlpha *= alpha;
  const filters = [];
  if (st.blur > .3) filters.push(`blur(${st.blur}px)`);
  if (textFilter) filters.push(textFilter);
  if (filters.length) g.filter = filters.join(' ');
  const left = -width / 2;
  if (st.box) {
    const k = st.boxScale ?? 1;
    g.fillStyle = st.box;
    g.beginPath(); g.roundRect((left - fs * .14) * k, -fs * .62 * k, (width + fs * .28) * k, fs * 1.24 * k, fs * (st.radius ?? .2)); g.fill();
  }
  let shown = text;
  if (st.reveal !== undefined) shown = text.slice(0, Math.ceil(text.length * st.reveal));
  if (st.ghost) for (const [gx, gy, color] of st.ghost) { g.fillStyle = color; g.fillText(shown, left + gx * fs, gy * fs); }
  if (settings.shadow === 'preset') {
    if (st.glow) { g.shadowColor = st.glow; g.shadowBlur = fs * st.glowSize; }
    else if (st.shadow) {
      g.shadowOffsetX = st.shadow[0] * fs; g.shadowOffsetY = st.shadow[1] * fs; g.shadowColor = st.shadow[2]; g.shadowBlur = st.shadow[3] * fs;
    }
  }
  const custom = settings.outlineOn;
  const line = (custom ? Math.max(st.line || 0, .1) : (st.line || 0)) * settings.outline;
  if ((custom || st.stroke) && line > 0) { g.strokeStyle = custom ? settings.outlineColor : st.stroke; g.lineWidth = fs * line; g.strokeText(shown, left, 0); }
  if (st.gradient) {
    const gr = g.createLinearGradient(0, -fs * .55, 0, fs * .55);
    gr.addColorStop(0, st.gradient[0]); gr.addColorStop(1, st.gradient[1]);
    g.fillStyle = gr;
  } else g.fillStyle = st.fill;
  g.fillText(shown, left, 0);
  if (st.glow && settings.shadow === 'preset') g.fillText(shown, left, 0);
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
  if (settings.dragMode) drawHandles(ctx, q.ow, q.oh);
}

function drawHandles(g, W, H) {
  g.save();
  g.lineWidth = Math.max(2, W / 540);
  g.setLineDash([W / 90, W / 150]);
  const target = drag ? drag.cue : hoverCue || selected;
  for (const c of activeCues(video.currentTime)) {
    const b = boxes.get(c);
    if (!b || (c !== target && c !== selected)) continue;
    g.strokeStyle = c === target ? '#7dd3fc' : '#ffffff88';
    g.strokeRect((b.x - b.w / 2) * W, (b.y - b.h / 2) * H, b.w * W, b.h * H);
  }
  if (drag) {
    g.setLineDash([]);
    g.fillStyle = '#7dd3fc55';
    for (const ax of [.1, .5, .9]) for (const ay of [.12, .5, .88]) { g.beginPath(); g.arc(ax * W, ay * H, W / 150, 0, 7); g.fill(); }
    g.strokeStyle = '#7dd3fc';
    g.setLineDash([W / 60, W / 90]);
    if (drag.snapX !== null) { g.beginPath(); g.moveTo(drag.snapX * W, 0); g.lineTo(drag.snapX * W, H); g.stroke(); }
    if (drag.snapY !== null) { g.beginPath(); g.moveTo(0, drag.snapY * H); g.lineTo(W, drag.snapY * H); g.stroke(); }
  }
  g.restore();
}

function snapAxis(value, anchors, enabled) {
  if (!enabled) return null;
  let best = null, gap = SNAP;
  for (const a of anchors) if (Math.abs(a - value) < gap) { gap = Math.abs(a - value); best = a; }
  return best;
}

function pointerPosition(e) {
  const r = canvas.getBoundingClientRect();
  return { x: (e.clientX - r.left) / r.width, y: (e.clientY - r.top) / r.height };
}

function captionAt(point) {
  let best = null, nearest = Infinity;
  for (const c of activeCues(video.currentTime)) {
    const b = boxes.get(c);
    if (!b || Math.abs(point.x - b.x) > b.w / 2 || Math.abs(point.y - b.y) > b.h / 2) continue;
    const d = Math.hypot(point.x - b.x, point.y - b.y);
    if (d < nearest) { nearest = d; best = c; }
  }
  return best;
}

function cueCenter(cue) {
  const b = boxes.get(cue);
  return { x: cue.x ?? (cue.title ? .5 : settings.posX), y: cue.y ?? (cue.title ? .16 : settings.posY), b };
}

function anchorTo(ax, ay) {
  const reference = selected || activeCues(video.currentTime).find(c => !c.title) || cues.find(c => boxes.has(c) && !c.title);
  const b = reference && boxes.get(reference);
  const w = b ? b.w : .6, h = b ? b.h : .1;
  const x = ax === 0 ? .06 + w / 2 : ax === 1 ? .5 : .94 - w / 2;
  const y = ay === 0 ? .06 + h / 2 : ay === 1 ? .5 : .94 - h / 2;
  if (selected) { selected.x = clamp(x, .02, .98); selected.y = clamp(y, .02, .98); }
  else { settings.posX = clamp(x, .02, .98); settings.posY = clamp(y, .02, .98); syncSettingInputs(); }
  changed();
}

function syncSettingInputs() {
  for (const input of document.querySelectorAll('[data-s]')) {
    const key = input.dataset.s;
    if (input.type === 'checkbox') input.checked = settings[key]; else input.value = settings[key];
  }
}

const clock = t => `${String(Math.floor(t / 60)).padStart(2, '0')}:${(t % 60).toFixed(2).padStart(5, '0')}`;

const THEMES = ['system', 'light', 'dark'];

function storedTheme() {
  try { const v = localStorage.getItem('theme'); return THEMES.includes(v) ? v : null; } catch (e) { return null; }
}

function applyTheme(mode) {
  const theme = THEMES.includes(mode) ? mode : 'system';
  document.documentElement.dataset.theme = theme;
  const label = T['theme_' + theme];
  setTip($('theme'), `${T.tip_theme}: ${label}`);
  $('theme').setAttribute('aria-label', `${T.tip_theme}: ${label}`);
}

function cycleTheme() {
  const next = THEMES[(THEMES.indexOf(document.documentElement.dataset.theme) + 1) % THEMES.length];
  try { localStorage.setItem('theme', next); } catch (e) { }
  applyTheme(next);
  status(T['theme_' + next]);
}

const REPORT_LIMIT = 20;
let reports = 0;

function reportVideo(kind) {
  if (reports >= REPORT_LIMIT) return;
  reports++;
  const e = video.error;
  const text = `${kind} t=${video.currentTime.toFixed(1)} ready=${video.readyState} net=${video.networkState} err=${e ? e.code + ':' + e.message : '-'} proxy=${previewState} src=${video.currentSrc.includes('proxy=1') ? 'copy' : 'original'}`;
  api('/api/log', text).catch(() => {});
}

let previewState = 'idle', previewTimer = null;
const PREVIEW_POLL_MS = 700;

function showHeavy(visible, percent, left) {
  const box = $('heavy');
  box.hidden = !visible;
  document.body.classList.toggle('preparing', visible);
  if (percent !== undefined) { $('heavyBar').value = percent; $('heavyPct').textContent = left ? `${percent}% · ${left}` : `${percent}%`; }
}

function swapSource(url) {
  const at = video.currentTime, resume = !video.paused;
  video.pause();
  video.addEventListener('loadedmetadata', () => {
    video.currentTime = lastTime = Math.min(at, info.duration);
    if (resume) video.play();
  }, { once: true });
  video.src = url;
}

async function preparePreview() {
  if (previewState !== 'idle') return;
  previewState = 'building';
  $('heavyWhy').textContent = `${info.width}×${info.height} · ${Math.round(info.fps)} fps · ${(info.bytes / 1048576).toFixed(0)} MB`;
  showHeavy(true, 0);
  try {
    await api('/api/proxy', '');
    const poll = async () => {
      if (previewState !== 'building') return;
      try {
        const s = await api('/api/proxy/status');
        if (s.state === 'ready') {
          previewState = 'ready'; showHeavy(false);
          swapSource(`/media?t=${token}&proxy=1`);
          status(T.heavyReady);
          return;
        }
        if (s.state === 'failed') { previewState = 'failed'; showHeavy(false); status(s.error || T.heavyFail); return; }
        showHeavy(true, s.percent, s.left);
      } catch (e) { previewState = 'failed'; showHeavy(false); status(e.message); return; }
      previewTimer = setTimeout(poll, PREVIEW_POLL_MS);
    };
    poll();
  } catch (e) { previewState = 'failed'; showHeavy(false); status(e.message); }
}

function skipPreview() {
  if (previewState !== 'building') return;
  previewState = 'skipped';
  clearTimeout(previewTimer);
  showHeavy(false);
  api('/api/proxy/cancel', '').catch(() => {});
}

let scrubbing = false, pendingSeek = null;

function scrubTo(t) {
  if (video.seeking) { pendingSeek = t; return; }
  video.currentTime = lastTime = t;
}

function frameLoop() {
  if (!exporting) {
    if (!video.paused && lastTime < settings.end && video.currentTime >= settings.end) {
      if (settings.loop) video.currentTime = settings.start;
      else { video.pause(); video.currentTime = settings.end; }
    }
    lastTime = video.currentTime;
    followPlayback();
    drawPreview();
    if (!scrubbing) $('seek').value = video.currentTime;
    $('clock').textContent = `${clock(video.currentTime)} / ${clock(info.duration)}`;
    $('play').dataset.state = video.paused ? 'paused' : 'playing';
  }
  requestAnimationFrame(frameLoop);
}

const undoStack = [], redoStack = [];
const UNDO_LIMIT = 100, UNDO_BURST_MS = 800;
let lastSnapshot = null, lastChangeAt = 0, restoring = false;

function snapshot() { return JSON.stringify({ settings, cues }); }

function recordUndo() {
  if (restoring) return;
  const now = snapshot(), at = Date.now();
  if (lastSnapshot !== null && now !== lastSnapshot && (at - lastChangeAt > UNDO_BURST_MS || !undoStack.length)) {
    undoStack.push(lastSnapshot);
    if (undoStack.length > UNDO_LIMIT) undoStack.shift();
    redoStack.length = 0;
  }
  if (now !== lastSnapshot) lastChangeAt = at;
  lastSnapshot = now;
}

function restore(text) {
  const state = JSON.parse(text);
  restoring = true;
  try {
    Object.assign(settings, state.settings);
    cues = state.cues || [];
    selected = null;
    bindSettings(); renderPresets(); renderList(); changed();
  } finally { restoring = false; }
  lastSnapshot = snapshot();
}

function undo() {
  if (!undoStack.length) return;
  redoStack.push(snapshot());
  restore(undoStack.pop());
  status(T.undone);
}

function redo() {
  if (!redoStack.length) return;
  undoStack.push(snapshot());
  restore(redoStack.pop());
  status(T.redone);
}

function changed() {
  recordUndo();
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
    const time = key => {
      const input = el('input', { type: 'number', step: .1, min: 0, value: +cue[key].toFixed(2), onchange: e => {
        cue[key] = Math.max(0, +e.target.value || 0);
        if (cue.end <= cue.start) cue.end = cue.start + .5;
        renderList(); changed();
      } });
      setTip(input, key === 'start' ? T.tip_cueStart : T.tip_cueEnd);
      return input;
    };
    const preset = el('select', { onchange: e => { cue.preset = e.target.value; changed(); } },
      el('option', { value: '', textContent: T.same }), ...PRESETS.map(p => el('option', { value: p.id, textContent: p.name })));
    preset.value = cue.preset || '';
    setTip(preset, T.tip_cuePreset);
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
    setTip(node.querySelector('.below'), T.tip_below);
    setTip(node.querySelector('.delete'), T.tip_delete);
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
  $('count').textContent = cues.length;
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
  $('presets').replaceChildren(...PRESETS.map(p => {
    const b = el('button', { className: p.id === settings.preset ? 'on' : '', onclick: () => { settings.preset = p.id; renderPresets(); changed(); } },
      el('i', { style: `background:${p.accent}` }), p.name);
    setTip(b, fmt(T.tip_preset, p.name));
    return b;
  }));
}

const tipBox = () => $('tip');
let tipTimer, tipTarget;

function setTip(node, text) { if (node && text) node.dataset.tip = text; }

function showTip(target) {
  const box = tipBox();
  box.textContent = target.dataset.tip;
  box.hidden = false;
  const r = target.getBoundingClientRect(), b = box.getBoundingClientRect();
  let y = r.top - b.height - 8;
  if (y < 8) y = r.bottom + 8;
  box.style.left = `${clamp(r.left + r.width / 2 - b.width / 2, 8, innerWidth - b.width - 8)}px`;
  box.style.top = `${clamp(y, 8, innerHeight - b.height - 8)}px`;
}

function hideTip() {
  clearTimeout(tipTimer);
  tipBox().hidden = true;
  tipTarget = null;
}

function applyTips() {
  for (const e of document.querySelectorAll('[id]')) setTip(e.closest('label.button') || e, T['tip_' + e.id]);
  for (const e of document.querySelectorAll('[data-s]')) {
    const key = e.dataset.s;
    setTip(e.closest('label') || e, T['tip_s_' + key] || (key.startsWith('crop') ? T.tip_s_crop : ''));
  }
  for (const e of document.querySelectorAll('[data-tab]')) setTip(e, T['tip_tab_' + e.dataset.tab]);
  for (const e of document.querySelectorAll('[data-anchor]')) setTip(e, T.tip_anchor);
  setTip($('heavySkip'), T.heavySkipTip);
  document.addEventListener('pointerover', e => {
    const t = e.target.closest ? e.target.closest('[data-tip]') : null;
    if (t === tipTarget) return;
    hideTip();
    if (!t) return;
    tipTarget = t;
    tipTimer = setTimeout(() => showTip(t), 350);
  });
  document.addEventListener('pointerdown', hideTip);
  document.addEventListener('scroll', hideTip, true);
  document.addEventListener('focusin', e => {
    const t = e.target.closest('[data-tip]');
    if (t && e.target.matches(':focus-visible')) { tipTarget = t; showTip(t); }
  });
  document.addEventListener('focusout', hideTip);
}

const storedTab = () => { try { return localStorage.getItem('clipknife.tab') || 'style'; } catch (e) { return 'style'; } };

function showTab(name) {
  if (!document.querySelector(`[data-panel="${name}"]`)) name = 'style';
  for (const b of document.querySelectorAll('.tab')) b.setAttribute('aria-selected', String(b.dataset.tab === name));
  for (const p of document.querySelectorAll('.panel')) p.hidden = p.dataset.panel !== name;
  try { localStorage.setItem('clipknife.tab', name); } catch (e) {}
}

function fillKeys() {
  const rows = [['Space / K', 'k_play'], ['J / L', 'k_jump'], ['← / →', 'k_frame'], ['Shift + ← / →', 'k_second'], ['Ctrl + Z / Y', 'k_undo'], ['[ / ]', 'k_cue'], ['N', 'k_new'], ['M', 'k_mute'], ['G', 'k_drag'], ['F', 'k_full'], ['?', 'k_help']];
  $('keys').replaceChildren(...rows.map(([keys, text]) => el('tr', {},
    el('td', {}, ...keys.split(' ').map(k => k === '/' || k === '+' ? ` ${k} ` : el('kbd', { textContent: k }))), el('td', { textContent: T[text] }))));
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
  setTip(row, fmt(T.tip_font, family));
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
    let cuts = null, frames = frameCount(fps);
    if (settings.cutSilence) {
      status(T.analyzing);
      const found = await api('/api/silence', JSON.stringify({ start, end, fps }), 'application/json');
      cuts = found.cuts;
      frames = cuts.reduce((n, c) => n + c[1], 0);
    }
    status(fmt(T.rendering, 0, frames, 0));
    await api('/api/export/start', JSON.stringify({ ...q, start, end, fps, blurBackground: settings.fit === 'blur' && settings.format !== 'original',
      blur: Math.round(settings.blur * q.ow / 1080), codec: settings.codec, qp: +settings.qp,
      normalize: settings.normalize, denoise: settings.denoise, cuts }), 'application/json');
    const layer = el('canvas', { width: q.ow, height: q.oh }), g = layer.getContext('2d');
    const png = () => new Promise(resolve => layer.toBlob(resolve, 'image/png'));
    const blank = await png();
    const times = cuts ? cuts.flatMap(c => Array.from({ length: c[1] }, (_, k) => (c[0] + k) / fps)) : null;
    for (let i = 0; i < frames; i++) {
      if (abort) throw new Error(T.cancelled);
      const t = times ? times[i] : start + i / fps;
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
  $('mute').dataset.state = video.muted ? 'muted' : 'sound';
  try { localStorage.setItem('clipknife.volume', String(video.volume)); } catch (e) {}
}

async function init() {
  info = await api('/api/state');
  T = Object.assign({}, TEXT.en, TEXT[info.language] || EXTRA_TEXT[info.language] || {});
  document.documentElement.lang = info.language;
  applyTheme(storedTheme() || info.theme);
  $('theme').onclick = cycleTheme;
  for (const e of document.querySelectorAll('[data-t]')) e.textContent = T[e.dataset.t];
  for (const e of document.querySelectorAll('[data-p]')) e.placeholder = T[e.dataset.p];
  applyTips();
  showTab(storedTab());
  $('loop').setAttribute('aria-pressed', String(!!settings.loop));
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
  lastSnapshot = snapshot();
  loadFonts().catch(() => { $('fontStatus').textContent = T.fontFail; });

  video.onerror = () => { reportVideo('error'); preparePreview(); };
  for (const name of ['stalled', 'waiting', 'abort', 'emptied']) video.addEventListener(name, () => reportVideo(name));
  video.src = `/media?t=${token}`;
  if (info.heavy) preparePreview();
  try { const v = parseFloat(localStorage.getItem('clipknife.volume')); if (v >= 0 && v <= 1) $('volume').value = v; } catch (e) {}
  setVolume();

  $('play').onclick = () => {
    if (!video.paused) return video.pause();
    if (video.ended || Math.abs(video.currentTime - settings.end) < .1) video.currentTime = settings.start;
    lastTime = video.currentTime;
    video.play();
  };
  video.addEventListener('seeked', () => {
    if (pendingSeek === null) return;
    const t = pendingSeek;
    pendingSeek = null;
    video.currentTime = lastTime = t;
  });
  $('seek').oninput = e => { scrubbing = true; scrubTo(+e.target.value); };
  $('seek').onchange = () => { scrubbing = false; };
  $('heavySkip').onclick = skipPreview;
  $('prevCue').onclick = () => jumpCue(-1);
  $('nextCue').onclick = () => jumpCue(1);
  $('frameBack').onclick = () => stepFrames(-1);
  $('frameFwd').onclick = () => stepFrames(1);
  $('rate').onchange = e => { video.playbackRate = +e.target.value; };
  $('volume').oninput = () => { if (video.muted && +$('volume').value > 0) video.muted = false; setVolume(); };
  $('mute').onclick = () => { video.muted = !video.muted; setVolume(); };
  $('full').onclick = () => { if (document.fullscreenElement) document.exitFullscreen(); else $('view').requestFullscreen(); };
  addEventListener('keydown', e => {
    if (e.target.closest('textarea, select, input:not([type=range]):not([type=checkbox]):not([type=color])')) {
      if (e.key === 'Escape') e.target.blur();
      return;
    }
    const mod = (e.ctrlKey || e.metaKey) && !e.altKey, key = e.key.toLowerCase();
    if (mod && key === 'z') { e.preventDefault(); if (e.shiftKey) redo(); else undo(); return; }
    if (mod && key === 'y') { e.preventDefault(); redo(); return; }
    if (e.ctrlKey || e.metaKey || e.altKey) return;
    const k = e.key.toLowerCase();
    if (e.target.matches('input[type=range]') && k.startsWith('arrow')) return;
    if (e.code === 'Space' && e.target.closest('button, input')) return;
    if (e.code === 'Space' || k === 'k') { e.preventDefault(); $('play').click(); }
    else if (k === 'n') { e.preventDefault(); addCue(false); }
    else if (k === 'j') nudge(-5);
    else if (k === 'l') nudge(5);
    else if (k === 'arrowleft') { e.preventDefault(); if (e.shiftKey) nudge(-1); else stepFrames(-1); }
    else if (k === 'arrowright') { e.preventDefault(); if (e.shiftKey) nudge(1); else stepFrames(1); }
    else if (k === '[') jumpCue(-1);
    else if (k === ']') jumpCue(1);
    else if (k === 'm') $('mute').click();
    else if (k === 'g') $('dragMode').click();
    else if (k === 'f') $('full').click();
    else if (k === '?') $('helpDialog').showModal();
  });
  $('loop').onclick = () => {
    settings.loop = !settings.loop;
    $('loop').setAttribute('aria-pressed', String(settings.loop));
    changed();
  };
  $('help').onclick = () => $('helpDialog').showModal();
  $('helpClose').onclick = () => $('helpDialog').close();
  fillKeys();
  for (const b of document.querySelectorAll('.tab')) b.onclick = () => showTab(b.dataset.tab);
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
  canvas.onpointerdown = e => {
    if (!settings.dragMode || exporting) return;
    const point = pointerPosition(e), cue = captionAt(point);
    if (!cue) return;
    select(cue);
    nodes.get(cue)?.scrollIntoView({ block: 'nearest' });
    const c = cueCenter(cue);
    drag = { cue, dx: c.x - point.x, dy: c.y - point.y, snapX: null, snapY: null };
    canvas.setPointerCapture(e.pointerId);
    canvas.style.cursor = 'grabbing';
  };
  canvas.onpointermove = e => {
    const point = pointerPosition(e);
    if (!drag) {
      hoverCue = settings.dragMode && !exporting ? captionAt(point) : null;
      canvas.style.cursor = hoverCue ? 'grab' : 'default';
      return;
    }
    const b = boxes.get(drag.cue);
    let x = point.x + drag.dx, y = point.y + drag.dy;
    drag.snapX = snapAxis(x, ANCHOR_X, !e.shiftKey);
    drag.snapY = snapAxis(y, ANCHOR_Y, !e.shiftKey);
    if (drag.snapX !== null) x = drag.snapX;
    if (drag.snapY !== null) y = drag.snapY;
    const hw = b ? b.w / 2 : .05, hh = b ? b.h / 2 : .03;
    drag.cue.x = clamp(x, Math.min(.5, hw), Math.max(.5, 1 - hw));
    drag.cue.y = clamp(y, Math.min(.5, hh), Math.max(.5, 1 - hh));
    changed();
  };
  const release = () => { drag = null; canvas.style.cursor = hoverCue ? 'grab' : 'default'; };
  canvas.onpointerup = release;
  canvas.onpointercancel = release;
  canvas.onpointerleave = () => { hoverCue = null; if (!drag) canvas.style.cursor = 'default'; };
  $('dragMode').setAttribute('aria-pressed', String(settings.dragMode));
  $('dragMode').onclick = () => {
    settings.dragMode = !settings.dragMode;
    $('dragMode').setAttribute('aria-pressed', String(settings.dragMode));
    canvas.style.cursor = 'default';
    changed();
  };
  for (const b of document.querySelectorAll('[data-anchor]')) {
    const [ax, ay] = b.dataset.anchor.split(',').map(Number);
    b.onclick = () => anchorTo(ax, ay);
  }
  $('resetPosition').onclick = () => {
    if (selected) { delete selected.x; delete selected.y; } else { settings.posX = .5; settings.posY = .72; syncSettingInputs(); }
    changed();
  };
  $('export').onclick = exportVideo;
  $('cancel').onclick = () => { abort = true; };
  $('reveal').onclick = () => api('/api/reveal', '');
  addEventListener('pagehide', () => { if (exporting) navigator.sendBeacon(`/api/export/cancel?t=${token}`, ''); });
  requestAnimationFrame(frameLoop);
}

init().catch(e => status(e.message));
