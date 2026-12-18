"""Smoke-test the packaged Windows launcher with isolated input and process-scoped messages."""
import ctypes as C
from ctypes import wintypes as W
from pathlib import Path
from subprocess import Popen
from tempfile import TemporaryDirectory
from shutil import copyfile
from time import monotonic, sleep

root = Path(__file__).resolve().parents[1]
user = C.windll.user32
callback = C.WINFUNCTYPE(W.BOOL, W.HWND, W.LPARAM)
user.GetWindowThreadProcessId.argtypes = [W.HWND, C.POINTER(W.DWORD)]
user.PostMessageW.argtypes = [W.HWND, W.UINT, W.WPARAM, W.LPARAM]
user.SendMessageW.argtypes = [W.HWND, W.UINT, W.WPARAM, W.LPARAM]
user.GetWindowTextW.argtypes = [W.HWND, W.LPWSTR, C.c_int]
user.GetClassNameW.argtypes = [W.HWND, W.LPWSTR, C.c_int]


def windows(parent=None):
    found = []

    @callback
    def collect(hwnd, _):
        pid = W.DWORD()
        user.GetWindowThreadProcessId(hwnd, C.byref(pid))
        if pid.value == process.pid:
            title, name = C.create_unicode_buffer(256), C.create_unicode_buffer(256)
            user.GetWindowTextW(hwnd, title, 256)
            user.GetClassNameW(hwnd, name, 256)
            found.append((hwnd, title.value, name.value, bool(user.IsWindowVisible(hwnd))))
        return True

    if parent:
        user.EnumChildWindows(W.HWND(parent), collect, 0)
    else:
        user.EnumWindows(collect, 0)
    return found


def wait_for(condition):
    deadline = monotonic() + 12
    while monotonic() < deadline:
        match = condition()
        if match:
            return match
        sleep(.08)
    raise RuntimeError(str(windows()))


def launcher():
    return next((h for h, title, name, visible in windows()
                 if visible and title == "Muzu" and name.startswith("WindowsForms")), None)


def query(hwnd, term):
    edit = next(h for h, _, n, _ in windows(hwnd) if "EDIT" in n.upper())
    value = C.create_unicode_buffer(term)
    user.SendMessageW(edit, 12, 0, C.addressof(value))
    sleep(.15)
    listing = next(h for h, _, n, visible in windows(hwnd) if "LISTBOX" in n.upper() and visible)
    count = user.SendMessageW(listing, 395, 0, 0)
    assert count > 0, term
    print(term, count)
    return edit


import os
import sys
import json
import math
if __name__ == "__main__":
    binary = Path(os.environ.get("MUZU_TEST_BINARY", root / "out/Muzu/Muzu.exe"))
    watch = "--watch" in sys.argv
    if watch:
        user.SetProcessDPIAware()
        exe = binary
        process = Popen([str(exe)])
        main = wait_for(launcher)
        sleep(3)
        def chord():
            keys = [17,18,32]
            if any(user.GetAsyncKeyState(k)&32768 for k in keys+[16,91,92]):
                raise RuntimeError("Release modifiers before the test")
            for key in keys:
                user.keybd_event(key,0,0,0)
            for key in reversed(keys):
                user.keybd_event(key,0,2,0)
        if user.GetForegroundWindow() != main:
            user.SetForegroundWindow(main)
        if user.GetForegroundWindow() == main:
            chord()
            wait_for(lambda:not launcher())
            sleep(2)
            chord()
            wait_for(launcher)
            print("Ctrl Alt Space hid and reopened Muzu",flush=True)
        else:
            print("Skipped keypress because launcher was not foreground")
        rect = W.RECT()
        user.GetClientRect(main,C.byref(rect))
        def click(x,y):
            pos = (round(y*rect.bottom/454)<<16) | round(x*rect.right/440)
            user.PostMessageW(main,513,1,pos)
            user.PostMessageW(main,514,0,pos)
        catalog=json.loads((root/"site/actions.json").read_text())
        for index,(label,entries) in enumerate(catalog.items()):
            wait_for(launcher)
            angle = index*math.pi/4
            sleep(1.4)
            click(220+126*math.sin(angle),232-126*math.cos(angle))
            listing=wait_for(lambda: next((h for h,_,name,v in windows(main) if "LISTBOX" in name.upper() and v),None))
            count=user.SendMessageW(listing,395,0,0)
            assert count==len(entries),(label,count)
            for i in range(count):
                assert user.SendMessageW(listing,390,i,0)==i
                sleep(.85)
            print(label,count,"rows inspected",flush=True)
            click(55,30)
            sleep(.5)
        user.PostMessageW(main,16,0,0)
        process.wait(timeout=6)

    with TemporaryDirectory(prefix="muzu-live-") as tmp:
        path = Path(tmp) / "sample.png"
        copyfile(root / "site/launcher.png", path)
        second = path.with_name("second.png")
        copyfile(path, second)
        started = monotonic()
        process = Popen([str(binary), str(path), str(second)])
        try:
            main = wait_for(launcher)
            print("Launcher visible after", round(monotonic()-started, 2), "s")
            sleep(3)
            from subprocess import check_output
            print("Working set MiB", check_output(["powershell", "-NoProfile", "-Command",
                  f"[math]::Round((Get-Process -Id {process.pid}).WorkingSet64 / 1MB,1)"]).decode().strip())
            print("launcher visible", main)
            for term in ("window", "Capture", "Settings", "Clipboard", "Explorer", "Quick", "Care"):
                if not watch: query(main, term)
            if watch: sleep(2)
            edit = query(main, "JPEG copy")
            if watch: sleep(3)
            user.PostMessageW(edit, 256, 13, 0)
            target = path.with_name("sample - muzu.jpg")
            wait_for(target.is_file)
            assert target.read_bytes()[:2] == bytes([255, 216])
            assert path.read_bytes() == (root / "site/launcher.png").read_bytes()
            print("JPEG saved", target.stat().st_size, "source unchanged")
            prompt = wait_for(lambda: next((h for h, title, _, v in windows()
                                            if v and "Saved" in title and
                                            any("COMBOBOX" in n.upper() for _, _, n, _ in windows(h))), None))
            combo = next(h for h, _, n, _ in windows(prompt) if "COMBOBOX" in n.upper())
            assert user.SendMessageW(combo, 326, 0, 0) == 2
            def comparison():
                for h, _, _, _ in windows(prompt):
                    value = C.create_unicode_buffer(500)
                    user.SendMessageW(h, 13, 500, C.addressof(value))
                    if "→" in value.value:
                        return True
            wait_for(comparison)
            if watch: sleep(3)
            user.PostMessageW(combo, 256, 40, 0)
            wait_for(lambda: user.SendMessageW(combo, 327, 0, 0) == 1)
            wait_for(comparison)
            if watch: sleep(3)
            print("two outputs, switched result and compared sizes")
            user.PostMessageW(prompt, 16, 0, 0)
            sleep(.3)
            user.PostMessageW(main, 786, 1, 0)
            wait_for(launcher)
            print("hotkey handler reopened")
            user.PostMessageW(main, 16, 0, 0)
            assert process.wait(timeout=6) == 0
        finally:
            if process.poll() is None:
                process.terminate()
                process.wait(timeout=5)
