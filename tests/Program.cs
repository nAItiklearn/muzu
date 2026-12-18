using Muzu;
using System.Drawing.Imaging;
using System.IO.Compression;
using PdfSharp.Pdf.IO;

class Checks
{
    static int count;
    static void Check(bool condition,string name)
    {
        if(!condition)throw new Exception(name);
        Console.WriteLine($"ok {++count} {name}");
    }
    [STAThread]
    static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2); Application.EnableVisualStyles();
        var temp=Directory.CreateTempSubdirectory("muzu-");
        string PathFor(string name)=>Path.Combine(temp.FullName,name);
        try{
            Check(!Launcher.CanSaveMasks(true,1)&&!Launcher.CanSaveMasks(false,0)&&Launcher.CanSaveMasks(false,2),"no save during a drag");
            using(var test=new Bitmap(8,8)){
                Launcher.ApplyMasks(test,[new Rectangle(0,0,2,2),new Rectangle(6,6,2,2)]);
                test.Save(PathFor("mask.png"),ImageFormat.Png);
                using var saved=new Bitmap(PathFor("mask.png"));
                Check(saved.GetPixel(0,0).ToArgb()==Color.Black.ToArgb()&&saved.GetPixel(7,7).ToArgb()==Color.Black.ToArgb()&&saved.GetPixel(4,4).A==0,"saved redaction pixels");
            }
            var file=PathFor("gradient.png");
            using(var image=new Bitmap(1024,768)){
                using var g=Graphics.FromImage(image);
                g.Clear(Color.Azure);
                for(int x=0;x<1000;x+=4)g.DrawLine(Pens.SteelBlue,x,0,1024-x,768);
                image.Save(file,ImageFormat.Png);
            }
            string hash=Launcher.Hash(file);
            string Make()=>Processing.Output(file,"smaller",".jpg",p=>Processing.Photo(file,p,0,50000));
            var small=Make();
            Check(new FileInfo(small).Length<=50000,"JPEG cap");
            Check(Make()!=small&&Launcher.Hash(file)==hash,"no overwrite");
            Processing.Photo(file,PathFor("square.png"),300,0,"square");
            using(var square=Image.FromFile(PathFor("square.png")))Check(square.Width==300&&square.Height==300,"crop and resize");
            var table=PathFor("table.csv");
            File.WriteAllText(table,"name,value\nA,\"one,two\"");
            var json=PathFor("table.json");
            Processing.Json(table,json,"Table to JSON");
            using(var parsed=System.Text.Json.JsonDocument.Parse(File.ReadAllText(json)))
                Check(parsed.RootElement[0].GetProperty("value").GetString()=="one,two","quoted CSV");
            Check(Launcher.Supports(file,"JPEG copy")&&!Launcher.Supports(table,"JPEG copy"),"action filtering");
            var collage=PathFor("collage.png");
            Processing.Collage([file,small],collage);
            using(var grid=Image.FromFile(collage))Check(grid.Width==1280,"image grid");
            using(var drawing=new PdfSharp.Pdf.PdfDocument()){
                var sheet=drawing.AddPage();
                Check(Launcher.CanInk(sheet),"standard ink geometry");
                sheet.CropBox=new PdfSharp.Pdf.PdfRectangle(new PdfSharp.Drawing.XPoint(50,70),new PdfSharp.Drawing.XPoint(350,470));
                Check(!Launcher.CanInk(sheet),"offset ink crop rejected");
            }
            var pdf=PathFor("pages.pdf");
            Processing.Pdf([file,small],pdf,"Merge PDF or images");
            using(var pages=PdfReader.Open(pdf,PdfDocumentOpenMode.Import))Check(pages.PageCount==2,"PDF merge");
            var page=PathFor("one.pdf");
            Processing.Pdf([pdf],page,"Extract page",page:2);
            using(var pages=PdfReader.Open(page,PdfDocumentOpenMode.Import))Check(pages.PageCount==1,"extract page");
            var secure=PathFor("secure.pdf");
            Processing.Pdf([page],secure,"Protect PDF","example-test");
            using(var pages=PdfReader.Open(secure,"example-test",PdfDocumentOpenMode.Import))Check(pages.PageCount==1,"password PDF");
            Check(System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(secure)).Contains("AESV"),"AES protected file");
            var rendered=Launcher.ExportPages(pdf,1).GetAwaiter().GetResult();
            Check(File.Exists(rendered),"render PDF page");
            var flattened=Launcher.ExportPages(pdf,null).GetAwaiter().GetResult();
            using(var pages=PdfReader.Open(flattened,PdfDocumentOpenMode.Import))Check(pages.PageCount==2,"flatten PDF");
            var zip=PathFor("bundle.zip");
            Processing.Zip([file,small],zip,default);
            Check(Launcher.Hash(Path.Combine(Processing.Unzip(zip),"gradient.png"))==hash,"ZIP roundtrip");
            var bad=PathFor("bad.zip");
            using(var archive=ZipFile.Open(bad,ZipArchiveMode.Create))archive.CreateEntry("../escaped.txt");
            try{Processing.Unzip(bad);throw new Exception("unsafe extraction");}catch(IOException){}
            Check(!File.Exists(PathFor("escaped.txt")),"reject parent path");
            var broken=PathFor("partial.zip");
            using(var archive=ZipFile.Open(broken,ZipArchiveMode.Create)){
                archive.CreateEntry("first.txt");
                archive.CreateEntry("first.txt");
            }
            try{Processing.Unzip(broken);throw new Exception("duplicate accepted");}catch(IOException){}
            Check(!Directory.Exists(PathFor("partial - unpacked"))&&!Directory.EnumerateDirectories(temp.FullName,".muzu-*").Any(),"failed extraction leaves no partial files");
            File.Copy(zip,broken,true);
            Check(Directory.Exists(Processing.Unzip(broken)),"retry extraction");
            foreach(int x in new[]{0,-1920}){
                var area=new Rectangle(x,20,1919,1060);
                var left=Launcher.LayoutFor("Left half",area,default);
                var right=Launcher.LayoutFor("Right half",area,default);
                Check(left.Right==right.Left&&Rectangle.Union(left,right)==area,"odd width halves "+x);
            }
            if(args.Contains("--media")){
                var webp=PathFor("file.webp");
                Processing.Media(file,webp,["-frames:v","1","-c:v","libwebp"],default);
                Check(new FileInfo(webp).Length>50,"FFmpeg WebP");
            }
            using var app=new Launcher([]);
            app.Show();Application.DoEvents();
            using var screenshot=new Bitmap(app.Width,app.Height);
            app.DrawToBitmap(screenshot,app.ClientRectangle);
            if(args.Contains("--snapshot"))screenshot.Save("out/launcher.png",ImageFormat.Png);
            var search=app.Controls.OfType<TextBox>().Single();
            var list=app.Controls.OfType<ListBox>().Single();
            search.Text="jpeg";
            Check(list.Items.Count>1,"search");
            search.Text="no-such-action";
            Check(list.Items.Count==0,"no match");
            app.busy=true;
            app.RequestQuit();
            Check(!app.IsDisposed,"busy tray quit blocked");
            app.busy=false;
            app.RequestQuit();
            Check(app.IsDisposed,"idle tray quit succeeds");
        }finally{temp.Delete(true);}
    }
}

