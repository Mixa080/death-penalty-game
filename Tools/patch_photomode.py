import io

def patch(path, pairs):
    s = open(path, 'rb').read().decode('utf-8').replace('\r\n', '\n')
    for old, new in pairs:
        if old not in s:
            raise SystemExit('ANCHOR MISSING in %s: %r' % (path, old[:70]))
        s = s.replace(old, new, 1)
    open(path, 'wb').write(s.replace('\n', '\r\n').encode('utf-8'))
    print('patched', path)

# Ручной camera.Render() в URP падает в нативном крэше при куллинге.
# Снимаем экран штатно через ScreenCapture после кадра.
start_marker = '        private void Capture(string name)'
s = open('Rubezh/Assets/_Game/Scripts/Unity/PhotoMode.cs', 'rb').read().decode('utf-8').replace('\r\n', '\n')
start = s.index(start_marker)
end = s.index('\n        }\n', s.index('Destroy(target);', start)) + len('\n        }\n')
new_capture = '''        private void Capture(string name)
        {
            StartCoroutine(CaptureNextFrame(name));
        }

        private IEnumerator CaptureNextFrame(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, name + ".png"));
            Debug.Log("PhotoMode captured " + name);
        }
'''
s = s[:start] + new_capture + s[end:]
open('Rubezh/Assets/_Game/Scripts/Unity/PhotoMode.cs', 'wb').write(s.replace('\n', '\r\n').encode('utf-8'))
print('patched PhotoMode capture')
