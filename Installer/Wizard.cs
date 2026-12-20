using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.ComponentModel;

partial class Setup {
    enum Step { Welcome, Source, Destination, Review, Installing, Profile, Finish }
    Step step;
    string src,folder,update,game,cancelFile;
    bool embedded,player;
    static Color gold=Color.FromArgb(232,191,122),paper=Color.FromArgb(246,239,220),
        muted=Color.FromArgb(182,198,199),ink=Color.FromArgb(12,26,35),edge=Color.FromArgb(53,74,81);
    Label heading,body,hint,status,section;
    Button back,next,cancel,browse;
    RadioButton local,online;
    CheckBox shortcut,launch;
    ProgressBar progress;
    TextBox input;
    string localFile="";
    string parent=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Games");
    T Add<T>(T item,int x,int y,int w,int h) where T:Control {
        item.SetBounds(x,y,w,h);
        Controls.Add(item);
        return item;
    }
    Label Caption(int y,int height,float size,Color color,string family="Segoe UI"){
        return Add(new Label{UseMnemonic=false,ForeColor=color,Font=new Font(family,size,FontStyle.Regular,GraphicsUnit.Pixel)},326,y,478,height);
    }
    Button ActionButton(string text,int x,int y,int width,bool primary=false){
        var b=Add(new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=primary?gold:ink,ForeColor=primary?ink:paper,
            Cursor=Cursors.Hand,Font=new Font("Segoe UI Semibold",15,GraphicsUnit.Pixel)},x,y,width,38);
        b.FlatAppearance.BorderColor=primary?gold:edge;
        b.FlatAppearance.MouseOverBackColor=primary?paper:edge;
        return b;
    }
    Setup(){
        SuspendLayout();
        Text=Title+" Setup";
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition=FormStartPosition.CenterScreen;
        AutoScaleMode=AutoScaleMode.None;
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
        Font=new Font("Segoe UI",16,GraphicsUnit.Pixel);
        BackColor=ink;ForeColor=paper;
        ClientSize=new Size(846,520);
        var art=Add(new PictureBox{Image=Image.FromStream(Assembly.GetExecutingAssembly().GetManifestResourceStream("panel")),
            SizeMode=PictureBoxSizeMode.StretchImage},0,0,286,520);
        foreach(var pair in new[]{Tuple.Create("G W E N T",50,28),Tuple.Create("B E T A",86,14)}){
            var label=new Label{Parent=art,Text=pair.Item1,TextAlign=ContentAlignment.MiddleCenter,BackColor=Color.Transparent,
                ForeColor=paper,Font=new Font("Georgia",pair.Item3,FontStyle.Bold,GraphicsUnit.Pixel)};
            label.SetBounds(0,pair.Item2,286,pair.Item3+6);
        }
        section=Caption(39,25,14,gold,"Segoe UI Semibold");
        heading=Caption(76,55,32,paper,"Georgia");
        body=Caption(142,94,17,paper);
        status=Caption(244,66,16,gold);
        hint=Caption(335,92,15,muted);
        online=Add(new RadioButton{Text="Download game from Internet Archive   (2.43 GB)"},328,198,475,32);
        local=Add(new RadioButton{Text="Use a local ZIP or Gwent.exe"},328,246,475,32);
        input=Add(new TextBox{BackColor=paper,ForeColor=ink,BorderStyle=BorderStyle.FixedSingle},330,292,354,31);
        browse=ActionButton("Browse...",695,286,107);
        progress=Add(new ProgressBar(),330,299,472,14);
        shortcut=Add(new CheckBox{Text="Create a desktop shortcut"},330,300,465,31);
        launch=Add(new CheckBox{Text="Launch GWENT Beta when I finish"},330,260,465,32);
        Add(new Panel{BackColor=edge},330,438,472,1);
        var credits=ActionButton("Credits",319,459,75);
        credits.FlatAppearance.BorderSize=0;credits.ForeColor=muted;
        credits.Click+=delegate{Credits();};
        back=ActionButton("Back",470,459,98);
        next=ActionButton("Next",578,459,116,true);
        cancel=ActionButton("Cancel",704,459,98);
        AcceptButton=next;CancelButton=cancel;
        online.Checked=true;
        local.CheckedChanged+=delegate{if(step==Step.Source)SourceChanged();};
        browse.Click+=delegate{
            if(step==Step.Source){
                using(var dlg=new OpenFileDialog{Filter="GWENT Beta|*.zip;Gwent.exe"}){
                    if(dlg.ShowDialog()==DialogResult.OK)input.Text=dlg.FileName;
                }
            }else using(var dlg=new FolderBrowserDialog{Description="Select a parent folder. Setup will create GWENT Beta inside it."}){
                if(dlg.ShowDialog()==DialogResult.OK)input.Text=dlg.SelectedPath;
            }
        };
        back.Click+=delegate{
            if(step==Step.Destination)parent=input.Text;
            if(step==Step.Source)localFile=input.Text;
            if(step==Step.Review && update!=null)ShowStep(Step.Source);
            else if(step==Step.Destination && embedded)ShowStep(Step.Welcome);
            else ShowStep(step-1);
        };
        next.Click+=delegate{
            try{Advance();}
            catch(Exception ex){MessageBox.Show(this,ex.Message,Title,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        };
        cancel.Click+=delegate{
            if(step!=Step.Installing){Close();return;}
            try{if(cancelFile!=null){File.WriteAllText(cancelFile,"");cancel.Enabled=false;status.Text="Stopping download...";}}
            catch(IOException ex){MessageBox.Show(ex.Message,Title);}
        };
        FormClosing+=(s,e)=>{if(step==Step.Installing){e.Cancel=true;if(cancel.Enabled)cancel.PerformClick();}};
        embedded=new FileInfo(Application.ExecutablePath).Length>2147483648L;
        ShowStep(Step.Welcome);
        ResumeLayout();
    }
    void Credits(){
        using(var dlg=new Form{Text="Credits and acknowledgements",ClientSize=new Size(670,450),StartPosition=FormStartPosition.CenterParent,Icon=Icon})
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("credits"))){
            dlg.Controls.Add(new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,BackColor=ink,ForeColor=paper,Font=Font,
                Text=System.Text.RegularExpressions.Regex.Replace(reader.ReadToEnd(),@"\[([^\]]+)\]\([^)]+\)","$1").Replace("## ","").Replace("# ","").Replace("**",""),DetectUrls=false,BorderStyle=BorderStyle.None});
            dlg.Padding=new Padding(22);
            dlg.BackColor=ink;
            dlg.ShowDialog(this);
        }
    }
    void SourceChanged(){
        input.Visible=browse.Visible=local.Checked;
        hint.Text=local.Checked?"Choose a vanilla ZIP for a new installation, or select Gwent.exe in your modded game folder to update it in place.":
            "Source: archive.org/details/gwent-0.9.24.3.432\nSetup keeps the verified ZIP so you can reuse it. Only download if you have permission.";
    }
    void ShowStep(Step page){
        step=page;
        SuspendLayout();
        foreach(Control c in new Control[]{input,browse,online,local,progress,shortcut,launch})c.Visible=false;
        back.Visible=page==Step.Source || page==Step.Destination || page==Step.Review;
        next.Visible=cancel.Enabled=page!=Step.Installing;
        cancel.Visible=page!=Step.Finish;
        cancel.Text="Cancel";
        next.Text="Next";
        section.Text="GWENT BETA RESTORATION     /     4.9";
        hint.Text=body.Text=status.Text="";
        input.Width=354;input.MaxLength=1024;
        body.Height=page==Step.Source?48:94;
        status.Height=page==Step.Review?78:44;
        status.Visible=page!=Step.Finish && page!=Step.Source;
        switch(page){
            case Step.Welcome:
                heading.Text="Welcome to Setup";
                body.Text="Install GWENT Beta Restoration for Windows or update an existing copy. Your game will include the restoration mod, launcher and local server.";
                status.Text="GWENT Beta 0.9.24.3.432\nWindows x64";
                hint.Text="Close the game and its launcher before continuing.\nPlaying requires an existing compatible local connection. Setup leaves Windows trust and DNS settings unchanged.";
                break;
            case Step.Source:
                heading.Text="Choose game files";
                body.Text="Where should Setup get GWENT Beta?";
                online.Visible=local.Visible=true;
                input.Text=localFile;SourceChanged();
                break;
            case Step.Destination:
                heading.Text="Choose a location";
                body.Text="Setup creates a new GWENT Beta folder inside the location you select. Choose a writable local drive.";
                status.Text="Parent folder";
                input.Visible=browse.Visible=true;input.Text=parent;
                hint.Text=src==null?"Allow 7 GiB free for the game and download. Choose the same location to resume an interrupted download.":"Allow 4 GiB free. Setup checks the original files before importing them.";
                break;
            case Step.Review:
                heading.Text=update==null?"Ready to install":"Ready to update";
                body.Text=(src==null?"Download from archive.org (2.43 GB)":embedded?"Included game files":update==null?"Local game files":"Existing mod installation")+"\n\n"+(update==null?"Install to":"Update in place");
                status.Text=folder;
                status.AutoEllipsis=true;
                hint.Text=update==null?"Setup verifies the game, installs the launcher and server, then creates a Solo profile. Choose your display name after installation.":"This updates the restoration mod and compatible Solo helpers. Your existing launcher and saved progress stay in place.";
                next.Text=update==null?"Install":"Update";
                break;
            case Step.Installing:
                heading.Text=update==null?"Installing GWENT Beta":"Updating the mod";
                body.Text="Please keep Setup open while it prepares your files.";
                progress.Style=ProgressBarStyle.Marquee;progress.Visible=true;
                status.Text="Preparing components...";
                hint.Text=src==null?"You can cancel during download and resume later.":"This may take several minutes.";
                break;
            case Step.Profile:
                heading.Text="Choose your name";
                body.Text="This is the name shown in the game. Your local Solo account and saved progress stay the same.";
                status.Text="Display name";
                input.Visible=true;input.Width=472;input.MaxLength=16;
                string file=Path.Combine(game,Alias);
                input.Text=File.Exists(file)?File.ReadAllText(file):"Solo";
                hint.Text="Use 1 to 16 characters. Start with a letter or number. Spaces, underscores, periods and hyphens are also allowed.";
                next.Text=player?"Save and play":"Save name";input.Select();input.SelectAll();
                break;
            case Step.Finish:
                heading.Text="Setup complete";
                body.Text="GWENT Beta Restoration is installed.\nYour display name is "+input.Text.Trim()+".";
                shortcut.Visible=File.Exists(Path.Combine(folder,"GWENT Beta.exe"));
                launch.Visible=shortcut.Visible || File.Exists(Path.Combine(folder,"Play Solo.cmd"));
                hint.Text=launch.Visible?"The launcher may request administrator access and change network settings. Launch only in a configured environment.":"Use your existing compatible local server and launcher to play.";
                next.Text="Finish";next.Left=686;
                break;
        }
        ResumeLayout();
    }
    void Advance(){
        switch(step){
            case Step.Welcome:
                if(embedded){src=Application.ExecutablePath;ShowStep(Step.Destination);}
                else ShowStep(Step.Source);
                break;
            case Step.Source:
                localFile=input.Text.Trim().Trim('"');
                src=null;update=null;
                if(local.Checked){
                    if(!File.Exists(localFile))throw new IOException("Choose an original ZIP or Gwent.exe.");
                    src=Path.GetFullPath(localFile);
                    if(Path.GetFileName(src).Equals("Gwent.exe",StringComparison.OrdinalIgnoreCase) &&
                        File.Exists(Path.Combine(Path.GetDirectoryName(src),"Mods/GwentBetaRestorationMod.dll"))){
                        update=Locate(src);folder=update;ShowStep(Step.Review);return;
                    }
                }
                ShowStep(Step.Destination);
                break;
            case Step.Destination:
                parent=input.Text.Trim().Trim('"');
                if(!IsLocalPath(parent))throw new IOException("Enter a local path such as D:\\Games.");
                folder=Path.Combine(Path.GetFullPath(parent),"GWENT Beta");
                if(Directory.Exists(folder)||File.Exists(folder))throw new IOException("GWENT Beta already exists. Choose another location or update using Gwent.exe.");
                ShowStep(Step.Review);
                break;
            case Step.Review:
                if(Process.GetProcessesByName("Gwent").Length+Process.GetProcessesByName("GwentBetaLauncher").Length>0)
                    throw new Exception("Close GWENT and its launcher first.");
                ShowStep(Step.Installing);
                var worker=new BackgroundWorker();
                worker.DoWork+=delegate{if(update!=null)Extract(update);else Fresh(src,folder,this);};
                worker.RunWorkerCompleted+=(s,e)=>{
                    if(e.Error!=null){ShowStep(Step.Review);MessageBox.Show(this,e.Error.Message,Title);return;}
                    game=update??Path.Combine(folder,Game);
                    folder=Directory.GetParent(game).FullName;
                    ShowStep(Step.Profile);
                };
                worker.RunWorkerAsync();
                break;
            case Step.Profile:
                string name=input.Text.Trim();
                if(!Valid(name))throw new Exception("Use letters, numbers, spaces, underscores, periods or hyphens. Start with a letter or number.");
                File.WriteAllText(Path.Combine(game,Alias),name);
                if(player){Launch();return;}
                ShowStep(Step.Finish);break;
            case Step.Finish:
                if(shortcut.Checked){
                    string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"GWENT Beta.lnk");
                    if(!File.Exists(path)||MessageBox.Show(this,"Replace the existing GWENT Beta shortcut?",Title,MessageBoxButtons.YesNo)==DialogResult.Yes){
                        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                        dynamic link=shell.CreateShortcut(path);
                        link.TargetPath=Path.Combine(folder,"GWENT Beta.exe");
                        link.WorkingDirectory=folder;
                        link.Save();
                    }
                }
                if(launch.Checked)Launch();else Close();
                break;
        }
    }
    static bool IsLocalPath(string path){
        return path.Length>=3 && char.IsLetter(path[0]) && path[1]==':' && (path[2]=='\\'||path[2]=='/');
    }
    void Launch(){
        if(File.Exists(Path.Combine(folder,"GWENT Beta.exe")) && File.Exists(Path.Combine(folder,"Runtime/python.exe"))){
            Hide();try{Play(folder);}finally{Close();}
        }else if(MessageBox.Show(this,"Start your existing Play Solo launcher? It may request administrator access and change network settings.",Title,MessageBoxButtons.YesNo)==DialogResult.Yes){
            Process.Start(new ProcessStartInfo(Path.Combine(folder,"Play Solo.cmd")){WorkingDirectory=folder,UseShellExecute=true}); Close();
        }
    }
    void Report(string message){
        BeginInvoke(new Action(delegate{
            if(step!=Step.Installing)return;
            status.Text=message;
            int percent;
            string[] tokens=message.TrimEnd('%').Split(' ');
            if(message.EndsWith("%") && int.TryParse(tokens[tokens.Length-1],out percent)){
                progress.Style=ProgressBarStyle.Continuous;progress.Value=percent;
            }else progress.Style=ProgressBarStyle.Marquee;
        }));
    }
}
