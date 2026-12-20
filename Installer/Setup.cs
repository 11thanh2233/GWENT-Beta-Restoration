using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Collections.Generic;

[assembly: AssemblyTitle("GWENT Beta Restoration")]
[assembly: AssemblyProduct("GWENT Beta Restoration")]
[assembly: AssemblyVersion("4.8.0.0")]

partial class Setup : Form {
    const string Game="GWENT-0.9.24.3.432";
    const string Title="GWENT Beta Restoration";
    const string Alias="UserData/Rivals/display-name.txt";
    const string Client="0F77D0B7AC9D00445A47C2921F6E003F7F0AAAB081A47D2F2706A21C10D5B42F";
    string game;
    bool online;
    string cancelFile;
    Button download=new Button{Left=165,Top=215,Width=158,Height=40,Text="Download game"};
    Label info=new Label{Left=24,Top=75,Width=490,Height=78};
    TextBox input=new TextBox{Left=24,Top=159,Width=486};
    Button next=new Button{Left=338,Top=215,Width=172,Height=40,Text="Continue"};
    Button browse=new Button{Left=24,Top=215,Width=130,Height=40,Text="Browse..."};
    static string Hash(string file){
        using(var sha=SHA256.Create())using(var stream=File.OpenRead(file))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
    }
    static bool Valid(string name){
        return Regex.IsMatch(name,@"\A[\p{L}\p{Nd}][\p{L}\p{M}\p{Nd} _.-]{0,15}\z");
    }
    static string Locate(string path){
        string g=Path.GetFullPath(path.Trim().Trim('"'));
        if(File.Exists(g))g=Path.GetDirectoryName(g);
        if(Directory.Exists(Path.Combine(g,Game)))g=Path.Combine(g,Game);
        string assembly=Path.Combine(g,"Gwent_Data/Managed/Assembly-CSharp.dll");
        if(!File.Exists(Path.Combine(g,"Gwent.exe")) || !File.Exists(assembly) || Hash(assembly)!=Client)
            throw new Exception("Choose your GWENT Beta 0.9.24.3.432 folder. Other client builds are unsupported.");
        foreach(string f in new[]{"MelonLoader/MelonLoader.dll","version.dll","Mods/GwentBetaRestorationMod.dll"})
            if(!File.Exists(Path.Combine(g,f)))throw new Exception("Missing "+f+". Install the compatible restoration base first.");
        return g;
    }
    static void Extract(string g){
        var written=new List<string>();
        var saved=new Dictionary<string,string>();
        string backup=Path.Combine(g,"UserData","RestorationBackup",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        try{
            using(var raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("payload"))
            using(var zip=new ZipArchive(raw,ZipArchiveMode.Read)){
                foreach(var entry in zip.Entries){
                    string rel=entry.FullName.Replace('\\','/');
                    bool helper=rel=="LocalServer/deploy/solo_history.py" || rel=="LocalServer/deploy/solo_shop.py";
                    string root=helper?Directory.GetParent(g).FullName:g;
                    string target=Path.GetFullPath(Path.Combine(root,rel));
                    if(helper){
                        string server=Path.Combine(root,"LocalServer/deploy/server.py");
                        if(!File.Exists(server) || !File.Exists(target) || !File.ReadAllText(server).Contains("from solo_history import"))continue;
                    }
                    if(!target.StartsWith(root.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase) ||
                       !(helper || rel=="Mods/PracticeRivals.dll" || rel.StartsWith("UserData/Rivals/")))
                        throw new InvalidDataException(rel);
                    if(File.Exists(target) && rel.EndsWith("/select.txt"))continue;
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    if(File.Exists(target)){
                        string old=Path.Combine(backup,rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(old));
                        File.Copy(target,old);
                        saved.Add(target,old);
                    }
                    written.Add(target);
                    using(var src=entry.Open())using(var dst=File.Create(target))src.CopyTo(dst);
                }
            }
        }catch{
            written.Reverse();
            foreach(string path in written){
                if(saved.ContainsKey(path))File.Copy(saved[path],path,true);
                else if(File.Exists(path))File.Delete(path);
            }
            throw;
        }
    }
    Setup(){
        Text=Title+" 4.8 beta";
        StartPosition=FormStartPosition.CenterScreen;
        Font=new Font("Segoe UI",10);
        ClientSize=new Size(540,280);
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
        Controls.AddRange(new Control[]{new Label{Text=Title,Left=22,Top=22,Width=500,Height=43,Font=new Font("Segoe UI",18,FontStyle.Bold)},info,input,browse,next});
        AcceptButton=next;
        Controls.Add(download);
        info.Text="Browse for an original ZIP or Gwent.exe, or download build 0.9.24.3.432 from archive.org (2.43 GB). Playing requires a compatible connection setup.";
        download.Click+=delegate{
            if(cancelFile!=null){
                try{File.WriteAllText(cancelFile,"");download.Enabled=false;info.Text="Stopping download...";}
                catch(IOException e){MessageBox.Show(e.Message,Title);}
                return;
            }
            online=true;
            try{next.PerformClick();}finally{online=false;}
        };
        FormClosing+=(sender,e)=>{if(!next.Enabled)e.Cancel=true;};
        browse.Click+=delegate{
            using(var dlg=new OpenFileDialog{Filter="GWENT Beta|*.zip;Gwent.exe"}){
                if(dlg.ShowDialog()==DialogResult.OK)input.Text=dlg.FileName;
            }
        };
        if(new FileInfo(Application.ExecutablePath).Length>2147483648L){
            input.Text=Application.ExecutablePath;
            input.Visible=browse.Visible=download.Visible=false;
            info.Text="GWENT Beta 0.9.24.3.432 is included. Choose a destination with 4 GB free. Play requires a configured local connection bridge.";
        }
        next.Click+=delegate{
            try{
                if(game==null){
                    if(Process.GetProcessesByName("Gwent").Length+Process.GetProcessesByName("GwentBetaLauncher").Length>0)
                        throw new Exception("Close GWENT and its launcher first.");
                    string src=online?null:Path.GetFullPath(input.Text.Trim().Trim('"'));
                    if(!online && !File.Exists(src))throw new Exception("Choose a vanilla ZIP or Gwent.exe.");
                    if(!online && Path.GetFileName(src).Equals("Gwent.exe",StringComparison.OrdinalIgnoreCase) &&
                       File.Exists(Path.Combine(Path.GetDirectoryName(src),"Mods/GwentBetaRestorationMod.dll"))){
                        var g=Locate(src);
                        if(MessageBox.Show("Update the mod in your existing installation? Your saves will be kept.",Title,MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
                        Extract(g);ChooseName(g);return;
                    }
                    if(MessageBox.Show(Help+(online?"\n\nDownload the original ZIP from https://archive.org/details/gwent-0.9.24.3.432 and keep it in the chosen folder? Allow 7 GiB free. Continue only if you have the right to use this copy.":"\n\nContinue with file installation?"),Title,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                    using(var pick=new FolderBrowserDialog{Description="Choose a parent folder for GWENT Beta. Allow 7 GiB for download or 4 GiB for import."}){
                        if(pick.ShowDialog()!=DialogResult.OK)return;
                        BeginFresh(src,Path.Combine(pick.SelectedPath,"GWENT Beta"));
                    }
                }else{
                    string name=input.Text.Trim();
                    if(!Valid(name))throw new Exception("Use letters, numbers, spaces, underscores, periods or hyphens.");
                    File.WriteAllText(Path.Combine(game,Alias),name);
                    string play=Path.Combine(Directory.GetParent(game).FullName,"Play Solo.cmd");
                    string root=Directory.GetParent(game).FullName;
                    if(File.Exists(Path.Combine(root,"GWENT Beta.exe")) && File.Exists(Path.Combine(root,"Runtime/python.exe"))){
                        Hide();Play(root);
                    }else if(File.Exists(play)){
                        if(MessageBox.Show("Start GWENT Beta through your existing Play Solo launcher? It may request administrator access and change network settings.",Title,MessageBoxButtons.YesNo)==DialogResult.Yes)
                            Process.Start(new ProcessStartInfo(play){WorkingDirectory=Path.GetDirectoryName(play),UseShellExecute=true});
                    }else MessageBox.Show("Name saved. Start your compatible local Solo server and launcher for the full menus.",Title);
                    Close();
                }
            }catch(Exception e){MessageBox.Show(e.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        };
    }
    [STAThread] static int Main(string[] args){
        if(args.Length==1 && args[0]=="--self-test"){
            string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
            string sandbox=dir;
            dir=Path.Combine(sandbox,Game);
            try{
                string deploy=Path.Combine(sandbox,"LocalServer/deploy");
                Directory.CreateDirectory(deploy);
                File.WriteAllText(Path.Combine(deploy,"server.py"),"from solo_history import profile");
                File.WriteAllText(Path.Combine(deploy,"solo_history.py"),"old");
                Extract(dir);
                if(!File.ReadAllText(Path.Combine(deploy,"solo_history.py")).Contains("display-name.txt"))return 3;
                string path=Path.Combine(dir,"UserData/Rivals");
                File.WriteAllText(Path.Combine(path,"select.txt"),"11");
                File.WriteAllText(Path.Combine(path,"journal.json"),"saved");
                Extract(dir);
                return File.ReadAllText(Path.Combine(path,"journal.json"))=="saved" &&
                    File.ReadAllText(Path.Combine(path,"select.txt"))=="11" && File.Exists(Path.Combine(path,"tales.json")) &&
                    File.Exists(Path.Combine(dir,"Mods/PracticeRivals.dll")) && Valid("Player 1") && !Valid("<name>")?0:1;
            }catch{return 2;}
            finally{if(Directory.Exists(sandbox))Directory.Delete(sandbox,true);}
        }
        Application.EnableVisualStyles();
        string root=AppDomain.CurrentDomain.BaseDirectory;
        if(args.Length==3 && args[0]=="--test-import"){
            try{Fresh(Path.GetFullPath(args[1]),Path.GetFullPath(args[2]));return 0;}
            catch(Exception e){File.WriteAllText(args[2]+".error.txt",e.ToString());return 5;}
        }
        var form=new Setup();
        if(Path.GetFileName(Application.ExecutablePath).Equals("GWENT Beta.exe",StringComparison.OrdinalIgnoreCase) &&
            File.Exists(Path.Combine(root,Game,"Gwent.exe"))){
            form.ChooseName(Path.Combine(root,Game));form.next.Text="Save and play";
        }
        Application.Run(form);return 0;
    }
}
