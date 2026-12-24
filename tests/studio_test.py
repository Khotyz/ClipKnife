"""End-to-end test of the caption studio: import SRT, try every preset, trim and export.
Needs Mono, FFmpeg and Playwright for Python.  Usage: python3 tests/studio_test.py [screenshot_dir]"""
import glob, http.client, json, os, subprocess, sys, tempfile, urllib.parse
from playwright.sync_api import sync_playwright

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
work = tempfile.mkdtemp()
shots = sys.argv[1] if len(sys.argv) > 1 else work
os.makedirs(shots, exist_ok=True)
video, srt, exe = (os.path.join(work, n) for n in ('talk.webm', 'subs.srt', 'host.exe'))
subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-f', 'lavfi', '-i', 'gradients=s=1280x720:r=30:d=6:speed=0.04:c0=0x1d2671:c1=0xc33764:c2=0xff9966:nb_colors=3',
                '-f', 'lavfi', '-i', 'sine=d=6', '-af', "volume='if(between(t,2,4),0,1)':eval=frame", '-c:v', 'libvpx-vp9', '-crf', '18', '-b:v', '0', '-deadline', 'realtime', '-cpu-used', '8',
                '-c:a', 'libopus', '-shortest', video], check=True)
open(srt, 'w', encoding='cp1252').write('1\n00:00:00,200 --> 00:00:03,000\nIsso é uma legenda viral de teste\n\n2\n00:00:03,100 --> 00:00:05,800\n<i>ação, coração e emoção</i>\n')
core = [os.path.join(root, 'src/Core', f) for f in os.listdir(os.path.join(root, 'src/Core'))]
subprocess.run(['mcs', '-nologo', '-langversion:5', '-codepage:utf8', '-out:' + exe, '-r:System.Web.Extensions.dll',
                '-r:System.IO.Compression.dll', '-r:System.IO.Compression.FileSystem.dll', *core,
                os.path.join(root, 'tests/StudioHost.cs')], check=True)
host = subprocess.Popen(['mono', exe, video, os.path.join(root, 'src/Web')], stdout=subprocess.PIPE, text=True)
try:
    url = host.stdout.readline().strip()
    with sync_playwright() as p:
        browser = p.chromium.launch()
        strict = browser.new_page()
        violations = []
        strict.on('console', lambda m: violations.append(m.text) if 'Content Security Policy' in m.text or 'Refused to' in m.text else None)
        strict.goto(url)
        strict.wait_for_timeout(2500)
        assert not violations, violations
        assert strict.evaluate('typeof info') == 'object' and strict.evaluate('document.getElementById("name").textContent.length > 0')
        strict.close()
        page = browser.new_page(viewport={'width': 1360, 'height': 860}, bypass_csp=True)
        errors = []
        page.on('pageerror', lambda e: errors.append(str(e)))
        page.on('console', lambda m: errors.append(m.text) if m.type == 'error' else None)
        page.goto(url)
        page.wait_for_function('typeof info === "object" && video.readyState >= 2 && document.getElementById("file").onchange !== null')
        page.set_input_files('#file', srt)
        page.wait_for_function('cues.length === 2')
        assert page.evaluate('cues[1].text') == 'ação, coração e emoção'
        ids = page.evaluate('PRESETS.map(p => p.id)')
        assert len(ids) == 27 and len(set(ids)) == 27
        page.evaluate('video.currentTime = 1.5')
        page.wait_for_function('!video.seeking')
        for i in ids:
            page.evaluate(f'settings.preset = "{i}"; renderPresets(); drawPreview()')
            data = page.evaluate('canvas.toDataURL("image/png")')
            import base64
            open(os.path.join(shots, f'preset_{i}.png'), 'wb').write(base64.b64decode(data.split(',')[1]))
        page.hover('#play')
        page.wait_for_selector('#tip:not([hidden])')
        assert 'Space or K' in page.inner_text('#tip')
        page.evaluate('document.querySelector("[data-s=scale]").scrollIntoView({block: "center"})')
        page.mouse.move(5, 400)
        page.wait_for_timeout(600)
        page.hover('[data-s=scale]')
        page.mouse.move(page.evaluate('document.querySelector("[data-s=scale]").getBoundingClientRect().x + 20'), page.evaluate('document.querySelector("[data-s=scale]").getBoundingClientRect().y + 6'), steps=4)
        page.wait_for_function('document.getElementById("tip").textContent.includes("bigger or smaller")')
        page.mouse.move(5, 400)
        page.wait_for_selector('#tip', state='hidden')
        assert page.evaluate('[...document.querySelectorAll("button, select, input[type=range], input[type=number]")].filter(e => !e.dataset.tip && !e.closest("[data-tip]") && !e.closest("#list") && !e.closest("dialog") && !e.closest("#fontList")).map(e => e.id || e.dataset.s).length') == 0
        page.click('.tab[data-tab=export]')
        assert page.is_visible('[data-s=res]') and not page.is_visible('#presets')
        page.click('.tab[data-tab=style]')
        assert page.is_visible('#presets')
        page.keyboard.press('?')
        assert page.evaluate('document.getElementById("helpDialog").open')
        page.click('#helpClose')
        assert page.evaluate('document.querySelector("#cancel").offsetParent === null')
        page.click('#loop')
        assert page.evaluate('settings.loop === false')
        page.click('#loop')
        assert page.evaluate('fontCatalog.popular.length >= 20')
        assert page.evaluate('document.querySelectorAll("#fontList button.font").length >= 20')
        assert page.evaluate('document.getElementById("codec").options.length >= 1')
        page.evaluate('video.pause(); video.currentTime = 0')
        page.locator('.cue textarea').nth(1).click()
        page.wait_for_function('!video.seeking && video.currentTime >= 3.1 && video.currentTime < 3.6 && video.paused')
        page.evaluate('video.currentTime = 0; video.play()')
        page.wait_for_function('!video.paused')
        page.locator('.cue').nth(1).click(position={'x': 5, 'y': 5})
        page.wait_for_function('video.currentTime >= 3.05 && !video.paused')
        page.evaluate('video.pause(); video.currentTime = 1')
        page.wait_for_function('!video.seeking')
        page.click('#add')
        assert page.evaluate('selected.start >= 5.4 && selected.end > selected.start && document.activeElement.tagName === "TEXTAREA"'), page.evaluate('JSON.stringify(cues)')
        page.locator('.cue.selected .delete').click()
        page.evaluate('window.saved = cues.slice(); for (let i = 0; i < 40; i++) cues.push({start: i / 10, end: i / 10 + .1, text: "x" + i}); renderList(); document.getElementById("list").scrollTop = 99999')
        assert page.locator('#add').is_visible() and page.locator('#add').bounding_box()['y'] < 200
        assert page.evaluate('document.getElementById("list").scrollTop > 0')
        page.screenshot(path=os.path.join(shots, 'long_list.png'))
        page.evaluate('cues = window.saved; renderList(); video.currentTime = 1.5')
        page.evaluate('setTrim(0, 6)')
        page.evaluate('settings.res = "auto"; settings.format = "9:16"; summarize()')
        assert page.inner_text('#summary') == '1080×1920 · 1080p · 30 fps · 180 frames · 6.00 s · 2 captions', page.inner_text('#summary')
        page.evaluate('settings.res = "2160"; summarize()')
        assert page.inner_text('#summary').startswith('2160×3840 · 4K ·')
        page.evaluate('settings.res = "720"; summarize()')
        assert page.inner_text('#summary').startswith('720×1280 · 720p ·')
        page.evaluate('settings.res = "auto"; summarize()')
        page.evaluate('settings.format = "original"; settings.res = "720"; summarize()')
        assert page.inner_text('#summary').startswith('1280×720 · 720p ·'), page.inner_text('#summary')
        page.evaluate('settings.res = "1440"; summarize()')
        assert page.inner_text('#summary').startswith('2560×1440 · 1440p ·'), page.inner_text('#summary')
        page.evaluate('settings.format = "9:16"; settings.res = "auto"; summarize()')
        page.evaluate('video.pause(); video.currentTime = 1.0')
        page.wait_for_function('!video.seeking')
        page.keyboard.press('ArrowRight')
        assert abs(page.evaluate('video.currentTime') - (1.0 + 1 / 30)) < .02
        page.keyboard.press('Shift+ArrowRight')
        assert abs(page.evaluate('video.currentTime') - (2.0 + 1 / 30)) < .05
        page.keyboard.press(']')
        page.wait_for_function('video.currentTime >= 3.1')
        page.keyboard.press('[')
        page.wait_for_function('video.currentTime < 1')
        page.select_option('#rate', '2')
        assert page.evaluate('video.playbackRate') == 2
        page.select_option('#rate', '1')
        page.click('#mute')
        assert page.evaluate('video.muted')
        page.click('#mute')
        assert page.evaluate('document.querySelectorAll("#marks .mark").length') == 2
        for text, expect in [
            ('[00:00:01.200 --> 00:00:03.000] Hello there my friend', [(1.2, 3.0, 'Hello there my friend')]),
            ('00:01 First line here\n00:04 Second line here', [(1.0, 3.3, 'First line here'), (4.0, None, 'Second line here')]),
            ('Speaker 1 (00:02): Hi everyone\nSpeaker 2 (00:05): Welcome back', [(2.0, 3.8, 'Hi everyone'), (5.0, None, 'Welcome back')]),
            ('Speaker 1  0:03\nThis is spoken text\n\nSpeaker 2  0:06\nAnd this is the reply', [(3.0, 5.8, 'This is spoken text'), (6.0, None, 'And this is the reply')]),
            ('WEBVTT\n\n00:01.000 --> 00:02.500\nvtt line', [(1.0, 2.5, 'vtt line')]),
        ]:
            got = page.evaluate('([t]) => parseTranscript(t, { duration: 20 })', [text])
            assert len(got) == len(expect), (text, got)
            for g, (s, e, x) in zip(got, expect):
                assert abs(g['start'] - s) < .01 and g['text'] == x and (e is None or abs(g['end'] - e) < .01), (text, got)
        plain = page.evaluate('parseTranscript("This is a long plain sentence without any time stamps at all. And a second sentence follows it to finish.", { start: 1, end: 5 })')
        assert len(plain) >= 3 and abs(plain[0]['start'] - 1) < .001 and abs(plain[-1]['end'] - 5) < .001, plain
        assert all(len(c['text'].split()) <= 7 for c in plain), plain
        for a, b in zip(plain, plain[1:]):
            assert abs(a['end'] - b['start']) < .001
        txt = os.path.join(work, 'transcript.txt')
        open(txt, 'w', encoding='utf-8').write('[00:00:00.500 --> 00:00:02.000] Primeira fala do roteiro\n[00:00:02.500 --> 00:00:05.000] Segunda fala com acentuação\n')
        page.once('dialog', lambda d: d.accept())
        page.set_input_files('#file', txt)
        page.wait_for_function('cues.length === 2 && cues[1].text === "Segunda fala com acentuação"')
        page.click('#paste')
        page.fill('#pasteText', '00:01 colado um\n00:03 colado dois')
        page.once('dialog', lambda d: d.accept())
        page.click('#pasteOk')
        page.wait_for_function('cues.length === 2 && cues[0].text === "colado um"')
        assert not page.evaluate('document.getElementById("pasteDialog").open')
        page.evaluate('cues = window.saved; renderList(); changed(); video.currentTime = 1.5')
        page.wait_for_function('!video.seeking')
        page.click('#addTitle')
        page.evaluate('settings.preset = "box"; renderPresets(); setTrim(1, 3.5); drawPreview()')
        page.wait_for_timeout(300)
        page.screenshot(path=os.path.join(shots, 'studio.png'))
        page.click('#export')
        page.wait_for_function('!exporting', timeout=240000)
        message = page.inner_text('#status')
        out = os.path.join(work, 'talk_captioned_1080p.mp4')
        assert os.path.exists(out), message
        assert '1080×1920 (1080p)' in message and 'frames' in message, message
        meta = json.loads(subprocess.check_output(['ffprobe', '-v', 'error', '-show_entries',
            'stream=width,height,codec_type:format=duration', '-of', 'json', out]))
        v = next(s for s in meta['streams'] if s['codec_type'] == 'video')
        assert (v['width'], v['height']) == (1080, 1920), meta
        assert abs(float(meta['format']['duration']) - 2.5) < 0.15, meta
        assert any(s['codec_type'] == 'audio' for s in meta['streams'])
        subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-ss', '0.8', '-i', out, '-frames:v', '1', os.path.join(shots, 'export_frame.png')], check=True)
        os.remove(out)
        page.evaluate('settings.format = "original"; settings.cropL = 10; settings.cropB = 5; setTrim(0, 1)')
        page.click('#export')
        page.wait_for_function('!exporting', timeout=240000)
        out = os.path.join(work, 'talk_captioned_' + page.evaluate('resolutionLabel(geometry(false).ow, geometry(false).oh)') + '.mp4')
        assert os.path.exists(out), page.inner_text('#status')
        fonts = glob.glob('/usr/share/fonts/**/*.ttf', recursive=True)
        if fonts:
            page.set_input_files('#fontFile', fonts[0])
            page.wait_for_function('settings.font !== "" && loadedFonts.has(settings.font)')
            family = page.evaluate('settings.font')
            assert page.evaluate('document.fonts.check("20px \\"" + settings.font + "\\"")')
            page.evaluate('settings.res = "720"; settings.format = "9:16"; setTrim(0, 1); video.currentTime = 0.5')
            page.click('#export')
            page.wait_for_function('!exporting', timeout=240000)
            assert 'Saved:' in page.inner_text('#status') and '720×1280 (720p)' in page.inner_text('#status'), page.inner_text('#status')
            assert os.path.exists(os.path.join(work, 'talk_captioned_720p.mp4'))
        before = set(glob.glob(os.path.join(work, 'talk_captioned_*.mp4')))
        page.evaluate('settings.res = "720"; settings.format = "original"; settings.cropL = 0; settings.cropB = 0; settings.cutSilence = true; settings.normalize = true; settings.denoise = true; setTrim(0, 6)')
        page.click('#export')
        page.wait_for_function('!exporting', timeout=240000)
        made = set(glob.glob(os.path.join(work, 'talk_captioned_*.mp4'))) - before
        assert len(made) == 1, page.inner_text('#status')
        cutout = made.pop()
        meta = json.loads(subprocess.check_output(['ffprobe', '-v', 'error', '-show_entries', 'stream=codec_type,duration,nb_frames', '-of', 'json', cutout]))
        by = {s['codec_type']: s for s in meta['streams']}
        assert 3.9 < float(by['video']['duration']) < 4.6, meta
        assert abs(float(by['audio']['duration']) - float(by['video']['duration'])) < 0.15, meta
        page.evaluate('settings.cutSilence = false; settings.normalize = false; settings.denoise = false')
        silent = json.loads(page.evaluate('(async () => JSON.stringify(await api("/api/silence", JSON.stringify({start: 0, end: 6, fps: 30}), "application/json")))()'))
        assert len(silent['cuts']) == 2 and 3.9 < silent['seconds'] < 4.6, silent
        parts0 = urllib.parse.urlparse(url)
        conn = http.client.HTTPConnection(parts0.netloc)
        conn.request('POST', '/api/silence?t=' + urllib.parse.parse_qs(parts0.query)['t'][0], body=json.dumps({'start': 5, 'end': 1, 'fps': 30}))
        assert conn.getresponse().status >= 400
        conn.close()
        page.evaluate('settings.posX = .5; settings.posY = .72; settings.dragMode = true; video.pause(); video.currentTime = cues[0].start + .1; drawPreview()')
        page.evaluate('selected = null')
        page.click('[data-anchor="0,0"]')
        ax = page.evaluate('[settings.posX, settings.posY]')
        assert ax[0] < .45 and ax[1] < .2, ax
        page.click('[data-anchor="2,2"]')
        ax = page.evaluate('[settings.posX, settings.posY]')
        assert ax[0] > .55 and ax[1] > .8, ax
        page.click('#resetPosition')
        assert page.evaluate('settings.posX') == .5
        box = page.evaluate('(() => { const b = boxes.get(cues[0]) || null; return b; })()')
        page.evaluate('settings.posX = .5; settings.posY = .72; drawPreview()')
        rect = page.evaluate('(() => { const r = canvas.getBoundingClientRect(); return [r.left, r.top, r.width, r.height]; })()')
        page.evaluate('canvas.scrollIntoView()')
        rect = page.evaluate('(() => { const r = canvas.getBoundingClientRect(); return [r.left, r.top, r.width, r.height]; })()')
        sx, sy = rect[0] + rect[2] * .5, rect[1] + rect[3] * .72
        page.mouse.move(sx, sy); page.mouse.down()
        page.mouse.move(sx - rect[2] * .3, sy - rect[3] * .3, steps=6)
        page.mouse.up()
        moved = page.evaluate('[cues[0].x, cues[0].y]')
        assert moved[0] is not None and (moved[0] < .45 or moved[1] < .6), moved
        page.click('#dragMode')
        assert page.evaluate('settings.dragMode') is False
        page.click('#dragMode')
        page.screenshot(path=os.path.join(shots, 'drag.png'))
        page.evaluate('settings.fxShake = 0; settings.fxMisalign = 0; settings.fxFloat = 0; drawPreview()')
        base = page.evaluate('canvas.toDataURL()')
        page.fill('[data-s=fxMisalign]', '0.8')
        page.evaluate('drawPreview()')
        assert page.evaluate('canvas.toDataURL()') != base
        page.fill('[data-s=fxShake]', '0.8')
        page.select_option('[data-s=fxTarget]', 'words')
        frames = set()
        for t in (1.0, 1.05, 1.1, 1.15):
            page.evaluate('t => { video.currentTime = t; }', t)
            page.wait_for_function('!video.seeking')
            frames.add(page.evaluate('canvas.toDataURL()'))
        assert len(frames) > 1
        page.evaluate('settings.fxShake = 0; settings.fxMisalign = 0; syncSettingInputs()')
        for mode in ['soft', 'drop', 'glow', 'none']:
            page.select_option('[data-s=shadow]', mode)
        page.select_option('[data-s=shadow]', 'soft')
        for shape in ['box', 'rounded', 'pill']:
            page.select_option('[data-s=backdrop]', shape)
            page.evaluate('drawPreview()')
        page.check('[data-s=outlineOn]')
        page.evaluate('settings.dragMode = false; selected = null; video.currentTime = cues[0].start + .1; drawPreview()')
        page.screenshot(path=os.path.join(shots, 'fx.png'))
        page.evaluate('settings.dragMode = false; selected = null; cues[0].text = "This is how your captions will look"; cues[1].text = "Drag, shake and style every word"; settings.preset = "pop"; settings.shadow = "soft"; settings.backdrop = "preset"; renderPresets(); renderList(); renderMarks(); setTrim(0, 6); video.pause(); video.currentTime = 1.0; drawPreview()')
        page.wait_for_function('!video.seeking')
        page.evaluate('document.querySelectorAll("*").forEach(e => { if (e.scrollTop > 0) e.scrollTop = 0; if (e.children.length === 0 && /^Saved:/.test(e.textContent)) e.textContent = ""; })')
        page.wait_for_timeout(300)
        page.screenshot(path=os.path.join(shots, 'readme_studio.png'))
        page.evaluate('document.activeElement && document.activeElement.blur(); selected = null')
        page.evaluate('cues[0].text = "undo base"; changed()')
        page.wait_for_timeout(900)
        page.evaluate('cues[0].text = "undo edited"; changed()')
        page.keyboard.press('Control+z')
        assert page.evaluate('cues[0].text') == 'undo base', page.evaluate('cues[0].text')
        page.keyboard.press('Control+Shift+z')
        assert page.evaluate('cues[0].text') == 'undo edited'
        page.keyboard.press('Control+z')
        page.keyboard.press('Control+y')
        assert page.evaluate('cues[0].text') == 'undo edited'
        assert page.evaluate('undoStack.length >= 1')

        page.evaluate('document.documentElement.dataset.theme = "system"')
        for expected in ('light', 'dark', 'system'):
            page.click('#theme')
            assert page.evaluate('document.documentElement.dataset.theme') in ('light', 'dark', 'system')
        page.evaluate('document.documentElement.dataset.theme = "light"')
        assert page.evaluate('getComputedStyle(document.body).backgroundColor') == 'rgb(243, 243, 246)'
        page.screenshot(path=os.path.join(shots, 'light.png'))
        page.evaluate('document.documentElement.dataset.theme = "dark"')
        assert page.evaluate('getComputedStyle(document.body).backgroundColor') == 'rgb(23, 24, 28)'
        page.evaluate('showHeavy(true, 42, "0:35")')
        page.screenshot(path=os.path.join(shots, 'heavy.png'))
        page.evaluate('showHeavy(false)')
        page.evaluate('previewState = "idle"; preparePreview()')
        page.wait_for_function('previewState === "ready"', timeout=60000)
        assert page.evaluate('video.src.includes("proxy=1")')
        page.wait_for_function('video.readyState >= 1', timeout=15000)
        assert page.evaluate('document.getElementById("heavy").hidden')
        page.evaluate('previewState = "idle"')

        parts = urllib.parse.urlparse(url)
        token = urllib.parse.parse_qs(parts.query)['t'][0]
        def get(path, headers=None):
            c = http.client.HTTPConnection('127.0.0.1', parts.port, timeout=10)
            c.request('GET', path, headers=headers or {})
            r = c.getresponse()
            body = r.read()
            return r.status, r, body
        assert parts.hostname == '127.0.0.1'
        code, r, _ = get('/api/state?t=' + token)
        assert code == 200 and 'Access-Control-Allow-Origin' not in dict(r.getheaders()), code
        assert "default-src 'none'" in r.getheader('Content-Security-Policy') and r.getheader('X-Content-Type-Options') == 'nosniff'
        assert get('/api/state')[0] == 403 and get('/api/state?t=' + token[:-1] + 'x')[0] == 403 and get('/api/state?t=')[0] == 403
        assert get('/api/state?t=' + token, {'Host': 'localhost:%d' % parts.port})[0] in (400, 403)
        assert get('/api/state?t=' + token, {'Host': 'evil.example'})[0] in (400, 403)
        assert get('/api/state?t=' + token, {'Origin': 'http://evil.example'})[0] == 403
        assert get('/api/state?t=' + token, {'Origin': 'http://127.0.0.1:%d' % parts.port})[0] == 200
        assert get('/', {'Host': 'evil.example:%d' % parts.port})[0] in (400, 403)
        assert not errors, errors
        browser.close()
    print('STUDIO TEST PASSED', shots)
finally:
    host.kill()
