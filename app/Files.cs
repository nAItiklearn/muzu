namespace Muzu;

sealed partial class Launcher
{
    static void Reveal(string path)=>Launch("explorer.exe","/select,",path);
    void Pick()
    {
        busy=true;
        try{
            using var d=new OpenFileDialog{Multiselect=true,Title="Choose files to work on"};
            if(d.ShowDialog()==DialogResult.OK){files=d.FileNames;SelectGroup("Files");Show();Activate();}
        }finally{busy=false;}
    }
    string[] Selection()
    {
        if(files.Length>0)return files;
        using var d=new OpenFileDialog{Multiselect=true};
        if(d.ShowDialog()!=DialogResult.OK)throw new OperationCanceledException();
        return d.FileNames;
    }
    static int Number(string label,int def,int max=100000)
    {
        if(int.TryParse(Ask(label,def.ToString()),out int n)&&n>=1&&n<=max)return n;
        throw new ArgumentException($"Enter a number between 1 and {max}.");
    }

    static readonly string[] photo=["JPEG copy","PNG copy","Fit JPEG to KB","Resize width","Square crop","Rotate right","Mirror","Strip metadata"];
    static readonly string[] pdf=["Merge PDF or images","Extract page","Rotate PDF","Protect PDF"];
    static readonly Dictionary<string,(string ext,string[] args)> media=new(){
        ["WebP image"]=(".webp",["-frames:v","1","-c:v","libwebp"]),
        ["HEIC / AVIF to JPEG"]=(".jpg",["-frames:v","1","-q:v","2"]),
        ["MP4 video"]=(".mp4",["-c:v","libx264","-pix_fmt","yuv420p","-c:a","aac"]),
        ["Compress video"]=(".mp4",["-c:v","libx264","-crf","29","-c:a","aac","-b:a","96k"]),
        ["Mute video"]=(".mp4",["-an","-c:v","libx264"]),
        ["Video to GIF"]=(".gif",["-vf","fps=12,scale=480:-1"]),
        ["Video thumbnail"]=(".png",["-frames:v","1"]),
        ["MP3 audio"]=(".mp3",["-vn","-q:a","2"]),
        ["WAV audio"]=(".wav",["-vn"]),
        ["FLAC audio"]=(".flac",["-vn"]),
        ["Normalize audio"]=(".wav",["-vn","-af","loudnorm"]),
        ["Trim video"]=(".mp4",[]),
        ["Trim audio"]=(".mp3",[])
    };

    int Priority(string label)
    {
        if(files.Length==0)return 0;
        var ext=Path.GetExtension(files[0]).ToLowerInvariant();
        return ext switch{
            ".zip" when label=="Extract ZIP"=>3,
            ".pdf" when pdf.Contains(label)=>3,
            ".heic" or ".avif" when label.StartsWith("HEIC")=>3,
            ".webp" when label=="HEIC / AVIF to JPEG"=>3,
            ".png" or ".jpg" or ".bmp" or ".jpeg" or ".gif" or ".tiff" when photo.Contains(label)=>2,
            ".mp4" or ".mov" or ".avi" or ".mkv" or ".webm" when media.ContainsKey(label)=>2,
            ".wav" or ".flac" or ".mp3" or ".m4a" or ".ogg" when label.Contains("audio")=>3,
            _ when label=="Create ZIP"=>1,
            _=>0
        };
    }

    void FileTools()
    {
        Add("Files","Choose other files",Pick);
        foreach(var label in photo.Concat(pdf).Concat(media.Keys).Concat(["Create ZIP","Extract ZIP"]))
            tools.Add(new("Files",label,()=>ConvertFiles(label)));
    }

    static string Password()
    {
        using var dialog=new Form{Text="Password for new PDF",ClientSize=new Size(340,92),StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog};
        var input=new TextBox{UseSystemPasswordChar=true,Top=12,Left=12,Width=316};
        var ok=new Button{Text="Protect",DialogResult=DialogResult.OK,Left=225,Top=48,Width=103};
        dialog.Controls.AddRange([input,ok]);dialog.AcceptButton=ok;
        return dialog.ShowDialog()==DialogResult.OK&&input.Text.Length>0?input.Text:throw new OperationCanceledException();
    }

    async Task ConvertFiles(string label)
    {
        string[] paths=Selection();
        int width=label=="Resize width"?Number("Width in pixels",1080,30000):0;
        long limit=label=="Fit JPEG to KB"?1000L*Number("Maximum KB. Dimensions may shrink.",100):0;
        int page=label=="Extract page"?Number("Page number",1):1;
        string secret=label=="Protect PDF"?Password():"";
        string[] trim=[];
        if(label.StartsWith("Trim")){
            if(!int.TryParse(Ask("Start in seconds","0"),out int start)||start<0)throw new ArgumentException("Enter a nonnegative start time.");
            trim=["-ss",start.ToString(),"-t",Number("Duration in seconds",10).ToString()];
        }
        if(label=="Merge PDF or images"&&!Confirm("Combine in this order?\n"+string.Join("\n",paths.Select(Path.GetFileName))))return;
        using var cts=new CancellationTokenSource();
        using var progress=new Form{Text="Muzu",TopMost=true,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(360,96),ControlBox=false};
        var button=new Button{Text="Cancel remaining work",Dock=DockStyle.Bottom,Height=36};
        button.Click+=(_,_)=>{button.Enabled=false;cts.Cancel();};
        var message=new Label{Text=label+"…",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter};
        progress.Controls.AddRange([message,button]);progress.Show();
        var outputs=new List<string>();
        try{
            await Task.Run(()=>{
                var token=cts.Token;
                if(label=="Create ZIP")outputs.Add(Processing.Output(paths[0],"bundle",".zip",o=>Processing.Zip(paths,o,token)));
                else if(label=="Merge PDF or images")outputs.Add(Processing.Output(paths[0],"combined",".pdf",o=>Processing.Pdf(paths,o,label)));
                else foreach(var path in paths){
                    token.ThrowIfCancellationRequested();
                    if(Directory.Exists(path))throw new IOException("Choose Create ZIP for folders.");
                    if(label=="Extract ZIP")outputs.Add(Processing.Unzip(path));
                    else if(photo.Contains(label)){
                        var edit=label switch{"Square crop"=>"square","Rotate right"=>"rotate","Mirror"=>"mirror",_=>""};
                        outputs.Add(Processing.Output(path,"muzu",label is "JPEG copy" or "Fit JPEG to KB"?".jpg":".png",o=>Processing.Photo(path,o,width,limit,edit)));
                    }else if(pdf.Contains(label)){
                        if(!path.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase))throw new IOException("Select a PDF.");
                        outputs.Add(Processing.Output(path,"muzu",".pdf",o=>Processing.Pdf([path],o,label,secret,page)));
                    }else{
                        var recipe=media[label];
                        outputs.Add(Processing.Output(path,"muzu",recipe.ext,o=>Processing.Media(path,o,[..recipe.args,..trim],token)));
                    }
                }
            });
        }finally{progress.Close();}
        files=[];
        if(Confirm($"Saved {outputs.Count} beside the original.\n{outputs[0]}\n\nShow in Explorer?"))Reveal(outputs[0]);
    }
}
