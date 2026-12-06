
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

sealed partial class Toolbox : Form {
    readonly string root, home, py, ps;
    readonly List<Button> buttons = new List<Button>();
    readonly TextBox log = new TextBox();
    readonly Label status = new Label();
    readonly Panel actions = new Panel();
    bool busy;
    static readonly string[] Required = {
        @"python\python.exe","start.ps1","migration.py","update_portable.py",
        @"RadioSub\install_subtitles.py","nvidia-shader-heap.ps1"
    };
    Toolbox(string dir) {
        root=dir; home=Path.Combine(root,"LARP");
        py=Path.Combine(home,@"python\python.exe");
        ps=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),@"WindowsPowerShell\v1.0\powershell.exe");

        Text="LARP · 便携工具箱"; Font=new Font("Microsoft YaHei UI",10);
        StartPosition=FormStartPosition.CenterScreen; MinimumSize=new Size(780,735);
        Size=new Size(940,768); AutoScaleMode=AutoScaleMode.Font;
        BackColor=Bg; ForeColor=Ink; Icon=SystemIcons.Application;
        var top=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(24,17,24,15),ColumnCount=1,RowCount=6};
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        foreach(int h in new[]{92,45,0,24,125,23})
            top.RowStyles.Add(h==0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,h));
        Controls.Add(top);
        var hero=new TableLayoutPanel{Dock=DockStyle.Fill,Margin=new Padding(0,0,0,4),ColumnCount=2,RowCount=3};
        hero.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        hero.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,168));
        foreach(int h in new[]{21,43,24})hero.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        var eyebrow=Caption("LARP  /  WINDOWS",Accent,9,FontStyle.Bold);
        var head=Caption("便携工具箱",Ink,25,FontStyle.Bold);
        var sub=Caption("从启动游戏到迁移存档，一个窗口就够了。",Muted,10);
        hero.Controls.Add(eyebrow,0,0); hero.Controls.Add(head,0,1); hero.Controls.Add(sub,0,2);
        var badge=Caption(" NVIDIA  ·  便携版 ",Accent,10,FontStyle.Bold);
        badge.BackColor=Color.FromArgb(32,49,52); badge.TextAlign=ContentAlignment.MiddleCenter;
        badge.Margin=new Padding(15,5,0,5); hero.Controls.Add(badge,1,1);
        top.Controls.Add(hero,0,0);
        status.AutoEllipsis=true; status.Dock=DockStyle.Fill; status.TextAlign=ContentAlignment.MiddleLeft;
        status.Padding=new Padding(12,0,6,0); status.Margin=new Padding(0,3,0,5);
        status.BackColor=Surface; status.ForeColor=Muted;
        top.Controls.Add(status,0,1);
        actions.Dock=DockStyle.Fill; actions.AutoScroll=true; actions.Margin=new Padding(0); top.Controls.Add(actions,0,2);
        var grid=new TableLayoutPanel{Dock=DockStyle.Top,ColumnCount=3,RowCount=8,AutoSize=true,
            Margin=new Padding(0),GrowStyle=TableLayoutPanelGrowStyle.FixedSize};
        for(int i=0;i<3;i++)grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/3));
        foreach(int h in new[]{28,61,28,61,28,61,61,61})grid.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        actions.Controls.Add(grid);
        Section(grid,0,"01    启动游戏");
        Section(grid,2,"02    控制与画面");
        Section(grid,4,"03    文件与维护");
        Add(grid,0,"启动 Series S\n推荐：6–12 GB 显存",()=>Launch(false));
        Add(grid,1,"启动 Series X\n推荐：16 GB 或以上",()=>Launch(true));
        Add(grid,2,"设置游戏目录\n选择游戏本体文件夹",Configure);
        Add(grid,3,"键鼠 / 手柄\nGTA5 / 自定义预设",InputMode);
        Add(grid,4,"帧生成预设\nDLSS / FSR / MVFG",FrameMode);
        Add(grid,5,"NVIDIA 着色器堆\n查看或修改驱动配置",()=>DriverMenu());
        Add(grid,6,"导出迁移包\n存档、设置与缓存",Export);
        Add(grid,7,"导入存档\n选择或拖入 ZIP",()=>Choose("导入存档","ZIP 文件|*.zip",Import),Import);
        Add(grid,8,"更新 LARP\n选择或拖入 EXE",()=>Choose("选择已解压的 LARP EXE","LARP EXE|*.exe",Update),Update);
        Add(grid,9,"安装字幕包\n选择或拖入原始 ZIP",()=>Choose("选择字幕包原始 ZIP","ZIP 文件|*.zip",Subtitles),Subtitles);
        Add(grid,10,"使用说明 / 字幕下载\n在工具箱内查看",ShowGuide);
        Add(grid,11,"补运行库 DLL\n选择或拖入原版 larp2.zip",()=>Choose("选择原版 larp2.zip","ZIP 文件|*.zip",RuntimeZip),RuntimeZip);
        Add(grid,12,"安装豪华版补丁\n一键安装 DLC 补丁",InstallDlc);
        top.Controls.Add(Caption("操作记录",Ink,10,FontStyle.Bold),0,3);
        log.Dock=DockStyle.Fill; log.Multiline=true; log.ReadOnly=true; log.ScrollBars=ScrollBars.Vertical;
        log.Font=new Font("Microsoft YaHei UI",9); log.BackColor=Color.FromArgb(17,24,30);
        log.ForeColor=Ink; log.BorderStyle=BorderStyle.FixedSingle; log.Margin=new Padding(0,1,0,3);
        top.Controls.Add(log,0,4);
        var footer=Caption("离线工具箱   ·   不自动更新   ·   导入前会备份旧档",Muted,9);
        top.Controls.Add(footer,0,5);
        FormClosing+=(s,e)=>{if(busy){e.Cancel=true; Say("有任务尚未完成，请等任务结束。");}};
        RefreshStatus(); Say("准备就绪。请选择上方功能。");
    }
    static readonly Color Bg=Color.FromArgb(13,19,24), Surface=Color.FromArgb(26,37,47),
        Ink=Color.FromArgb(238,246,249), Muted=Color.FromArgb(165,189,200), Accent=Color.FromArgb(110,226,201);
    static Label Caption(string value,Color color,float size,FontStyle style=FontStyle.Regular){
        return new Label{Text=value,Font=new Font("Microsoft YaHei UI",size,style),ForeColor=color,
            Dock=DockStyle.Fill,Margin=new Padding(0),TextAlign=ContentAlignment.MiddleLeft};
    }
    static void Section(TableLayoutPanel grid,int row,string value){
        var section=Caption(value,Accent,10,FontStyle.Bold);
        section.Margin=new Padding(2,3,0,0);
        grid.Controls.Add(section,0,row); grid.SetColumnSpan(section,3);
    }

    static string Quote(string a) {
        var b=new StringBuilder("\""); int slashes=0;
        foreach(char c in a) {
            if(c=='\\'){slashes++;continue;}
            if(c=='"') b.Append('\\',slashes*2+1);
            else b.Append('\\',slashes);
            slashes=0;b.Append(c);
        }
        b.Append('\\',slashes*2); return b.Append('"').ToString();
    }
    static string Args(string[] values){return String.Join(" ",Array.ConvertAll(values,Quote));}
    string FileIn(string name){return Path.Combine(home,name);}
    string GameDir() {var p=FileIn("game-dir.txt");return File.Exists(p)?File.ReadAllText(p).Trim():"";}
    bool GameReady(){var d=GameDir();return d.Length>0&&File.Exists(Path.Combine(d,"game_scarlett_master.exe"));}
    void RefreshStatus(){
        string current=GameReady()?GameDir():"未设置或路径无效";
        status.Text="游戏目录  /  "+current+"      |      输入  /  "+InputLabel();
    }
    string ReadProfile(string fn){var p=FileIn(fn);return File.Exists(p)?File.ReadAllText(p).Trim():"";}
    void Add(TableLayoutPanel panel,int n,string title,Action click,Action<string> drop=null,TableLayoutPanel footer=null){
        bool primary=n==0;
        var b=new Button{Text=title,Dock=DockStyle.Fill,Margin=new Padding(2,4,7,5),
            Cursor=Cursors.Hand,UseVisualStyleBackColor=false,FlatStyle=FlatStyle.Flat,
            BackColor=primary?Accent:Surface,ForeColor=primary?Color.FromArgb(14,39,37):Ink,
            TextAlign=ContentAlignment.MiddleLeft,
            Padding=new Padding(11,0,0,0),
            Font=new Font("Microsoft YaHei UI",10,primary?FontStyle.Bold:FontStyle.Regular)};
        b.FlatAppearance.BorderColor=primary?Accent:Color.FromArgb(56,76,88);
        b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(146,243,219):Color.FromArgb(37,57,68);
        b.FlatAppearance.MouseDownBackColor=primary?Color.FromArgb(94,204,179):Color.FromArgb(42,67,79);
        b.Click+=(s,e)=>Guard(click);
        if(drop!=null) {
            b.AllowDrop=true;
            b.DragEnter+=(s,e)=>{if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
            b.DragDrop+=(s,e)=>Guard(()=>{
                var files=e.Data.GetData(DataFormats.FileDrop) as string[];
                if(files==null||files.Length!=1)throw new ArgumentException("一次只能拖入一个文件。");
                drop(files[0]);
            });
        }
        int row=n<3?1:n<6?3:n<9?5:n<12?6:7;
        panel.Controls.Add(b,n%3,row); buttons.Add(b);
    }
    void Say(string s){if(!IsDisposed)log.AppendText(s+Environment.NewLine);}
    void Post(string s){if(IsHandleCreated&&!IsDisposed)BeginInvoke((Action)(()=>Say(s)));}
    void Guard(Action a){
        if(busy)return;
        try{a();}catch(Exception ex){Say("未完成："+ex.Message);}
    }
    bool Confirm(string s){return MessageBox.Show(this,s,Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
    void Configure(){
        using(var d=new FolderBrowserDialog{Description="选择含 game_scarlett_master.exe 的游戏文件夹",ShowNewFolderButton=false}) {
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            var p=Path.GetFullPath(d.SelectedPath);
            if(!File.Exists(Path.Combine(p,"game_scarlett_master.exe")))throw new IOException("所选目录没有 game_scarlett_master.exe。");
            ReplaceText("game-dir.txt",p,new UTF8Encoding(true)); RefreshStatus(); Say("已保存游戏目录。");
        }
    }
    void ReplaceText(string name,string value,Encoding enc){
        var p=FileIn(name);var t=p+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllText(t,value+Environment.NewLine,enc);
            if(File.Exists(p))File.Replace(t,p,null);else File.Move(t,p);
        }finally {if(File.Exists(t))File.Delete(t);}
    }
    void PickMode(string title,string file,string[] names,string[] keys){
        using(var d=new Form{Text=title,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(430,130),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,Font=Font,BackColor=Bg,ForeColor=Ink}){
            var c=new ComboBox{Left=16,Top=18,Width=396,DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Surface,ForeColor=Ink,FlatStyle=FlatStyle.Flat};
            c.Items.AddRange(names);c.SelectedIndex=Math.Max(0,Array.IndexOf(keys,ReadProfile(file)));
            var ok=new Button{Text="保存",DialogResult=DialogResult.OK,Left=234,Top=70,Width=86};
            var cancel=new Button{Text="取消",DialogResult=DialogResult.Cancel,Left=326,Top=70,Width=86};
            d.Controls.AddRange(new Control[]{c,ok,cancel});d.AcceptButton=ok;d.CancelButton=cancel;
            if(d.ShowDialog(this)==DialogResult.OK) {
                ReplaceText(file,keys[c.SelectedIndex],Encoding.ASCII);
                RefreshStatus();Say("已保存："+c.SelectedItem+"。下次启动生效。");
            }
        }
    }
    void FrameMode(){PickMode("帧生成预设","framegen-profile.txt",new[]{"使用 F10 设置","DLSS 2 倍","FSR 2 倍","MVFG 3 倍（FSR 超分）","关闭帧生成"},new[]{"default","dlss2","fsr2","mvfg3","off"});}

    void ShowGuide(){
        var file=Path.Combine(root,"使用说明.txt");
        if(!File.Exists(file))throw new FileNotFoundException("缺少使用说明.txt，请完整解压便携包。");
        var body=File.ReadAllText(file,Encoding.UTF8);
        using(var dialog=new Form{Text="使用说明 / 字幕下载",ClientSize=new Size(752,600),MinimumSize=new Size(650,450),
            StartPosition=FormStartPosition.CenterParent,BackColor=Bg,ForeColor=Ink,Font=Font}){
            var pane=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(16)};
            pane.RowStyles.Add(new RowStyle(SizeType.Absolute,40));pane.RowStyles.Add(new RowStyle(SizeType.Percent,100));pane.RowStyles.Add(new RowStyle(SizeType.Absolute,49));
            pane.Controls.Add(Caption("使用说明   /   字幕下载",Accent,14,FontStyle.Bold),0,0);
            var content=new RichTextBox{Dock=DockStyle.Fill,Text=body,ReadOnly=true,DetectUrls=false,BackColor=Surface,ForeColor=Ink,
                Font=new Font("Microsoft YaHei UI",10),BorderStyle=BorderStyle.None,WordWrap=true,ScrollBars=RichTextBoxScrollBars.Vertical};
            pane.Controls.Add(content,0,1);
            var bar=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Padding=new Padding(0,5,0,0)};
            var first=DialogButton("回到开头");var captions=DialogButton("跳到字幕章节");var copy=DialogButton("复制链接和提取码");var done=DialogButton("关闭");
            first.Click+=(s,e)=>{content.Focus();content.Select(0,0);content.ScrollToCaret();};
            captions.Click+=(s,e)=>{
                int at=content.Text.IndexOf("字幕下载与安装",StringComparison.Ordinal);
                if(at>=0){content.Focus();content.Select(at,0);content.ScrollToCaret();}
            };
            var url=System.Text.RegularExpressions.Regex.Match(body,@"https://pan\.quark\.cn/[^\s]+");
            var pwd=System.Text.RegularExpressions.Regex.Match(body,@"提取码：([a-zA-Z0-9]+)");
            copy.Enabled=url.Success&&pwd.Success;
            copy.Click+=(s,e)=>{
                try{Clipboard.SetText(url.Value+"\r\n提取码："+pwd.Groups[1].Value);copy.Text="已复制";}
                catch(System.Runtime.InteropServices.ExternalException){copy.Text="剪贴板暂不可用";}
            };
            done.DialogResult=DialogResult.OK;bar.Controls.AddRange(new Control[]{first,captions,copy,done});
            pane.Controls.Add(bar,0,2); dialog.Controls.Add(pane);dialog.CancelButton=done;
            dialog.ShowDialog(this);
        }
    }

    void Launch(bool x){
        if(!GameReady()){Configure();if(!GameReady())return;}
        var a=new List<string>{"-NoProfile","-ExecutionPolicy","Bypass","-File",FileIn("start.ps1")};
        if(x)a.Add("-SeriesX");
        Run(x?"启动 Series X":"启动 Series S",ps,a.ToArray(),null);
    }
    void DriverMenu(){
        if(!Confirm("打开 NVIDIA 驱动设置窗口？这里只打开菜单；写入前仍会要求确认，可能需要管理员权限。"))return;
        Process.Start(new ProcessStartInfo(ps,Args(new[]{"-NoProfile","-NoExit","-ExecutionPolicy","Bypass","-File",FileIn("nvidia-shader-heap.ps1")})){UseShellExecute=true,WorkingDirectory=home});
        Say("已打开 NVIDIA 着色器堆菜单。");
    }
    static string SelectFile(string path,string extension){
        var p=Path.GetFullPath(path);
        if(!File.Exists(p)||!String.Equals(Path.GetExtension(p),extension,StringComparison.OrdinalIgnoreCase))throw new IOException("请选择有效的 "+extension+" 文件。");
        return p;
    }
    void Choose(string title,string types,Action<string> action){
        using(var d=new OpenFileDialog{Title=title,Filter=types,CheckFileExists=true,Multiselect=false}){
            if(d.ShowDialog(this)==DialogResult.OK)action(d.FileName);
        }
    }
    void Export(){
        using(var d=new SaveFileDialog{Filter="ZIP 文件|*.zip",AddExtension=true,DefaultExt="zip",FileName="LARP-迁移-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".zip",OverwritePrompt=true}){
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            if(File.Exists(d.FileName))throw new IOException("为保留原备份，请换一个文件名。");
            RunPy("导出存档 / 设置 / 缓存","migration.py",null,"export",d.FileName);
        }
    }
    void Import(string p){
        p=SelectFile(p,".zip");
        if(Confirm("导入会替换目标包内有匹配项的整组数据，原数据会先备份。请确认已退出游戏和预热。继续？"))
            RunPy("导入存档","migration.py","YES","import",p);
    }
    void Update(string p){
        p=SelectFile(p,".exe");
        if(Confirm("只换 LARP EXE，不换着色器或运行库。只选可信、与本底包匹配的版本。游戏已退出并继续？"))
            RunPy("更新 LARP EXE","update_portable.py",p);
    }
    void InstallDlc(){
        if(Process.GetProcessesByName("larp").Length>0)throw new IOException("请先关闭 LARP 和游戏，再安装补丁。");
        var target=FileIn(@"bin\larp.exe");
        if(!File.Exists(target))throw new FileNotFoundException("未找到 LARP 运行程序。");
        if(!File.Exists(FileIn("patch_larp.py")))throw new FileNotFoundException("未找到豪华版补丁脚本。");
        RunPy("安装豪华版补丁","patch_larp.py",null,target);
    }
    void Subtitles(string p){RunPy("安装字幕","RadioSub\\install_subtitles.py",null,SelectFile(p,".zip"));}
    void RuntimeZip(string p){
        p=SelectFile(p,".zip");
        if(Confirm("只接受预期的原版 larp2.zip，修复会更换包内运行库。继续？"))
            RunPy("修复运行库","migration.py",null,"runtime",p);
    }
    void RunPy(string label,string script,string input,params string[] values){
        var a=new List<string>{"-B","-X","utf8",FileIn(script)};a.AddRange(values);Run(label,py,a.ToArray(),input);
    }
    async void Run(string label,string exe,string[] values,string input){
        busy=true; foreach(var b in buttons)b.Enabled=false;
        Say("开始："+label);
        try{
            var info=new ProcessStartInfo(exe,Args(values)){WorkingDirectory=home,UseShellExecute=false,
                CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
                StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
            info.EnvironmentVariables["PYTHONIOENCODING"]="utf-8";
            int result=await Task.Run(()=>{
                using(var p=new Process{StartInfo=info}){
                    p.OutputDataReceived+=(s,e)=>{if(e.Data!=null)Post(e.Data);};
                    p.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)Post(e.Data);};
                    p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();
                    using(var stdin=new StreamWriter(p.StandardInput.BaseStream,new UTF8Encoding(false))){
                        if(input!=null)stdin.WriteLine(input);
                    }
                    p.WaitForExit();return p.ExitCode;
                }
            });
            Say(result==0?"已完成："+label:"未完成："+label+"（退出码 "+result+"）");
        }catch(Exception ex){Say("未完成："+ex.Message);}
        finally{busy=false;foreach(var b in buttons)b.Enabled=true;RefreshStatus();}
    }
    [STAThread] static int Main(string[] args){
        string root=AppDomain.CurrentDomain.BaseDirectory;
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        foreach(var f in Required){
            if(!File.Exists(Path.Combine(root,"LARP",f))){
                if(args.Length==1&&args[0]=="--check")return 2;
                MessageBox.Show("请把此 EXE 放在完整便携包根目录，与 LARP 文件夹并排。\n缺少："+f,"LARP 便携工具箱");return 2;
            }
        }
        using(var app=new Toolbox(root)){
            if(args.Length==1&&args[0]=="--check"){
                if(!CustomCheck()||app.buttons.Count!=13||!app.buttons[10].Text.StartsWith("使用说明 / 字幕下载")||!app.buttons[12].Text.StartsWith("安装豪华版补丁")||Quote(@"C:\a b\")!="\"C:\\a b\\\\\""||Quote("&%路径")!="\"&%路径\"")return 3;
                return 0;
            }
                        Application.Run(app);
        }
        return 0;
    }
}
