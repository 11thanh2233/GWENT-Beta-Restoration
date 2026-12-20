using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.IO.Compression;
using System.Windows.Forms;
using System.ComponentModel;
using System.Linq;

partial class Setup {
    const string Help="Local play needs a compatible, already configured connection bridge. Setup does not install a trusted certificate, DNS changes or a Windows service.";
    static void Run(string root,string module,string args){
        var p=new ProcessStartInfo(Path.Combine(root,@"Runtime\python.exe"),
            "-B -X utf8 LocalServer/deploy/"+module+".py "+args){
            WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true};
        using(var proc=Process.Start(p)){
            string error=proc.StandardError.ReadToEnd();
            proc.WaitForExit();
            if(proc.ExitCode!=0)throw new Exception(error.Trim().Split('\n').LastOrDefault()??"Local setup failed");
        }
    }
    static void Fresh(string src,string folder,Setup ui=null){
        if(src==null && new DriveInfo(Path.GetPathRoot(folder)).AvailableFreeSpace<7L*1024*1024*1024)throw new IOException("Free 7 GiB before downloading.");
        if(new DriveInfo(Path.GetPathRoot(folder)).AvailableFreeSpace<4L*1024*1024*1024)throw new IOException("Free at least 4 GB before installing.");
        if(Directory.Exists(folder)||File.Exists(folder))throw new IOException("Select a new location. The GWENT Beta folder already exists.");
        var stage=folder+"-"+Guid.NewGuid().ToString("N");
        try{
            Directory.CreateDirectory(stage);
            using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("runtime"))
            using(var zip=new ZipArchive(raw,ZipArchiveMode.Read)){
                foreach(var entry in zip.Entries){
                    string rel=entry.FullName.Replace('\\','/');
                    if(rel.StartsWith("Game/"))rel=Game+rel.Substring(4);
                    string path=Path.GetFullPath(Path.Combine(stage,rel));
                    if(!path.StartsWith(stage+"\\",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
                    if(entry.Name.Length==0){Directory.CreateDirectory(path);continue;}
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using(var source=entry.Open())using(var file=File.Open(path,FileMode.CreateNew))source.CopyTo(file);
                }
            }
            if(src==null){
                var start=new ProcessStartInfo(Path.Combine(stage,@"Runtime\python.exe"),"-B -X utf8 LocalServer/deploy/download.py"){
                    WorkingDirectory=stage,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
                using(var proc=Process.Start(start)){
                    ui.Invoke(new Action(delegate{ui.cancelFile=Path.Combine(stage,"cancel");ui.download.Text="Cancel";ui.download.Enabled=true;}));
                    try{
                        string line;
                        while((line=proc.StandardOutput.ReadLine())!=null){
                            string status=line;
                            ui.BeginInvoke(new Action(delegate{ui.info.Text=status;}));
                        }
                        string error=proc.StandardError.ReadToEnd().Trim();
                        proc.WaitForExit();
                        if(proc.ExitCode!=0)throw new IOException(error.Split('\n').Last());
                    }finally{
                        ui.Invoke(new Action(delegate{ui.cancelFile=null;ui.download.Enabled=false;ui.info.Text="Verifying game files and preparing your profile...";}));
                    }
                }
                src=Path.Combine(Directory.GetParent(folder).FullName,Game+".zip");
            }
            Run(stage,"import_game","\""+src+"\" "+Game);
            string g=Locate(Path.Combine(stage,Game));
            Extract(g);
            Run(stage,"play","prepare");
            string cfg=Path.Combine(stage,"LocalServer/deploy/local_server.cfg.json");
            File.WriteAllText(cfg,"{\"GWENT_USE_SQLITE\":\"1\",\"GWENT_SERVER_IP\":\"127.0.0.1\"}");
            using(var exe=File.OpenRead(Application.ExecutablePath)){
                long size=exe.Length;
                if(size>2147483648L){
                    exe.Seek(-8,SeekOrigin.End);
                    size=new BinaryReader(exe).ReadInt64();
                    if(size<=0||size>134217728)throw new InvalidDataException("Invalid installer trailer");
                    exe.Position=0;
                }
                var bytes=new BinaryReader(exe).ReadBytes((int)size);
                File.WriteAllBytes(Path.Combine(stage,"GWENT Beta.exe"),bytes);
            }
            Directory.Move(stage,folder);
        }finally{
            if(Directory.Exists(stage))Directory.Delete(stage,true);
        }
    }
    void BeginFresh(string src,string folder){
        download.Enabled=browse.Enabled=next.Enabled=input.Enabled=false;
        info.Text="Verifying and copying GWENT Beta. Preparing your local profile and starter decks. This may take a few minutes.";
        var worker=new BackgroundWorker();
        worker.DoWork+=delegate{Fresh(src,folder,this);};
        worker.RunWorkerCompleted+=(sender,e)=>{
            download.Text="Download game";
            download.Enabled=browse.Enabled=next.Enabled=input.Enabled=true;
            if(e.Error!=null){
                info.Text="Installation stopped. Your original files are unchanged.";
                MessageBox.Show(e.Error.Message,Title);return;
            }
            ChooseName(Path.Combine(folder,Game));
        };
        worker.RunWorkerAsync();
    }
    void ChooseName(string g){
        game=g;
        download.Visible=browse.Visible=false;
        info.Text="Choose your GWENT Beta display name.\nUse 1 to 16 characters, starting with a letter or number. The local account and saves stay unchanged.";
        string file=Path.Combine(g,Alias);
        input.MaxLength=16;
        input.Text=File.Exists(file)?File.ReadAllText(file):"Solo";
        input.Focus();input.SelectAll();next.Text="Save name";
    }
    static bool Ready(string folder){
        return Path.IsPathRooted(folder) && !folder.StartsWith(@"\\") &&
            File.Exists(Path.Combine(folder,"fake.crt")) && File.Exists(Path.Combine(folder,"fake.key"));
    }
    static void Play(string root){
        var file=Path.Combine(root,"LocalServer/bridge-folder.txt");
        string bridge=File.Exists(file)?File.ReadAllText(file):Path.Combine(root,"LocalServer/Nginx/conf");
        if(!Ready(bridge)){
            using(var pick=new FolderBrowserDialog{Description="Select the Nginx/conf folder of your existing trusted local server. No certificates are installed or copied."}){
                if(pick.ShowDialog()!=DialogResult.OK)return;
                bridge=pick.SelectedPath;
            }
            if(!Ready(bridge)){MessageBox.Show(Help,Title);return;}
            File.WriteAllText(file,bridge);
        }
        if(Hash(Path.Combine(root,"Restoration/GwentBetaLauncher.exe"))!="8BFFCEFF6E4E0DE15D7F52B07EEAA0C9F3CCEFDE75CE9DB8C4F5018232609160"){
            MessageBox.Show("The launcher changed. Restore the original release before proceeding.",Title);return;
        }
        if(MessageBox.Show("Start the local server and upstream launcher? The launcher requests administrator access, changes DNS temporarily and uses Windows services. Close it after playing.",Title,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        try{Run(root,"play","play");}catch(Exception e){MessageBox.Show(e.Message,Title);}
    }
}
