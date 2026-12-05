using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Reflection;
using ImAccessibilityDesktop;

// The real form and async completion path, with no engine process, LAN or settings.
static class DiscoveryFocusHarness {
 static T Field<T>(MainWindow window,string name){
  return (T)typeof(MainWindow).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(window);
 }
 static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
 static string ResultName(ListBox results){
  // WinForms on Windows must expose the name through the accessible object.
  // Mono's Linux accessibility backend does not mirror that Windows provider.
  return (Environment.OSVersion.Platform==PlatformID.Win32NT?
   results.AccessibilityObject.Name:results.AccessibleName)??"";
 }
 static void Finish(Task scan){
  for(int i=0;i<500&&!scan.IsCompleted;i++){Application.DoEvents();Thread.Sleep(10);}
  Require(scan.IsCompleted,"Discovery did not complete");
  scan.GetAwaiter().GetResult();Application.DoEvents();
 }
 const string found="{\"devices\":[{\"ip\":\"192.0.2.10\",\"name\":\"Fixture LG\",\"brand\":\"LG\"}]}";
 [STAThread] static void Main(){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  Control focused=null;
  using(var window=new MainWindow(false,()=>focused,control=>focused=control)){
   var networks=Field<ComboBox>(window,"adapters");
   var find=Field<Button>(window,"find");
   var results=Field<ListBox>(window,"televisions");
   var address=Field<TextBox>(window,"tvIP");
   var status=Field<Label>(window,"state");
   var log=Field<TextBox>(window,"log");
   networks.Items.Add(new Adapter{Name="Fixture",IP="192.0.2.2",Mask="255.255.255.0"});
   networks.SelectedIndex=0;
   window.CreateControl();
   focused=find;
   var pending=new TaskCompletionSource<string>();
   var scan=window.FindTVs(true,input=>pending.Task);
   Require(focused==find&&find.Enabled&&!results.Enabled,"Scan lost trigger focus or exposed incomplete results");
   int repeats=0;
   Finish(window.FindTVs(true,input=>{repeats++;return Task.FromResult(found);}));
   Require(repeats==0,"Repeated activation started another scan");
   pending.SetResult(found);Finish(scan);
   Require(focused==results,"Completed search did not focus results");
   Require(ResultName(results).Contains("1 device found"),"Count absent from result accessibility name");
   Require(results.Items.Count==1&&results.SelectedIndex==-1,"Discovery selected a TV without approval");
   Require(!Field<Button>(window,"save").Enabled&&!Field<Button>(window,"start").Enabled,"Discovery enabled save or streaming");
   focused=find;
   Finish(window.FindTVs(true,input=>Task.FromResult("{\"devices\":[]}")));
   Require(focused==results&&results.Items.Count==0&&ResultName(results).Contains("No TVs found"),"Empty search outcome is not reachable/readable");
   Require(find.TabIndex+1==results.TabIndex,"Find TVs is not before the result list");
   focused=find;
   Finish(window.FindTVs(true,input=>{throw new InvalidOperationException("fixture failure");}));
   Require(focused==results&&ResultName(results).Contains("TV discovery unavailable"),"Failed search outcome is not reachable/readable");
   Require(address.Text=="Select a TV above"&&log.Text.Contains("fixture failure"),"Failure left a busy state or hid diagnostics");
   focused=find;
   pending=new TaskCompletionSource<string>();scan=window.FindTVs(true,input=>pending.Task);
   focused=log;
   pending.SetResult(found);Finish(scan);
   Require(focused==log&&status.Text.Contains("1 device found"),"Completion stole focus or lost the result");
   focused=find;
   Finish(window.FindTVs(false,input=>Task.FromResult(found)));
   Require(focused==find&&ResultName(results).Contains("1 device found"),"Automatic discovery stole focus or hid its outcome");
  }
  Console.WriteLine("PASS discovery focuses and names results; empty, failure, retry and no focus theft");
 }
}
