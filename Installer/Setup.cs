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
[assembly: AssemblyVersion("4.9.0.0")]

partial class Setup : Form {
    const string Game="GWENT-0.9.24.3.432";
    const string Title="GWENT Beta Restoration";
    const string Alias="UserData/Rivals/display-name.txt";
    const string Client="0F77D0B7AC9D00445A47C2921F6E003F7F0AAAB081A47D2F2706A21C10D5B42F";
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
            form.player=true;form.folder=root;form.game=Path.Combine(root,Game);form.ShowStep(Step.Profile);
        }
        Application.Run(form);return 0;
    }
}
