using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Gravador77
{
    public static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [STAThread] public static void Main(string root)
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Recorder(root));
        }
    }
    sealed class Result
    {
        public int Code;
        public string Text;
        public bool Timeout;
    }
    sealed class Recorder : Form
    {
        [DllImport("user32.dll", SetLastError=true)]
        static extern bool RegisterHotKey(IntPtr h, int id, uint modifiers, uint vk);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
        const int Hotkey=0x0312;
        readonly string root;
        string ffmpeg, autoEncoder="libx264";
        readonly ComboBox monitor=new ComboBox(), quality=new ComboBox(), fps=new ComboBox(),
            audio=new ComboBox(), encoder=new ComboBox();
        readonly TextBox folder=new TextBox();
        readonly Button browse=new Button(), start=new Button(), stop=new Button();
        readonly CheckBox mp4=new CheckBox();
        readonly Label status=new Label(), clock=new Label();
        readonly Timer timer=new Timer();
        readonly object errLock=new object();
        readonly Queue<string> errors=new Queue<string>();
        Screen[] screens;
        Process recording;
        DateTime begin;
        string currentFile;
        bool busy,finalMp4,closeAfter,allowClose;
        bool hot6,hot7;
        Color bg=Color.FromArgb(12,24,43), panel=Color.FromArgb(22,39,64), blue=Color.FromArgb(31,116,218);
        public Recorder(string path)
        {
            root=path; Text="Gravador77"; ClientSize=new Size(565,460);
            FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false;
            StartPosition=FormStartPosition.CenterScreen; BackColor=bg; ForeColor=Color.White;
            Font=new Font("Segoe UI",10);
            ffmpeg=FindFfmpeg();
            var headline=new Label {Text="Gravador77",Font=new Font("Segoe UI",21,FontStyle.Bold),
                AutoSize=true, Location=new Point(20,17)};
            Controls.Add(headline);
            clock.SetBounds(350,22,190,32);clock.Text="00:00:00";clock.TextAlign=ContentAlignment.MiddleRight;
            clock.Font=new Font("Consolas",19,FontStyle.Bold);Controls.Add(clock);
            screens=Screen.AllScreens;
            foreach(Screen s in screens)monitor.Items.Add(s.DeviceName+" • "+s.Bounds.Width+" × "+s.Bounds.Height+(s.Primary?" (principal)":""));
            monitor.SelectedIndex=Math.Max(0,Array.FindIndex(screens,s=>s.Primary));
            quality.Items.AddRange(new object[]{"720p (leve)","1080p","Original"});quality.SelectedIndex=0;
            fps.Items.AddRange(new object[]{"15","30","60"});fps.SelectedIndex=1;
            encoder.Items.AddRange(new object[]{"Automático (GPU / CPU)","CPU H.264 rápido"});encoder.SelectedIndex=0;
            audio.Items.Add("Sem áudio");audio.SelectedIndex=0;
            int y=72;
            Field("Tela",monitor,y);y+=44;
            Field("Resolução",quality,y);y+=44;
            Field("FPS",fps,y);y+=44;
            Field("Codificador",encoder,y);y+=44;
            Field("Áudio",audio,y);y+=44;
            Label outLabel=new Label {Text="Pasta",AutoSize=true,Location=new Point(20,y+5)};
            Controls.Add(outLabel);
            folder.SetBounds(128,y,350,30);
            folder.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),"Gravacoes77");
            folder.BackColor=panel;folder.ForeColor=Color.White;Controls.Add(folder);
            browse.Text="...";browse.SetBounds(485,y,58,30);Style(browse,false);Controls.Add(browse);
            browse.Click+=(o,e)=>{using(var dlg=new FolderBrowserDialog()){if(Directory.Exists(folder.Text))dlg.SelectedPath=folder.Text;if(dlg.ShowDialog()==DialogResult.OK)folder.Text=dlg.SelectedPath;}};
            y+=38;mp4.Text="Gerar MP4 ao parar (cópia rápida, sem recodificar)";
            mp4.Checked=true;mp4.AutoSize=true;mp4.Location=new Point(128,y);Controls.Add(mp4);
            start.Text="F6  Gravar";stop.Text="F7  Parar";start.SetBounds(20,377,255,40);stop.SetBounds(288,377,255,40);
            Style(start,true);Style(stop,false);Controls.Add(start);Controls.Add(stop);
            start.Click+=(o,e)=>StartRecording();stop.Click+=(o,e)=>StopRecording(false);
            status.SetBounds(20,426,525,27);status.ForeColor=Color.LightSkyBlue;status.AutoEllipsis=true;
            Controls.Add(status);
            status.Text=ffmpeg==null?"FFmpeg não encontrado. Consulte o LEIA-ME.":"Pronto. F6 inicia, F7 encerra.";
            timer.Interval=350;timer.Tick+=(o,e)=>TickUI();timer.Start();
            Shown+=(o,e)=>Probe();
            RefreshUI();
        }
        void Style(Button b,bool primary)
        {
            b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=primary?blue:panel;
            b.ForeColor=Color.White;b.Font=new Font("Segoe UI",10,FontStyle.Bold);
        }
        void Field(string name,ComboBox box,int y)
        {
            Controls.Add(new Label {Text=name,AutoSize=true,Location=new Point(20,y+5)});
            box.DropDownStyle=ComboBoxStyle.DropDownList;box.SetBounds(128,y,415,31);
            box.BackColor=panel;box.ForeColor=Color.White;Controls.Add(box);
        }
        void RefreshUI()
        {
            bool free=recording==null&&!busy;
            start.Enabled=free&&ffmpeg!=null;stop.Enabled=recording!=null&&!busy;
            foreach(Control c in new Control[]{monitor,quality,fps,audio,encoder,folder,browse,mp4})c.Enabled=free;
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            hot6=RegisterHotKey(Handle,6,0x4000,0x75);hot7=RegisterHotKey(Handle,7,0x4000,0x76);
        }
        protected override void OnHandleDestroyed(EventArgs e)
        {
            if(hot6)UnregisterHotKey(Handle,6);if(hot7)UnregisterHotKey(Handle,7);
            base.OnHandleDestroyed(e);
        }
        protected override void WndProc(ref Message msg)
        {
            if(msg.Msg==Hotkey){if(msg.WParam.ToInt32()==6)StartRecording();else if(msg.WParam.ToInt32()==7)StopRecording(false);}
            base.WndProc(ref msg);
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if(!allowClose&&(recording!=null||busy))
            {
                e.Cancel=true;
                if(recording!=null&&!busy){closeAfter=true;StopRecording(false);}
                else status.Text="Aguarde a operação atual terminar.";
            }
            base.OnFormClosing(e);
        }
        string FindFfmpeg()
        {
            var paths=new List<string>{Path.Combine(root,"ffmpeg.exe"),Path.Combine(root,"bin","ffmpeg.exe"),
                Path.Combine(root,"ffmpeg","bin","ffmpeg.exe"),
                @"D:\ffmpeg\bin\ffmpeg.exe",@"C:\ffmpeg\bin\ffmpeg.exe"};
            foreach(var dir in (Environment.GetEnvironmentVariable("PATH")??"").Split(';'))
                if(!String.IsNullOrWhiteSpace(dir))try{paths.Add(Path.Combine(dir.Trim('"'),"ffmpeg.exe"));}catch{}
            return paths.FirstOrDefault(File.Exists);
        }
        // Argument quoting conforme as regras de argv do Windows, sem shell.
        static string Q(string s)
        {
            var b=new StringBuilder("\"");int slashes=0;
            foreach(char c in s)
            {
                if(c=='\\'){slashes++;continue;}
                if(c=='"'){b.Append('\\',slashes*2+1);b.Append('"');}
                else {b.Append('\\',slashes);b.Append(c);}
                slashes=0;
            }
            b.Append('\\',slashes*2);b.Append('"');return b.ToString();
        }
        static string Join(IEnumerable<string> args){return String.Join(" ",args.Select(Q));}
        ProcessStartInfo Info(IEnumerable<string> args)
        {
            return new ProcessStartInfo(ffmpeg,Join(args)){UseShellExecute=false,CreateNoWindow=true,
                RedirectStandardError=true,RedirectStandardInput=true,RedirectStandardOutput=false};
        }
        Result Run(IEnumerable<string> args,int timeout)
        {
            using(var p=new Process{StartInfo=Info(args)})
            {
                var b=new StringBuilder();p.ErrorDataReceived+=(o,e)=>{if(e.Data!=null)lock(b)b.AppendLine(e.Data);};
                p.Start();p.BeginErrorReadLine();
                bool ok=p.WaitForExit(timeout);if(!ok){try{p.Kill();}catch{}p.WaitForExit(3000);}
                if(ok)p.WaitForExit();
                lock(b)return new Result{Code=ok?p.ExitCode:-1,Text=b.ToString(),Timeout=!ok};
            }
        }
        async void Probe()
        {
            if(ffmpeg==null)return;
            if(!hot6||!hot7)status.Text="F6/F7 ocupada por outro aplicativo. Use os botões.";
            string[] devices=new string[0];string best="libx264";
            try
            {
                var result=await Task.Run(()=>Run(new[]{"-hide_banner","-list_devices","true","-f","dshow","-i","dummy"},5000));
                devices=Regex.Matches(result.Text,"\"([^\"\\r\\n]+)\"\\s*\\(audio\\)",RegexOptions.IgnoreCase)
                    .Cast<Match>().Select(m=>m.Groups[1].Value).Distinct().ToArray();
                if(devices.Length==0)
                {
                    var names=new List<string>();bool inAudio=false;
                    foreach(var line in result.Text.Split('\n')){
                        if(line.IndexOf("DirectShow audio devices",StringComparison.OrdinalIgnoreCase)>=0)inAudio=true;
                        if(line.IndexOf("DirectShow video devices",StringComparison.OrdinalIgnoreCase)>=0)inAudio=false;
                        if(inAudio&&!line.Contains("Alternative name")){
                            Match m=Regex.Match(line,"\"([^\"]+)\"");if(m.Success)names.Add(m.Groups[1].Value);
                        }
                    }
                    devices=names.Distinct().ToArray();
                }
                if(!IsDisposed){foreach(var d in devices)audio.Items.Add(d);}
                best=await Task.Run(()=>
                {
                    foreach(string name in new[]{"h264_nvenc","h264_qsv","h264_amf"})
                    {
                        try{
                            var rr=Run(new[]{"-hide_banner","-loglevel","error","-f","lavfi","-i","color=size=1280x720:rate=30",
                                "-frames:v","1","-c:v",name,"-b:v","3M","-f","null","-"},4500);
                            if(rr.Code==0)return name;
                        }catch{}
                    }
                    return "libx264";
                });
                autoEncoder=best;
                if(!IsDisposed&&recording==null&&!busy)status.Text=(hot6&&hot7?"Pronto":"Atalhos ocupados; use botões")+" • "+best;
            }
            catch{if(!IsDisposed&&recording==null&&!busy)status.Text="Pronto • CPU H.264";}
        }
        static string N(int n){return n.ToString(CultureInfo.InvariantCulture);}
        async void StartRecording()
        {
            if(recording!=null||busy||ffmpeg==null)return;
            busy=true;RefreshUI();
            string saveDir=folder.Text.Trim();
            string chosen=encoder.SelectedIndex==0?autoEncoder:"libx264";
            string mic=audio.SelectedIndex>0?audio.SelectedItem.ToString():null;
            Rectangle r=screens[monitor.SelectedIndex].Bounds;
            int w=r.Width&~1,h=r.Height&~1;
            int max=quality.SelectedIndex==0?720:quality.SelectedIndex==1?1080:h;
            int height=Math.Min(h,max)&~1,width=Math.Max(2,((int)Math.Round((double)w*height/h))&~1);
            int rate=int.Parse(fps.SelectedItem.ToString(),CultureInfo.InvariantCulture);
            finalMp4=mp4.Checked;
            status.Text="Iniciando...";clock.Text="00:00:00";
            try
            {
                Directory.CreateDirectory(saveDir);
                var drv=new DriveInfo(Path.GetPathRoot(Path.GetFullPath(saveDir)));
                if(drv.AvailableFreeSpace<250L*1024*1024)throw new IOException("Espaço insuficiente na pasta selecionada.");
                currentFile=Path.Combine(saveDir,"Video_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+"_"+Guid.NewGuid().ToString("N").Substring(0,5)+".mkv");
                var args=new List<string>{"-hide_banner","-loglevel","warning","-n","-thread_queue_size","16",
                    "-f","gdigrab","-framerate",N(rate),"-draw_mouse","1","-offset_x",N(r.Left),"-offset_y",N(r.Top),
                    "-video_size",N(w)+"x"+N(h),"-i","desktop"};
                if(mic!=null)args.AddRange(new[]{"-thread_queue_size","128","-f","dshow","-i","audio="+mic});
                args.AddRange(new[]{"-map","0:v:0","-vf","scale="+N(width)+":"+N(height)+":flags=fast_bilinear","-c:v",chosen});
                if(chosen=="libx264")args.AddRange(new[]{"-preset","ultrafast","-crf","25","-threads","2"});
                else args.AddRange(new[]{"-b:v",height>=1080?"5M":"3M"});
                args.AddRange(new[]{"-maxrate",height>=1080?"8M":"5M","-bufsize",height>=1080?"16M":"10M","-pix_fmt","yuv420p","-g",N(rate*2)});
                if(mic!=null)args.AddRange(new[]{"-map","1:a:0","-c:a","aac","-b:a","128k","-af","aresample=async=1:first_pts=0"});
                else args.Add("-an");
                args.AddRange(new[]{"-f","matroska",currentFile});
                lock(errLock)errors.Clear();
                if(Form.ActiveForm==this)WindowState=FormWindowState.Minimized;
                var proc=new Process{StartInfo=Info(args)};
                proc.ErrorDataReceived+=(o,e)=>{if(e.Data!=null)lock(errLock){errors.Enqueue(e.Data);while(errors.Count>35)errors.Dequeue();}};
                try{proc.Start();proc.BeginErrorReadLine();}catch{proc.Dispose();throw;}
                recording=proc;begin=DateTime.Now;
                await Task.Delay(600);
                if(recording.HasExited)
                    throw new InvalidOperationException("O FFmpeg não iniciou a captura. "+RecentError());
                status.Text="● Gravando • "+chosen+" • "+width+"×"+height+" @ "+rate+" FPS";
            }
            catch(Exception ex)
            {
                if(recording!=null){if(!recording.HasExited){try{recording.Kill();}catch{}}recording.Dispose();recording=null;}
                status.Text="Falha: "+ex.Message;
                WindowState=FormWindowState.Normal;
                MessageBox.Show(ex.Message,"Gravador77",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
            finally{busy=false;RefreshUI();}
        }
        string RecentError(){lock(errLock)return String.Join("\n",errors.ToArray());}
        void TickUI()
        {
            if(recording==null||busy)return;
            clock.Text=(DateTime.Now-begin).ToString(@"hh\:mm\:ss");
            if(recording.HasExited)StopRecording(true);
        }
        async void StopRecording(bool unexpected)
        {
            if(busy||recording==null)return;
            busy=true;RefreshUI();status.Text="Finalizando...";
            Process p=recording;string mkv=currentFile;bool clean=false;
            try{
                clean=await Task.Run(()=>
                {
                    if(!p.HasExited){
                        try{p.StandardInput.WriteLine("q");p.StandardInput.Flush();}catch{}
                        if(!p.WaitForExit(12000)){try{p.Kill();}catch{}p.WaitForExit(3000);return false;}
                    }
                    p.WaitForExit();return p.ExitCode==0&&!unexpected;
                });
            }
            catch{clean=false;}
            finally{p.Dispose();recording=null;}
            try{
                string output=mkv;
                if(clean&&finalMp4&&File.Exists(mkv)&&new FileInfo(mkv).Length>0)
                {
                    status.Text="Gerando MP4 sem recodificar...";
                    string dest=Path.ChangeExtension(mkv,".mp4");
                    var result=await Task.Run(()=>Run(new[]{"-hide_banner","-loglevel","error","-n","-i",mkv,"-map","0","-c","copy",dest},600000));
                    if(result.Code==0&&File.Exists(dest)&&new FileInfo(dest).Length>0)
                    {output=dest;try{File.Delete(mkv);}catch{}}
                    else status.Text="MP4 não concluído. MKV original preservado.";
                }
                if(File.Exists(output)&&new FileInfo(output).Length>0)
                    status.Text=(clean?"Salvo: ":"Interrompido; MKV preservado: ")+Path.GetFileName(output);
                else status.Text="Nenhum vídeo válido. "+RecentError();
                status.Tag=output;
            }catch(Exception ex){status.Text="MKV preservado; "+ex.Message;}
            finally{busy=false;RefreshUI();if(closeAfter){allowClose=true;Close();}}
        }
    }
}
