"""End-to-end test of the caption studio: import SRT, try every preset, trim and export.
Needs Mono, FFmpeg and Playwright for Python.  Usage: python3 tests/studio_test.py [screenshot_dir]"""
import json, os, subprocess, sys, tempfile
from playwright.sync_api import sync_playwright

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
work = tempfile.mkdtemp()
shots = sys.argv[1] if len(sys.argv) > 1 else work
os.makedirs(shots, exist_ok=True)
video, srt, exe = (os.path.join(work, n) for n in ('talk.webm', 'subs.srt', 'host.exe'))
subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-f', 'lavfi', '-i', 'testsrc2=s=1280x720:r=30:d=6',
                '-f', 'lavfi', '-i', 'sine=d=6', '-c:v', 'libvpx-vp9', '-deadline', 'realtime', '-cpu-used', '8',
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
        page = browser.new_page(viewport={'width': 1360, 'height': 860})
        errors = []
        page.on('pageerror', lambda e: errors.append(str(e)))
        page.goto(url)
        page.wait_for_function('typeof info === "object" && video.readyState >= 2 && document.getElementById("file").onchange !== null')
        page.set_input_files('#file', srt)
        page.wait_for_function('cues.length === 2')
        assert page.evaluate('cues[1].text') == 'ação, coração e emoção'
        ids = page.evaluate('PRESETS.map(p => p.id)')
        assert len(ids) == 10
        page.evaluate('video.currentTime = 1.5')
        page.wait_for_function('!video.seeking')
        for i in ids:
            page.evaluate(f'settings.preset = "{i}"; renderPresets(); drawPreview()')
            data = page.evaluate('canvas.toDataURL("image/png")')
            import base64
            open(os.path.join(shots, f'preset_{i}.png'), 'wb').write(base64.b64decode(data.split(',')[1]))
        # Clicking a caption jumps to it, both paused and playing.
        page.evaluate('video.pause(); video.currentTime = 0')
        page.locator('.cue textarea').nth(1).click()
        page.wait_for_function('!video.seeking && video.currentTime >= 3.1 && video.currentTime < 3.6 && video.paused')
        page.evaluate('video.currentTime = 0; video.play()')
        page.wait_for_function('!video.paused')
        page.locator('.cue').nth(1).click(position={'x': 5, 'y': 5})
        page.wait_for_function('video.currentTime >= 3.05 && !video.paused')
        # A new caption must not overlap an existing one, and gets the keyboard focus.
        page.evaluate('video.pause(); video.currentTime = 1')
        page.wait_for_function('!video.seeking')
        page.click('#add')
        assert page.evaluate('selected.start >= 5.4 && selected.end > selected.start && document.activeElement.tagName === "TEXTAREA"'), page.evaluate('JSON.stringify(cues)')
        page.locator('.cue.selected .delete').click()
        # The toolbar stays visible with a long list.
        page.evaluate('window.saved = cues.slice(); for (let i = 0; i < 40; i++) cues.push({start: i / 10, end: i / 10 + .1, text: "x" + i}); renderList(); document.getElementById("list").scrollTop = 99999')
        assert page.locator('#add').is_visible() and page.locator('#add').bounding_box()['y'] < 200
        assert page.evaluate('document.getElementById("list").scrollTop > 0')
        page.screenshot(path=os.path.join(shots, 'long_list.png'))
        page.evaluate('cues = window.saved; renderList(); video.currentTime = 1.5')
        page.wait_for_function('!video.seeking')
        page.click('#addTitle')
        page.evaluate('settings.preset = "box"; renderPresets(); setTrim(1, 3.5); drawPreview()')
        page.wait_for_timeout(300)
        page.screenshot(path=os.path.join(shots, 'studio.png'))
        page.click('#export')
        page.wait_for_function('!exporting', timeout=240000)
        message = page.inner_text('#status')
        out = os.path.join(work, 'talk_captioned.mp4')
        assert os.path.exists(out), message
        meta = json.loads(subprocess.check_output(['ffprobe', '-v', 'error', '-show_entries',
            'stream=width,height,codec_type:format=duration', '-of', 'json', out]))
        v = next(s for s in meta['streams'] if s['codec_type'] == 'video')
        assert (v['width'], v['height']) == (1080, 1920), meta
        assert abs(float(meta['format']['duration']) - 2.5) < 0.15, meta
        assert any(s['codec_type'] == 'audio' for s in meta['streams'])
        subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', '-ss', '0.8', '-i', out, '-frames:v', '1', os.path.join(shots, 'export_frame.png')], check=True)
        # Original format with a manual crop must export too.
        os.remove(out)
        page.evaluate('settings.format = "original"; settings.cropL = 10; settings.cropB = 5; setTrim(0, 1)')
        page.click('#export')
        page.wait_for_function('!exporting', timeout=240000)
        assert os.path.exists(out), page.inner_text('#status')
        assert not errors, errors
        browser.close()
    print('STUDIO TEST PASSED', shots)
finally:
    host.kill()
