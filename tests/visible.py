"""Visible conversion tests. All writes go to a new directory under out/."""
import json
import os
import subprocess
import tempfile
import zipfile
import sys
from pathlib import Path
from time import sleep
from PIL import Image
import live

root = live.root
user = live.user
dest = Path(tempfile.mkdtemp(prefix="visible-",dir=root/"out"))
print(dest,flush=True)
log = dest/"checks.txt"
engine = next((Path(os.environ["LOCALAPPDATA"])/"Microsoft/WinGet/Packages").glob("Gyan.FFmpeg*/*/bin/ffmpeg.exe"))
probe = engine.with_name("ffprobe.exe")
catalog = json.loads((root/"site/actions.json").read_text())["Files"]
photos = [root/"site"/f"{name}.jpg" for name in ("lake","forest","trail")]
exe = Path(os.environ.get("MUZU_TEST_BINARY", root/"out/Muzu/Muzu.exe"))

def run(label, inputs, answers=()):
    folder=dest/label.replace("/","-")
    folder.mkdir()
    paths=[Path(live.copyfile(f,folder/f.name)) for f in inputs]
    live.process=proc=subprocess.Popen([str(exe), *map(str,paths)])
    try:
        main=live.wait_for(live.launcher)
        sleep(.8)
        edit=live.query(main,label)
        sleep(1.4)
        user.PostMessageW(edit,256,13,0)
        for answer in answers:
            def prompt():
                for h,title,cls,visible in live.windows():
                    if h!=main and visible:
                        if answer=="yes" and cls=="#32770": return h,None
                        for child,_,kind,v in live.windows(h):
                            if v and "EDIT" in kind.upper(): return h,child
            form,box=live.wait_for(prompt)
            if box:
                val=live.C.create_unicode_buffer(answer)
                user.SendMessageW(box,12,0,live.C.addressof(val))
            sleep(1)
            if box: user.PostMessageW(box,256,13,0)
            else: user.PostMessageW(form,273,6,0)
            sleep(.3)
        receipt=live.wait_for(lambda:next((h for h,t,c,v in live.windows() if v and "Saved" in t),None))
        sleep(1.8)
        outputs=[f for f in folder.iterdir() if f not in paths]
        assert len(outputs)==1, outputs
        for f,g in zip(paths,inputs): assert f.read_bytes()==g.read_bytes()
        user.PostMessageW(receipt,16,0,0)
        sleep(.3)
        user.PostMessageW(main,16,0,0)
        proc.wait(timeout=5)
        return outputs[0]
    finally:
        if proc.poll() is None:
            proc.terminate()
            proc.wait(timeout=5)

def record(label, result):
    line=label+" | "+str(result)
    print(line,flush=True)
    with log.open("a",encoding="utf8") as f:f.write(line+"\n")

def photos_test():
    for i,label in enumerate(catalog[1:9]+["Image collage"]):
        src=photos[i%3]
        opts={"Fit JPEG to KB":["100"],"Resize width":["640"]}
        out=run(label,photos if i==8 else [src],opts.get(label,[]))
        with Image.open(src) as before, Image.open(out) as after:
            after.load()
            w,h=before.size
            if i==2: assert out.stat().st_size<=100000
            elif i==3: assert after.width==640
            elif i==4: assert after.width==after.height==min(w,h)
            elif i==5: assert after.size==(h,w)
            elif i==6: assert after.getpixel((10,10))[:3]==before.getpixel((w-11,10))[:3]
            elif i==7: assert not after.getexif()
            elif i==8: assert after.size==(1280,1280)
            else: assert after.size==(w,h)
            record(label,(after.format,after.size,out.stat().st_size))

def documents():
    file=dest/"sample.csv"
    file.write_text('name,location\nMuzu,"New Delhi, India"\n')
    result=run("Table to JSON",[file])
    expected=[{"name":"Muzu","location":"New Delhi, India"}]
    assert json.loads(result.read_bytes())==expected
    record("Table to JSON","verified values")
    for action in ("Format JSON","Minify JSON"):
        result=run(action,[result])
        assert json.loads(result.read_bytes())==expected
        record(action,result.stat().st_size)
    archive=run("Create ZIP",photos)
    with zipfile.ZipFile(archive) as z: assert z.testzip() is None
    record("Create ZIP","CRC passed")
    extracted=run("Extract ZIP",[archive])
    for photo in photos: assert (extracted/photo.name).read_bytes()==photo.read_bytes()
    record("Extract ZIP","three identical files")
    pdf=run("Merge PDF or images",photos,["yes"])
    assert pdf.read_bytes().startswith(b"%PDF")
    record("Merge PDF",pdf.stat().st_size)
    for action,answer in [("Rotate PDF",[]),("Reverse PDF",[]),("Extract page",["2"]),("Protect PDF",["test-pass"])]:
        out=run(action,[pdf],answer)
        raw=out.read_bytes()
        assert raw.startswith(b"%PDF") and (action!="Protect PDF" or b"/Encrypt" in raw)
        record(action,len(raw))

def page_test():
    from PyPDF2 import PdfReader
    pdf = dest / "three-pages.pdf"
    images = [Image.new("RGB", (width, 512), color) for width, color in
              [(400, "lavender"), (500, "peachpuff"), (600, "powderblue")]]
    images[0].save(pdf, save_all=True, append_images=images[1:])
    arranged = run("Arrange PDF pages", [pdf], ["3, 1"])
    pages = PdfReader(arranged).pages
    assert [int(p.mediabox.width) for p in pages] == [600, 400]
    record("Arrange PDF pages", "kept 3 then 1")
    stamped = run("Number PDF pages", [arranged], ["yes"])
    pages = PdfReader(stamped).pages
    assert len(pages) == 2
    for i, page in enumerate(pages, 1):
        assert f"{i}/2" in page.extract_text().replace(" ", "")
    record("Number PDF pages", "read both stamped footers")

def media_test():
    movie=dest/"scene.mp4"
    subprocess.run([engine,"-loglevel","error","-loop","1","-i",photos[0],"-f","lavfi","-i","sine=frequency=300:duration=3","-t","3","-vf","scale=640:400","-pix_fmt","yuv420p","-c:v","libx264","-c:a","aac",movie],check=True)
    for name in catalog[catalog.index("WebP image"):catalog.index("Trim audio")+1]:
        src=photos[1] if name=="WebP image" else webp if name.startswith("HEIC") else movie
        out=run(name,[src],["1","1"] if name.startswith("Trim") else [])
        if name=="WebP image":webp=out
        data=json.loads(subprocess.check_output([probe,"-v","error","-show_streams","-show_format","-of","json",out]))
        streams=data["streams"]
        assert streams
        duration=float(data["format"].get("duration",0))
        if "half speed" in name:assert 5.5<duration<6.5
        if "double speed" in name:assert 1.25<duration<1.8
        if name.startswith("Trim"):assert .9<duration<1.25
        if name=="Mute video":assert all(s["codec_type"]!="audio" for s in streams)
        if name=="Mono audio":assert streams[0]["channels"]==1
        if name=="Square video crop":assert streams[0]["width"]==streams[0]["height"]
        if name=="Rotate video clockwise":assert streams[0]["width"]==400
        if name=="Video to 720p":assert streams[0]["height"]==720
        record(name,([s["codec_name"] for s in streams],duration))

if __name__=="__main__":
    for group in sys.argv[1:]:
        {"pages":page_test,"photos":photos_test,"documents":documents,"media":media_test}[group]()
