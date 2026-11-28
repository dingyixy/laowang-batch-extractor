using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.Threading.Tasks;

[assembly: System.Reflection.AssemblyTitle("老王批量改后缀解压缩工具")]
[assembly: System.Reflection.AssemblyProduct("老王批量改后缀解压缩工具")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

class Batch : Form {
    TextBox folder = new TextBox(), password = new TextBox(), log = new TextBox();
    ComboBox format = new ComboBox();
    Button browse = new Button(), start = new Button();
    ProgressBar current=new ProgressBar {Width=330}, overall=new ProgressBar {Width=330};
    Label currentText=new Label {Width=150}, overallText=new Label {Width=150};
    bool running;
    FlowLayoutPanel rows = new FlowLayoutPanel();
    void Row(string label, Control field, Control extra) {
        var line = new FlowLayoutPanel {Width=600, Height=38};
        line.Controls.Add(new Label {Text=label,Width=90,TextAlign=System.Drawing.ContentAlignment.MiddleLeft,Height=26});
        line.Controls.Add(field);
        if(extra!=null) line.Controls.Add(extra);
        rows.Controls.Add(line);
    }
    Batch() {
        Text="老王批量改后缀解压缩工具"; ClientSize=new System.Drawing.Size(640,650);
        rows.AutoScroll=true; rows.Dock=DockStyle.Fill; rows.Padding=new Padding(14); rows.FlowDirection=FlowDirection.TopDown; rows.WrapContents=false; Controls.Add(rows);
        folder.Width=365; browse.Text="浏览…"; Row("文件夹",folder,browse);
        browse.Click+=delegate { try { string selected=PickFolder(Handle); if(selected!=null) folder.Text=selected; } catch(Exception e){MessageBox.Show(e.Message);} };
        format.DropDownStyle=ComboBoxStyle.DropDownList; format.Items.AddRange(new object[]{"rar","7z","zip"}); format.SelectedIndex=0; Row("统一后缀",format,null);
        var keys=new List<string>();
        var list=new ListBox { Width=230, Height=62, HorizontalScrollbar=true };
        var add=new Button {Text="添加密码"};
        var remove=new Button {Text="移除所选"};
        password.Width=230;
        Row("输入密码",password,add);
        var keyRow=new FlowLayoutPanel {Width=600,Height=70};
        keyRow.Controls.Add(new Label {Text="尝试顺序",Width=90});
        keyRow.Controls.Add(list);keyRow.Controls.Add(remove);rows.Controls.Add(keyRow);
        Action append=delegate {
            if(password.Text.Length==0)return;
            if(!keys.Contains(password.Text)){
                keys.Add(password.Text);list.Items.Add(password.Text);list.SelectedIndex=keys.Count-1;
            }
            password.Clear();password.Focus();
        };
        add.Click+=delegate {append();};
        password.KeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;append();}
        };
        remove.Click+=delegate {
            int index=list.SelectedIndex;if(index<0)return;
            keys.RemoveAt(index);list.Items.RemoveAt(index);
            if(keys.Count>0)list.SelectedIndex=Math.Min(index,keys.Count-1);
        };
        start.Text="开始处理"; rows.Controls.Add(start);
        Row("当前文件",current,currentText); Row("总体进度",overall,overallText);
        rows.Controls.Add(new Label {Text="解压消息",AutoSize=true});
        log.Multiline=true; log.ReadOnly=true; log.ScrollBars=ScrollBars.Vertical; log.Width=595; log.Height=212; rows.Controls.Add(log);
        start.Click+=async delegate {
            string path=folder.Text.Trim(), ext=(string)format.SelectedItem;
            append();
            string[] candidates=keys.Count==0?new[]{""}:keys.ToArray();
            if(!Directory.Exists(path)){MessageBox.Show("请选择有效的文件夹。");return;}
            running=true; add.Enabled=remove.Enabled=list.Enabled=start.Enabled=browse.Enabled=folder.Enabled=password.Enabled=format.Enabled=false; log.Clear(); UpdateBars(0,0,0); Report("开始扫描文件夹");
            try { await Task.Run(()=>Run(Path.GetFullPath(path),ext,candidates,Report,UpdateBars)); }
            catch(Exception e){Report("处理失败："+e.Message);}
            finally {running=false; add.Enabled=remove.Enabled=list.Enabled=start.Enabled=browse.Enabled=folder.Enabled=password.Enabled=format.Enabled=true;}
        };
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(running){e.Cancel=true;MessageBox.Show("正在解压，请等待本批次结束。");}};
    }
    void Report(string s){if(InvokeRequired){Invoke(new Action<string>(Report),s);return;} log.AppendText(DateTime.Now.ToString("HH:mm:ss")+"　"+s+Environment.NewLine); log.SelectionStart=log.TextLength; log.ScrollToCaret();}
    void UpdateBars(int percent,int done,int total){
        if(InvokeRequired){Invoke(new Action<int,int,int>(UpdateBars),percent,done,total);return;}
        current.Value=Math.Max(0,percent); currentText.Text=percent<0?"失败":percent+"%";
        overall.Value=total==0?0:(int)(100L*done/total);
        overallText.Text=done+" / "+total+"（"+overall.Value+"%）";
    }
    // Quote one Windows argument, including embedded quotes and trailing backslashes.
    static string Q(string s){
        var b=new StringBuilder(); b.Append('"'); int n=0;
        foreach(char c in s){if(c=='\\'){n++;continue;} b.Append('\\',c=='"'?2*n+1:n);b.Append(c);n=0;}
        return b.Append('\\',2*n).Append('"').ToString();
    }
    [ComImport,Guid("42f85136-db7e-439c-85f1-e4075d135fc8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog {
        [PreserveSig] int Show(IntPtr owner);
        void SetFileTypes(); void SetFileTypeIndex(); void GetFileTypeIndex(); void Advise(); void Unadvise();
        void SetOptions(uint value); void GetOptions(out uint value);
        void SetDefaultFolder(); void SetFolder(); void GetFolder(); void GetCurrentSelection(); void SetFileName(); void GetFileName();
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel(); void SetFileNameLabel(); void GetResult(out IShellItem item);
    }
    [ComImport,Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem {
        void BindToHandler(); void GetParent(); void GetDisplayName(uint kind,out IntPtr name);
    }
    static string PickFolder(IntPtr owner){
        var d=(IFileDialog)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("dc1c5a9c-e88a-4dde-a5a1-60f82a20aef7")));
        try {
            uint flags; d.GetOptions(out flags); d.SetOptions(flags|0x20|0x40|0x800);
            d.SetTitle("选择要批量解压的文件夹"); int hr=d.Show(owner);
            if(hr==unchecked((int)0x800704c7)) return null; Marshal.ThrowExceptionForHR(hr);
            IShellItem item; d.GetResult(out item);
            try { IntPtr p; item.GetDisplayName(0x80058000,out p);
                try{return Marshal.PtrToStringUni(p);}finally{Marshal.FreeCoTaskMem(p);}
            }finally{Marshal.ReleaseComObject(item);}
        }finally{Marshal.ReleaseComObject(d);}
    }
    static string Available(string path){
        string candidate=path;
        for(int i=2;Directory.Exists(candidate)||File.Exists(candidate);i++)
            candidate=path+" ("+i+")";
        return candidate;
    }
    static IEnumerable<string> Contents(string dir){
        foreach(string p in Directory.EnumerateFileSystemEntries(dir)){
            var flags=File.GetAttributes(p);
            if((flags&FileAttributes.ReparsePoint)!=0)continue;
            if((flags&FileAttributes.Directory)==0)yield return p;
            else foreach(string f in Contents(p))yield return f;
        }
    }
    static bool IsArchive(string file){
        byte[] b=new byte[8];
        using(var stream=File.OpenRead(file)){if(stream.Read(b,0,8)<4)return false;}
        string sig=BitConverter.ToString(b);
        return sig.StartsWith("52-61-72-21-1A-07")||sig.StartsWith("37-7A-BC-AF-27-1C")
            ||sig.StartsWith("50-4B-03-04")||sig.StartsWith("50-4B-05-06")||sig.StartsWith("50-4B-07-08");
    }
    static string Execute(string exe,string args,string cache,Action<int> percent=null,int entries=0){
        var info=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=cache,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
        if(args.StartsWith("x -sccUTF-8 ")){info.StandardErrorEncoding=Encoding.UTF8;info.StandardOutputEncoding=Encoding.UTF8;}
        info.EnvironmentVariables["TEMP"]=cache;info.EnvironmentVariables["TMP"]=cache;
        using(var p=Process.Start(info)){
            p.StandardInput.Close();
            var errors=new StringBuilder();
            var readErrors=Task.Run(()=>{
                int started=0; string line;
                while((line=p.StandardError.ReadLine())!=null){
                    if(entries>0 && line.StartsWith("x ")){
                        percent((int)Math.Min(99,100L*started++/entries));
                    }else if(errors.Length<8192) errors.AppendLine(line);
                }
            });
            string output="";
            if(percent==null||entries>0)output=p.StandardOutput.ReadToEnd();
            else {
                int value=0,digits=0,c;
                while((c=p.StandardOutput.Read())!=-1){
                    if(c>='0'&&c<='9'){value=(value*10+c-'0')%1000;digits++;}
                    else {
                        if(c=='%'&&digits>0&&digits<=3&&value<=100)percent(Math.Min(99,value));
                        value=digits=0;
                    }
                }
            }
            p.WaitForExit(); readErrors.GetAwaiter().GetResult();
            if(p.ExitCode!=0)throw new IOException(errors.Length>0?errors.ToString().Trim():"解压程序返回 "+p.ExitCode);
            return output;
        }
    }
    static void Extract(string seven,string tar,string archive,string dest,string cache,string key,Action<int> percent){
        if(seven!=null){
            Execute(seven,"x -sccUTF-8 -y -aou -bsp1 -bso0 "+(key.Length==0?"":Q("-p"+key))+" "+Q("-o"+dest)+" -- "+Q(archive),cache,percent);
        }else{
            string pass="--passphrase "+Q(key);
            var names=Execute(tar,pass+" -tf "+Q(archive),cache).Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
            if(names.Where(n=>!n.EndsWith("/")).GroupBy(n=>n,StringComparer.OrdinalIgnoreCase).Any(g=>g.Count()>1))
                throw new IOException("包内有重名条目，请安装 7-Zip 后重试以自动改名。");
            Execute(tar,pass+" -kxvf "+Q(archive)+" -C "+Q(dest),cache,percent,Math.Max(1,names.Length));
        }
    }
    static readonly HashSet<string> MediaExtensions=new HashSet<string>(
        (".mp4 .mkv .avi .mov .wmv .flv .webm .m4v .mpg .mpeg .mpe .vob .ts .mts .m2ts .m2v .m2t .rm .rmvb .asf .3gp .3g2 .ogv .f4v .mxf .divx .h264 .h265 .hevc .y4m .wtv "+
         ".srt .ass .ssa .vtt .sub .idx .sup .smi .sami .sbv .ttml .dfxp .scc .stl .lrc .usf .mpl2").Split(' '),StringComparer.OrdinalIgnoreCase);
    static string CollectMedia(string file,string target){
        string stem=Path.GetFileNameWithoutExtension(file),ext=Path.GetExtension(file);
        for(int n=1;;n++){
            string name=stem+(n==1?"":" ("+n+")")+ext;
            string dest=Path.Combine(target,name);
            if(File.Exists(dest)||Directory.Exists(dest))continue;
            try{File.Move(file,dest);return name;}
            catch(IOException){if(!File.Exists(dest)&&!Directory.Exists(dest))throw;}
        }
    }
    public static void Run(string path,string ext,string[] candidates,Action<string> report,Action<int,int,int> bars){
        string[] files=Directory.GetFiles(path);
        if(files.Length==0){report("文件夹内没有文件。");return;}
        string pf=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string seven=new[]{Path.Combine(pf,@"7-Zip\7z.exe"),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"7-Zip\7z.exe"),Path.Combine(pf,@"NVIDIA Corporation\NVIDIA app\7z.exe")}.FirstOrDefault(File.Exists);
        string tar=Path.Combine(Environment.SystemDirectory,"tar.exe");
        if(seven==null&&!File.Exists(tar))throw new IOException("请先安装 7-Zip。");
        string root=Available(Path.Combine(path,"解压结果_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+"_"+Guid.NewGuid().ToString("N").Substring(0,8)));
        string cache=Path.Combine(root,"缓存");Directory.CreateDirectory(cache);report("结果目录："+root);
        string target=Path.Combine(path,"成功解压");
        Directory.CreateDirectory(target);report("视频和字幕目录："+target);
        var errors=new List<string>();
        Action<string> recordError=message=>{errors.Add(message);report(message);};
        int collected=0,collectionFailures=0;
        var queue=new Queue<Tuple<string,string,string>>();
        int ok=0,failed=0,i=0,total=files.Length;
        bars(0,0,total);
        foreach(string file in files){
            string name=Path.GetFileName(file);
            try {
                string archive=Path.Combine(cache,(++i).ToString("D4")+"."+ext);
                report("准备缓存　"+name); File.Copy(file,archive);
                queue.Enqueue(Tuple.Create(archive,Path.Combine(root,Path.GetFileNameWithoutExtension(name)+"_解压"),name));
            } catch(Exception e){failed++;bars(-1,failed,total);recordError("未成功解压　"+name+"　"+e.Message);}
        }
        while(queue.Count>0){
            var job=queue.Dequeue();
            bool success=false;
            try {
                string dest=Available(job.Item2);
                for(int attempt=0;attempt<candidates.Length;attempt++){
                    string stage=Path.Combine(cache,Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(stage);
                    try {
                        report("正在解压　"+job.Item3+"（尝试 "+(attempt+1)+"/"+candidates.Length+"）");
                        bars(0,ok+failed,total);
                        int last=0,logged=0;
                        Extract(seven,tar,job.Item1,stage,cache,candidates[attempt],value=>{
                            if(value<=last)return;
                            last=value; bars(value,ok+failed,total);
                            if(value-logged>=10){logged=value;report(job.Item3+"　"+value+"%");}
                        });
                    }catch(IOException){
                        try {Directory.Delete(stage,true);}catch(IOException){}catch(UnauthorizedAccessException){}
                        if(attempt+1==candidates.Length)throw;
                        report(job.Item3+"　尝试未成功，改用密码 "+(attempt+2));
                        continue;
                    }
                    Directory.Move(stage,dest);
                    break;
                }
                foreach(string child in Contents(dest)){
                    if(!IsArchive(child)){
                        if(MediaExtensions.Contains(Path.GetExtension(child))){
                            try{
                                string saved=CollectMedia(child,target);
                                collected++;report("已归集　"+saved);
                            }catch(Exception e){
                                collectionFailures++;
                                recordError("归集失败　"+child+"　"+e.Message);
                            }
                        }
                        continue;
                    }
                    total++;bars(99,ok+failed,total);
                    report("发现内层压缩包　"+child.Substring(root.Length+1));queue.Enqueue(Tuple.Create(child,Path.Combine(Path.GetDirectoryName(child),Path.GetFileNameWithoutExtension(child)+"_解压"),child.Substring(root.Length+1)));
                }
                ok++;success=true;report("成功　"+job.Item3);
            }catch(Exception e){failed++;recordError("未成功解压　"+job.Item3+"　"+e.Message);}
            bars(success?100:-1,ok+failed,total);
        }
        if(errors.Count>0){
            report("本次失败明细");
            foreach(string message in errors)report(message);
        }
        report("完成。解压成功 "+ok+" 个，失败 "+failed+" 个。已归集 "+collected+" 个视频或字幕，归集失败 "+collectionFailures+" 个。目录："+target);
    }
    [STAThread] static void Main(){Application.EnableVisualStyles();Application.Run(new Batch());}
}








