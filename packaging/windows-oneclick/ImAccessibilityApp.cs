using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
using System.Collections;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Net;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace ImAccessibilityDesktop {
 static class Engine {
  public static readonly string Root=AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
  public static readonly string Node=Path.Combine(Root,"Runtime","node.exe");
  public static readonly string Ffmpeg=Path.Combine(Root,"Runtime","ffmpeg.exe");
  public static readonly string Bridge=Path.Combine(Root,"gui-config-bridge.cjs");
  public static string LocalData {get{
   string v=Environment.GetEnvironmentVariable("LOCALAPPDATA");
   return String.IsNullOrWhiteSpace(v)?Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData):v;
  }}
  public static string Settings {get{return Path.Combine(LocalData,"ImAccessibility","settings.json");}}
  public static string SettingsHash(){
   if(!File.Exists(Settings))return null;
   using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(Settings))).Replace("-","").ToLowerInvariant();
  }
  public static int RunAudioGuardian(){
   // Task Scheduler launches this Windows-subsystem EXE, so neither the launcher
   // nor its fixed Node child allocates a visible console. This separate process
   // remains independent of the owner's control window and TV supervisor.
   string watch=Path.Combine(Root,"tv-reliability-v0.5","viewer","speaker-route-watch.cjs");
   if(!File.Exists(Node)||!File.Exists(watch))return 2;
   try{
    var si=new ProcessStartInfo(Node,Quote(watch)+" --task-guardian");
    si.WorkingDirectory=Path.GetDirectoryName(watch);si.UseShellExecute=false;si.CreateNoWindow=true;
    si.RedirectStandardInput=true;si.RedirectStandardOutput=true;si.RedirectStandardError=true;
    using(var p=new Process()){
     p.StartInfo=si;p.Start();p.StandardInput.Close();
     p.BeginOutputReadLine();p.BeginErrorReadLine();p.WaitForExit();return p.ExitCode;
    }
   }catch{return 2;}
  }
  public static string Quote(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
  public static string Run(string op,string input,bool audio) {
   if(!File.Exists(Node)||!File.Exists(Bridge))throw new IOException("Bundled Node or app controller is missing.");
   if(op!="stop"&&op!="status"&&!File.Exists(Ffmpeg))throw new IOException("Bundled FFmpeg is missing.");
   var si=new ProcessStartInfo(Node,Quote(Bridge)+" "+op);
   si.WorkingDirectory=Root;si.UseShellExecute=false;si.CreateNoWindow=true;
   si.RedirectStandardInput=true;si.RedirectStandardOutput=true;si.RedirectStandardError=true;
   si.StandardOutputEncoding=Encoding.UTF8;si.StandardErrorEncoding=Encoding.UTF8;
   si.EnvironmentVariables["PC_BRIDGE_FFMPEG_EXE"]=Ffmpeg;
   si.EnvironmentVariables["IM_ACCESSIBILITY_CONFIG_PATH"]=Settings;
   si.EnvironmentVariables["IM_ACCESSIBILITY_TV_AUDIO"]=audio?"1":"0";
// An independently verified LGPL preview includes a pinned encoder profile.
// Legacy owner builds omit this file and retain the x264 argument sequence.
string encoderProfile=Path.Combine(Root,"encoder-profile.txt");
if(op=="start"&&File.Exists(encoderProfile)){
 string choice=File.ReadAllText(encoderProfile,Encoding.UTF8).Trim();
 if(choice!="h264_mf"&&choice!="libopenh264")
  throw new IOException("Unrecognised installed video encoder profile.");
 si.EnvironmentVariables["IM_ACCESSIBILITY_H264_ENCODER"]=choice;
}
   using(var p=new Process()) {
    p.StartInfo=si;p.Start();
    if(input!=null)p.StandardInput.Write(input);
    p.StandardInput.Close();
    var outputTask=p.StandardOutput.ReadToEndAsync();var errorTask=p.StandardError.ReadToEndAsync();
    int timeout=op=="prepare-audio"?75000:15000;
    if(!p.WaitForExit(timeout)){try{p.Kill();p.WaitForExit(2000);}catch{}throw new Exception("Local "+op+" timed out.");}
    string output=outputTask.Result,error=errorTask.Result;
    if(p.ExitCode!=0)throw new Exception(String.IsNullOrWhiteSpace(error)?output.Trim():error.Trim());
    return output.Trim();
   }
  }
  public static Dictionary<string,object> Parse(string s){return new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(s);}
  public static string Field(Dictionary<string,object> d,string k){return d!=null&&d.ContainsKey(k)&&d[k]!=null?Convert.ToString(d[k]):"";}
  public static bool ReadyToClose(Dictionary<string,object> d){
   string mode=Field(d,"state");
   return (mode=="stopped"||mode=="not-started")&&d.ContainsKey("audioPending")&&
    d["audioPending"] is bool&&!(bool)d["audioPending"];
  }
  public static async Task WaitUntilStopped(Func<Task<Dictionary<string,object>>> read,
    Func<Task> delay,int attempts){
   var deadline=Stopwatch.StartNew();
   for(int i=0;i<attempts&&deadline.ElapsedMilliseconds<65000;i++){
    if(ReadyToClose(await read()))return;
    await delay();
   }
   throw new Exception("TV shutdown or laptop audio restoration has not finished. Controls remain open. Wait, then use Stop again; no files were removed.");
  }
 }
 class Adapter {public string Name,IP,Mask;public override string ToString(){return Name+"  |  "+IP+"  ("+Mask+")";}}
 class FoundTV {
  public string IP,Name,Brand,Kind;
  public bool IsLG {get{return String.Equals(Brand,"LG",StringComparison.OrdinalIgnoreCase);}}
  public override string ToString(){
   string name=String.IsNullOrWhiteSpace(Name)?Brand:Name;
   return name+" | "+IP+" | "+(IsLG?"LG webOS (model checked on connection)":"Found - viewing not yet supported");
  }
 }
 class MainWindow:Form {
  ComboBox adapters=new ComboBox();
  const string TvListName="Televisions found on your Wi-Fi";
  ListBox televisions=new ListBox();
  TextBox tvIP=new TextBox(),log=new TextBox();
  CheckBox confirm=new CheckBox(),sound=new CheckBox();
  Button find=new Button(),save=new Button(),start=new Button(),stop=new Button(),status=new Button(),uninstall=new Button();
  Label state=new Label();
  readonly List<Label> sectionLabels=new List<Label>(),bodyLabels=new List<Label>();
  readonly Panel bar=new Panel(),second=new Panel();
   bool scanning=false,allowClose=false,editingSetup=false,initializing=false,setupIdle=true;
   string previousSettingsHash;
   readonly System.Windows.Forms.Timer presentationPoll=new System.Windows.Forms.Timer();
   int presentationTries;bool presentationBusy,commandBusy;
   readonly System.Windows.Forms.Timer healthPoll=new System.Windows.Forms.Timer();
  readonly Func<Control> currentKeyboardFocus;
  readonly Action<Control> moveKeyboardFocus;
  public MainWindow():this(true,null,null){}
  internal MainWindow(bool connectOnLoad,Func<Control> currentFocus,Action<Control> moveFocus){
   currentKeyboardFocus=currentFocus??(()=>ContainsFocus?ActiveControl:null);
   moveKeyboardFocus=moveFocus??(control=>{if(control.CanFocus)control.Focus();});
#if REBUILT_FFMPEG_PRIVATE
   Text="I'm-accessibility - Recovery 2.4.7 Private Preview";
#else
   Text="I'm-accessibility - Recovery 2.2 Private Preview";
#endif
   Font=new Font("Segoe UI",10);
   Size=new Size(780,830);MinimumSize=new Size(700,570);
   StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.Font;
   AutoScroll=true;AutoScrollMinSize=new Size(735,815);
   AddLabel("I'm-accessibility",28,20,690,44,20,true);
   AddLabel("Find a television on your Wi-Fi. No IP address to type.",30,74,690,27);
   bar.SetBounds(28,109,694,2);Controls.Add(bar);
   AddLabel("1   FIND YOUR TV",28,130,680,27,11,true);
   AddLabel("PC network",30,174,117,25);
   adapters.SetBounds(156,169,547,33);adapters.DropDownStyle=ComboBoxStyle.DropDownList;Controls.Add(adapters);
   find.Text="Find TVs on Wi-Fi";find.SetBounds(156,212,206,43);Primary(find);Controls.Add(find);
   AddLabel("Select the network, then choose your TV below.",377,214,340,48);
   televisions.SetBounds(30,278,692,143);televisions.IntegralHeight=false;
   televisions.HorizontalScrollbar=true;Controls.Add(televisions);
   AddLabel("Selected TV",30,437,117,26);
   tvIP.SetBounds(156,431,205,32);tvIP.MaxLength=22;tvIP.ReadOnly=true;
   tvIP.Text="Select a TV above";Controls.Add(tvIP);
   AddLabel("Finds many brands. Tested TV: LG OLED55CX6LA.",375,429,341,44);
   confirm.SetBounds(155,475,540,31);confirm.Text="I confirm this is my television.";confirm.Enabled=false;Controls.Add(confirm);
   confirm.CheckedChanged+=(s,e)=>{save.Enabled=confirm.Enabled&&confirm.Checked&&!commandBusy&&!scanning&&setupIdle;};
   save.Text="Save selected TV";save.SetBounds(155,518,203,43);Primary(save);
   save.Enabled=false;save.Click+=(s,e)=>Save();Controls.Add(save);
   state.SetBounds(366,518,350,58);state.Text="Checking setup...";Controls.Add(state);
   second.SetBounds(28,582,694,2);Controls.Add(second);
   AddLabel("2   USE YOUR TV",28,599,675,28,11,true);
   sound.SetBounds(29,635,675,29);
   sound.Text="Enable TV speaker sound (may temporarily mute laptop speakers)";
   Controls.Add(sound);
   start.Enabled=false;start.Text="Start desktop on TV";start.SetBounds(30,677,223,44);Primary(start);Controls.Add(start);
   stop.Text="Stop TV stream";stop.SetBounds(265,677,181,44);Controls.Add(stop);
   status.Text="Refresh status";status.SetBounds(457,677,149,44);Controls.Add(status);
   uninstall.Text="Uninstall";uninstall.SetBounds(617,677,104,44);Controls.Add(uninstall);
   start.Click+=(s,e)=>StartTV();stop.Click+=(s,e)=>StopTV();status.Click+=(s,e)=>Status();
   uninstall.Click+=(s,e)=>Uninstall();
   find.Click+=async (s,e)=>await FindTVs(true);televisions.SelectedIndexChanged+=(s,e)=>SelectTV();
   adapters.SelectedIndexChanged+=(s,e)=>{
    if(initializing)return;
    televisions.Items.Clear();televisions.AccessibleName=TvListName;tvIP.Text="Select a TV above";confirm.Checked=false;
    confirm.Enabled=false;save.Enabled=false;editingSetup=true;start.Enabled=false;
    state.Text="Choose Find TVs to scan this network.";
   };
   log.SetBounds(30,738,691,60);log.Multiline=true;log.ReadOnly=true;log.ScrollBars=ScrollBars.Vertical;
   log.Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top;
   log.Text="Ready. Nothing starts streaming until you press Start.";Controls.Add(log);
   KeyPreview=true;KeyDown+=(sender,e)=>{if(e.KeyCode==Keys.F5){Status();e.Handled=true;e.SuppressKeyPress=true;}};
   adapters.TabIndex=0;adapters.AccessibleName="PC network connection";
   adapters.AccessibleDescription="Select the private Wi-Fi or Ethernet network where the TV is connected.";
   find.TabIndex=1;find.AccessibleName="Find TVs on selected Wi-Fi";
   find.AccessibleDescription="Read-only local discovery. No TV launch, pairing or system changes.";
   televisions.TabIndex=2;televisions.AccessibleName=TvListName;
   televisions.AccessibleDescription="Select an LG webOS TV. Other discovered devices may not support Windows desktop streaming yet.";
   tvIP.TabIndex=3;tvIP.TabStop=true;tvIP.AccessibleName="LG television IPv4 address";
   tvIP.AccessibleDescription="Filled automatically when you select a discovered TV. No typing required.";
   confirm.TabIndex=4;confirm.AccessibleName="Confirm this is my own LG television";
   confirm.AccessibleDescription="Required acknowledgement before saving a discovered LG.";
   save.TabIndex=5;save.AccessibleName="Save LG television setup";
   save.AccessibleDescription="Save the selected LG television and current local network.";
   sound.TabIndex=6;sound.AccessibleName="Enable LG television speaker audio";
   sound.AccessibleDescription="When selected, TV sound may temporarily mute laptop output.";
   start.TabIndex=7;start.AccessibleName="Start Windows desktop streaming to LG TV";
   start.AccessibleDescription="Requires confirmation. Windows mouse control remains off until explicitly enabled.";
   stop.TabIndex=8;stop.AccessibleName="Stop this application's TV stream";
   stop.AccessibleDescription="Owner-confirmed Stop does not shut down other programs.";
   status.TabIndex=9;status.AccessibleName="Refresh TV streaming status";
   status.AccessibleDescription="Read current session state. Keyboard shortcut F5.";
   uninstall.TabIndex=10;uninstall.AccessibleName="Open accessible application uninstaller";
   uninstall.AccessibleDescription="Stop the TV session before uninstalling.";
   log.TabIndex=11;log.TabStop=true;log.AccessibleName="TV application activity and status messages";
   log.AccessibleDescription="Read-only log of setup, discovery, and streaming status.";
   state.AccessibleName="LG television setup status";
   ApplyPalette();
   Microsoft.Win32.SystemEvents.UserPreferenceChanged+=OnUserPreferenceChanged;
       presentationPoll.Interval=1800;
    presentationPoll.Tick+=(sender,e)=>ProbeDesktopReady();
    healthPoll.Interval=4000;healthPoll.Tick+=(s,e)=>Status();
    if(connectOnLoad)Load+=(s,e)=>{Initialize();healthPoll.Start();};
    FormClosed+=(s,e)=>{presentationPoll.Stop();presentationPoll.Dispose();healthPoll.Stop();healthPoll.Dispose();};
    FormClosing+=(s,e)=>{
     if(allowClose||e.CloseReason!=CloseReason.UserClosing)return;
     e.Cancel=true;CloseSafely();
    };
  }
  internal void FitToWorkingArea(Rectangle area){
   // Keep the whole frame above the taskbar; AutoScroll handles shorter screens.
   MinimumSize=new Size(Math.Min(MinimumSize.Width,area.Width),Math.Min(MinimumSize.Height,area.Height));
   int width=Math.Min(Width,area.Width),height=Math.Min(Height,area.Height);
   Bounds=new Rectangle(Math.Max(area.Left,Math.Min(Left,area.Right-width)),
    Math.Max(area.Top,Math.Min(Top,area.Bottom-height)),width,height);
  }
  protected override void OnLoad(EventArgs e){
   FitToWorkingArea(Screen.FromControl(this).WorkingArea);
   base.OnLoad(e);
  }
  public object AccessibilityReport(){
   Control[] ordered={adapters,find,televisions,tvIP,confirm,save,sound,start,stop,status,uninstall,log};
   var records=new List<Dictionary<string,object>>();
   bool named=true,tabOrder=true,allTabStops=true;
   for(int i=0;i<ordered.Length;i++){
    Control c=ordered[i];
    if(String.IsNullOrWhiteSpace(c.AccessibleName))named=false;
    if(c.TabIndex!=i)tabOrder=false;
    if(!c.TabStop)allTabStops=false;
    records.Add(new Dictionary<string,object>{
     {"name",c.AccessibleName},{"description",c.AccessibleDescription},
     {"role",c.AccessibilityObject.Role.ToString()},{"tabIndex",c.TabIndex},
     {"tabStop",c.TabStop},{"type",c.GetType().Name}
    });
   }
   return new {window=Text,allNamed=named,tabOrderValid=tabOrder,
    allTabStops=allTabStops,controlCount=records.Count,controls=records};
  }
  void AddLabel(string text,int x,int y,int w,int h,int pt=10,bool strong=false){
   var label=new Label{Left=x,Top=y,Width=w,Height=h,Text=text,
    Font=new Font("Segoe UI",pt,strong?FontStyle.Bold:FontStyle.Regular)};
   (strong?sectionLabels:bodyLabels).Add(label);
   Controls.Add(label);
  }
  static void Primary(Button b){b.Font=new Font("Segoe UI",10,FontStyle.Bold);}
  protected override void OnSystemColorsChanged(EventArgs e){
   base.OnSystemColorsChanged(e);
   if(sectionLabels!=null)ApplyPalette();
  }
  protected override void Dispose(bool disposing){
   if(disposing)Microsoft.Win32.SystemEvents.UserPreferenceChanged-=OnUserPreferenceChanged;
   base.Dispose(disposing);
  }
  void OnUserPreferenceChanged(object sender,Microsoft.Win32.UserPreferenceChangedEventArgs e){
   if(!IsHandleCreated||IsDisposed)return;
   // Read the contrast flag after Windows Forms has processed the notification.
   try{BeginInvoke(new Action(()=>{if(!IsDisposed)ApplyPalette();}));}
   catch(InvalidOperationException){/* Window closed during notification. */}
  }
  void ApplyPalette(){
   bool contrast=SystemInformation.HighContrast;
   BackColor=contrast?Color.FromArgb(SystemColors.Window.ToArgb()):Color.FromArgb(247,249,250);
   ForeColor=contrast?Color.FromArgb(SystemColors.WindowText.ToArgb()):Color.FromArgb(28,42,56);
   foreach(var label in sectionLabels)label.ForeColor=contrast?Color.FromArgb(SystemColors.WindowText.ToArgb()):Color.FromArgb(24,75,112);
   foreach(var label in bodyLabels)label.ForeColor=contrast?Color.FromArgb(SystemColors.WindowText.ToArgb()):Color.FromArgb(34,48,61);
   bar.BackColor=second.BackColor=contrast?Color.FromArgb(SystemColors.WindowText.ToArgb()):Color.Silver;
   foreach(var b in new[]{find,save,start}){
    // System rendering supplies the user's button, disabled and keyboard-focus colours.
    b.FlatStyle=contrast?FlatStyle.System:FlatStyle.Flat;
    b.BackColor=contrast?SystemColors.Control:Color.FromArgb(17,94,142);
    b.ForeColor=contrast?SystemColors.ControlText:Color.White;
    b.UseVisualStyleBackColor=contrast;
    b.FlatAppearance.BorderSize=contrast?1:0;
   }
   Invalidate(true);
  }
  void Log(string message){log.AppendText("\r\n"+DateTime.Now.ToString("HH:mm:ss")+"  "+message);}
  void Initialize(){
   initializing=true;
   try{
    previousSettingsHash=Engine.SettingsHash();
    var d=Engine.Parse(Engine.Run("doctor",null,false));
    var list=d["adapters"] as ArrayList;
    if(list!=null)foreach(object item in list){
     var map=item as Dictionary<string,object>;if(map==null)continue;
     adapters.Items.Add(new Adapter{Name=Engine.Field(map,"name"),IP=Engine.Field(map,"ip"),Mask=Engine.Field(map,"mask")});
    }
    // Multiple private NICs always require an explicit choice, never prefer Wi-Fi.
    if(adapters.Items.Count==1)adapters.SelectedIndex=0;
    if(File.Exists(Engine.Settings)){
     state.Text="Configuration already saved.";
     save.Enabled=false;confirm.Enabled=false;tvIP.ReadOnly=true;
     televisions.Enabled=true;
     try{
      var settings=Engine.Parse(File.ReadAllText(Engine.Settings,Encoding.UTF8));
      tvIP.Text=Engine.Field(settings["television"] as Dictionary<string,object>,"ip");
      var current=Engine.Parse(Engine.Run("validate",null,false));
      string ip=Engine.Field(current,"localIp");
      adapters.SelectedIndex=-1;
      for(int i=0;i<adapters.Items.Count;i++)
       if(((Adapter)adapters.Items[i]).IP==ip)adapters.SelectedIndex=i;
     }catch{
      adapters.SelectedIndex=-1;editingSetup=true;start.Enabled=false;
      state.Text="Saved network unavailable. Choose the network and find your TV again.";
      Log(state.Text);
     }
    }else if(adapters.Items.Count==1){
     state.Text="Ready to find TVs...";
     BeginInvoke(new Action(async ()=>await FindTVs(false)));
    }else if(adapters.Items.Count>1){
     state.Text="Choose your PC network, then Find TVs.";
    }else{state.Text="Connect your PC to a local network, then retry.";find.Enabled=false;}
    Status();
   }catch(Exception ex){Log("Setup check: "+ex.Message);start.Enabled=false;save.Enabled=false;}
   finally{initializing=false;}
  }
  internal async Task FindTVs(bool userInitiated,Func<string,Task<string>> discover=null){
   var selected=adapters.SelectedItem as Adapter;
   if(scanning||commandBusy||!setupIdle)return;
   if(selected==null){state.Text="Choose a PC network first.";return;}
   bool handOffFocus=userInitiated&&currentKeyboardFocus()==find;
   // Keep the search button focusable while busy. The scanning guard prevents
   // re-entry, and the completion handoff must not interrupt someone who tabs away.
   scanning=true;editingSetup=true;start.Enabled=false;adapters.Enabled=false;televisions.Enabled=false;
   televisions.Items.Clear();tvIP.Text="Searching...";confirm.Checked=false;
   confirm.Enabled=false;save.Enabled=false;SetDiscoveryStatus("Searching TVs on your Wi-Fi...");
   try{
    var data=new Dictionary<string,object>{{"adapterName",selected.Name},{"localIp",selected.IP}};
    string input=new JavaScriptSerializer().Serialize(data);
    string raw=discover==null?await Task.Run(()=>Engine.Run("discover",input,false)):await discover(input);
    if(Disposing||IsDisposed)return;
    if(adapters.SelectedItem!=selected){SetDiscoveryStatus("Network changed. Scan again.");return;}
    var reply=Engine.Parse(raw);
    var warnings=reply.ContainsKey("warnings")?reply["warnings"] as ArrayList:null;
    if(warnings!=null)foreach(object warning in warnings)Log(Convert.ToString(warning));
    var rows=reply.ContainsKey("devices")?reply["devices"] as ArrayList:null;
    if(rows!=null)foreach(object value in rows){
     var device=value as Dictionary<string,object>;if(device==null)continue;
     if(device.ContainsKey("found")&&device["found"] is bool&&!(bool)device["found"])continue;
     string address=Engine.Field(device,"ip");
     IPAddress parsed;
     if(!IPAddress.TryParse(address,out parsed)||parsed.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork)continue;
     televisions.Items.Add(new FoundTV{IP=address,Name=Engine.Field(device,"name"),
      Brand=Engine.Field(device,"brand"),Kind=Engine.Field(device,"kind")});
    }
    int count=televisions.Items.Count;
    SetDiscoveryStatus(count==0?"No TVs found. Shift+Tab to try Find TVs again.":
     count==1?"1 device found. Use the arrow keys to choose.":count+" devices found. Use the arrow keys to choose.");
    if(televisions.Items.Count==0)Log("No TV announced itself; some networks block discovery even when TVs are online.");
    else Log("Found "+televisions.Items.Count+" TV/receiver device(s). Select from the list.");
   }catch(Exception ex){
    if(!Disposing&&!IsDisposed){
     SetDiscoveryStatus("TV discovery unavailable. Shift+Tab to retry.");
     Log("Find TVs: "+ex.Message);
    }
   }finally{
    scanning=false;
    if(!Disposing&&!IsDisposed){
     tvIP.Text="Select a TV above";
     find.Enabled=setupIdle&&adapters.Items.Count>0;adapters.Enabled=setupIdle;televisions.Enabled=setupIdle;
     if(handOffFocus&&currentKeyboardFocus()==find&&televisions.Enabled)moveKeyboardFocus(televisions);
    }
   }
  }
  void SetDiscoveryStatus(string message){
   state.Text=message;
   // A real focus event exposes the outcome to readers which ignore label changes.
   // Keep the result discoverable by tabbing even when focus is elsewhere.
   televisions.AccessibleName=TvListName+". "+message;
  }
  void SelectTV(){
   if(scanning||commandBusy)return;
   editingSetup=true;start.Enabled=false;
   var chosen=televisions.SelectedItem as FoundTV;
   confirm.Checked=false;
   confirm.Enabled=chosen!=null&&chosen.IsLG&&setupIdle&&!commandBusy;
   save.Enabled=false;
   tvIP.Text=chosen==null?"Select a TV above":chosen.IP;
   if(chosen==null)return;
   state.Text=chosen.IsLG?"LG found. Confirm and Save.":"Found; desktop viewing is not supported for "+chosen.Brand+".";
   if(!chosen.IsLG)Log("This TV is discoverable; desktop viewing currently supports only tested LG webOS.");
  }
  async void Save(){
   if(commandBusy||scanning||!setupIdle)return;
   var a=adapters.SelectedItem as Adapter;
   var chosen=televisions.SelectedItem as FoundTV;
   if(a==null||chosen==null||!chosen.IsLG||chosen.IP!=tvIP.Text){
    Log("Select an LG webOS TV from the Find TVs results first.");return;
   }
   if(!confirm.Checked){Log("Confirm this is your own television before saving.");return;}
   if(previousSettingsHash!=null&&MessageBox.Show(this,
    "Use "+chosen.Name+" ("+chosen.IP+") on "+a.Name+"?\r\nIf this changes your saved setup, the previous settings will be backed up. Nothing starts streaming until you press Start.",
    "Confirm saved TV selection",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   commandBusy=true;start.Enabled=false;find.Enabled=false;adapters.Enabled=false;televisions.Enabled=false;save.Enabled=false;
   try{
    var data=new Dictionary<string,object>{{"adapterName",a.Name},{"localIp",a.IP},
     {"tvIp",chosen.IP},{"nodeExe",Engine.Node},{"ffmpegExe",Engine.Ffmpeg}};
    if(previousSettingsHash!=null)data.Add("previousHash",previousSettingsHash);
    string input=new JavaScriptSerializer().Serialize(data);
    var result=Engine.Parse(await Task.Run(()=>Engine.Run("save",input,false)));
    previousSettingsHash=Engine.SettingsHash();editingSetup=false;
    state.Text="TV setup saved.";confirm.Checked=false;confirm.Enabled=false;
    if(!String.IsNullOrWhiteSpace(Engine.Field(result,"backup")))Log("Previous settings backed up: "+Engine.Field(result,"backup"));
    Log("LG TV selected. Press Start, then approve the connection on your TV using its remote. Only OLED55CX6LA is currently supported.");
   }catch(Exception ex){Log("Setup refused: "+ex.Message);}
   finally{commandBusy=false;Status();}
  }
  async void StartTV(){
   if(commandBusy||scanning||editingSetup)return;
   if(!File.Exists(Engine.Settings)){Log("Select and save your LG TV first.");return;}
   string s="Open the Windows desktop stream on your selected LG TV?\r\n"+
     (sound.Checked?"TV audio will be enabled. Allow this app to register its per-user audio restoration task? It runs only on demand, with no automatic startup.":"TV audio will stay disabled.")+
     "\r\nWindows mouse control will remain OFF until you enable it on the TV.";
   if(MessageBox.Show(this,s,"Confirm TV start",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
   commandBusy=true;start.Enabled=false;
   find.Enabled=false;adapters.Enabled=false;televisions.Enabled=false;confirm.Enabled=false;save.Enabled=false;
   bool audio=sound.Checked;
   try{
      await Task.Run(()=>Engine.Run("validate",null,false));
      if(audio){
       state.Text="Preparing laptop audio restoration. Please wait...";
       Log("Preparing audio safety. This can take up to a minute on first use.");
       await Task.Run(()=>Engine.Run("prepare-audio",null,true));
      }
      Log(await Task.Run(()=>Engine.Run("start",null,audio)));
      presentationTries=0;presentationBusy=false;presentationPoll.Start();
    }
   catch(Exception ex){Log("Start refused: "+ex.Message);}
   finally{commandBusy=false;Status();}
  }
  async void StopTV(){
   if(commandBusy)return;
   if(MessageBox.Show(this,"Stop this TV stream only?","Confirm stop",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
       presentationPoll.Stop();
    commandBusy=true;
    find.Enabled=false;adapters.Enabled=false;televisions.Enabled=false;confirm.Enabled=false;save.Enabled=false;
    try{await StopAndWait();}catch(Exception ex){Log("Stop needs attention: "+ex.Message);}
    finally{commandBusy=false;Status();}
  }
  async Task StopAndWait(){
   presentationPoll.Stop();start.Enabled=false;stop.Enabled=false;
   state.Text="Stopping TV and restoring laptop sound. Please wait...";
   Log("Stopping this session. Pairing/startup may take a moment to finish.");
   await Task.Run(()=>Engine.Run("stop",null,false));
   await Engine.WaitUntilStopped(async()=>Engine.Parse(await Task.Run(()=>Engine.Run("status",null,false))),
    ()=>Task.Delay(1000),65);
   Log("TV session stopped. No laptop audio restoration is pending.");
  }
  async void CloseSafely(){
   if(commandBusy){Log("Please wait for the current action to finish. Controls stay available.");return;}
   commandBusy=true;
   try{
    string runtime=Path.Combine(Engine.Root,"tv-reliability-v0.5");
    if(!File.Exists(Path.Combine(runtime,"runtime","state.json"))&&
      !File.Exists(Path.Combine(runtime,"viewer","runtime","speaker-route.json"))){allowClose=true;Close();return;}
    var current=Engine.Parse(await Task.Run(()=>Engine.Run("status",null,false)));
    if(!Engine.ReadyToClose(current)){
     if(MessageBox.Show(this,"Stop the TV stream and restore laptop sound before closing? Choose No to keep the controls open. You can minimise this window to keep watching.",
      "Close TV controls",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
     await StopAndWait();
    }
    allowClose=true;Close();
   }catch(Exception ex){Log("Controls kept open: "+ex.Message);}
   finally{commandBusy=false;if(!IsDisposed)Status();}
  }
     // Presentation only: after receiver and source are confirmed ready, minimise
   // this controls window. Never launch or manipulate another Windows app.
   void ProbeDesktopReady(){
    if(presentationBusy||!presentationPoll.Enabled)return;
    presentationBusy=true;
    ThreadPool.QueueUserWorkItem(delegate{
      bool connected=false;
      try{
        var data=Engine.Parse(Engine.Run("status",null,false));
        connected=data.ContainsKey("receiverConfirmed")&&data["receiverConfirmed"] is bool&&(bool)data["receiverConfirmed"];
      }catch{}
      if(IsDisposed||!IsHandleCreated)return;
      try{BeginInvoke((Action)delegate{
        presentationBusy=false;
        if(!presentationPoll.Enabled)return;
        presentationTries++;
        if(connected){
          presentationPoll.Stop();
          WindowState=FormWindowState.Minimized;
        }else if(presentationTries>=15){
          presentationPoll.Stop();
          Log("TV connection is not yet confirmed; controls remain available.");
        }
      });}catch(InvalidOperationException){}
    });
   }
  bool statusBusy;string lastStatus="";
  async void Status(){
   if(statusBusy||commandBusy||IsDisposed)return;
   statusBusy=true;
   try{
    var d=Engine.Parse(await Task.Run(()=>Engine.Run("status",null,false)));
    if(IsDisposed||commandBusy)return;
    string mode=Engine.Field(d,"state"),message=Engine.Field(d,"message");
    bool idle=mode=="not-started"||mode=="stopped"||mode=="stale";
    bool audioPending=d.ContainsKey("audioPending")&&d["audioPending"] is bool&&(bool)d["audioPending"];
    setupIdle=Engine.ReadyToClose(d);
    adapters.Enabled=setupIdle&&!scanning;find.Enabled=setupIdle&&adapters.Items.Count>0;
    televisions.Enabled=setupIdle&&!scanning;
    var chosen=televisions.SelectedItem as FoundTV;
    confirm.Enabled=editingSetup&&setupIdle&&!scanning&&chosen!=null&&chosen.IsLG;
    save.Enabled=confirm.Enabled&&confirm.Checked;
    start.Enabled=!editingSetup&&!scanning&&idle&&(!audioPending||mode=="stale")&&File.Exists(Engine.Settings);
    stop.Enabled=!idle||audioPending;
    if(!editingSetup&&!scanning||!idle)state.Text=message;
    if(message!=lastStatus){Log(message);lastStatus=message;}
   }catch(Exception ex){if(!IsDisposed){start.Enabled=false;stop.Enabled=true;Log("Status: "+ex.Message);}}
   finally{statusBusy=false;}
  }
  async void Uninstall(){
   if(commandBusy||scanning){Log("Wait for the current action to finish before uninstalling.");return;}
   var target=Path.Combine(Engine.Root,"ImAccessibility-Uninstall.exe");
   if(!File.Exists(target)){Log("Uninstaller missing.");return;}
   if(MessageBox.Show(this,"Stop this TV stream, restore laptop sound and open the uninstaller? Your saved TV settings will be kept.",
     "Uninstall",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   commandBusy=true;
   try{
    await StopAndWait();
    Process.Start(new ProcessStartInfo(target,"--from-app "+Process.GetCurrentProcess().Id){UseShellExecute=true});allowClose=true;Close();
   }catch(Exception ex){Log("Uninstall not started: "+ex.Message);}
   finally{commandBusy=false;if(!IsDisposed)Status();}
  }
 }
 static class Program{
  [STAThread] static void Main(string[] args){
   if(args.Length==0&&ImAccessibilitySafety.InstallSafety.UpdateInProgress(Engine.Root)){
    MessageBox.Show("An update is in progress. Open I'm-accessibility when it finishes.","Update in progress",MessageBoxButtons.OK,MessageBoxIcon.Information);return;
   }
   if(args.Length>0&&args[0]=="--audio-guardian"){
    Environment.ExitCode=args.Length==1?Engine.RunAudioGuardian():2;return;
   }
   if(args.Length==2&&args[0]=="--accessibility-selftest"){
    try{
     using(var window=new MainWindow()){
      File.WriteAllText(args[1],new JavaScriptSerializer().Serialize(window.AccessibilityReport()),Encoding.UTF8);
     }
    }catch(Exception ex){File.WriteAllText(args[1],"{\"error\":"+new JavaScriptSerializer().Serialize(ex.Message)+"}",Encoding.UTF8);}
    return;
   }
   if(args.Length==2&&args[0]=="--selftest"){
    try{File.WriteAllText(args[1],new JavaScriptSerializer().Serialize(new{
     app="ImAccessibility Desktop",node=File.Exists(Engine.Node),ffmpeg=File.Exists(Engine.Ffmpeg),
     bridge=File.Exists(Engine.Bridge),settingsPresent=File.Exists(Engine.Settings)
    }),Encoding.UTF8);}catch{}return;
   }
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   Application.Run(new MainWindow());
  }
 }
}
