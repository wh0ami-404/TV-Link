using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Threading;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
partial class Tray:ApplicationContext {

 class Config {
  public string fingerprint {get;set;}
  public string pc {get;set;}
  public string tv {get;set;}
  public int port {get;set;}
  public int secondaryPort {get;set;}
  public int upstream {get;set;}
 }
 static bool paired;
 static string ip,tv,node;
 static int port,upstream,secondaryPort;
 static bool Private(string s){
  System.Net.IPAddress address;
  if(!System.Net.IPAddress.TryParse(s,out address)||s!=address.ToString())return false;
  var b=address.GetAddressBytes();
  return b.Length==4 && (b[0]==10 || (b[0]==192&&b[1]==168) || (b[0]==172&&b[1]>=16&&b[1]<=31));
 }
 static void LoadSettings(){
  var json=File.ReadAllText(Path.Combine(root,"config.json"));
  var c=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Config>(json);
  paired=c.fingerprint!=null;
  if(paired&&!System.Text.RegularExpressions.Regex.IsMatch(c.fingerprint,"^[0-9a-f]{64}$"))throw new Exception("Invalid TV ID");
  secondaryPort=c.secondaryPort;ip=c.pc;tv=c.tv;port=c.port;upstream=c.upstream;
  if(!Private(ip)||!Private(tv)||ip==tv||port<1||port>65535||upstream<1||upstream>65535||secondaryPort<0||secondaryPort>65535||secondaryPort==port)
   throw new Exception("Check pc, tv, port and upstream in config.json.");
  node=Runtime();
  if(node==null)throw new Exception(L("Не найден Node.js. Распакуйте весь архив.","Node.js missing. Extract the entire ZIP."));
 }
 static string Runtime(){
  string bundled=Path.Combine(root,"node.exe");
  if(File.Exists(bundled))return bundled;
  return Environment.GetEnvironmentVariable("PATH").Split(';').Where(Path.IsPathRooted)
    .Select(d=>Path.Combine(d,"node.exe")).FirstOrDefault(File.Exists);

 }
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory,script=Path.Combine(root,"tv-link.cjs");
 readonly NotifyIcon icon=new NotifyIcon();
 readonly ContextMenuStrip menu=new ContextMenuStrip();
 readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 readonly ToolStripMenuItem state=new ToolStripMenuItem(),vpn=new ToolStripMenuItem(),screen=new ToolStripMenuItem(),toggle=new ToolStripMenuItem();
 bool enabled=true;
 Process child;
 DateTime retry=DateTime.MinValue;
 EventWaitHandle wake;

 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
 static Icon Draw(Color c){
  using(var b=new Bitmap(32,32))using(var g=Graphics.FromImage(b))using(var fill=new SolidBrush(c)){
   g.Clear(Color.FromArgb(16,25,40));g.FillPolygon(fill,new Point[]{new Point(9,5),new Point(26,16),new Point(9,27)});
   var h=b.GetHicon();var ico=(Icon)Icon.FromHandle(h).Clone();DestroyIcon(h);return ico;
  }
 }
 Icon good=Draw(Color.Turquoise),wait=Draw(Color.Gold),off=Draw(Color.Gray);
 static bool Own(Process p){
  try{
   if(p.HasExited||!String.Equals(p.MainModule.FileName,node,StringComparison.OrdinalIgnoreCase))return false;
   using(var q=new ManagementObject("Win32_Process.Handle='"+p.Id+"'")){
    string cmd=((string)q["CommandLine"]).Trim();
    return cmd=="\""+node+"\" \""+script+"\"";
   }
  }catch{return false;}
 }
 static bool IsOwnRelay(){
  foreach(var p in Process.GetProcessesByName("node"))using(p){if(Own(p))return true;}
  return false;
 }
 void Find(){
  child=null;
  foreach(Process p in Process.GetProcessesByName("node")){if(Own(p)){child=p;return;}p.Dispose();}
 }
 void Stop(){
  if(child!=null&&!child.HasExited){
   if(!Own(child))throw new Exception(L("Не удалось подтвердить процесс TV Link.","Cannot verify TV Link process."));
   child.Kill();child.WaitForExit(2000);child.Dispose();child=null;
  }
 }
 void Alert(string s){icon.ShowBalloonTip(4500,"TV Link",s,ToolTipIcon.Info);}
 // A wildcard listener may also accept local IPv4 connections. This is not a VPN health check.
 static bool ProxyListener(System.Net.IPEndPoint[] ports,int number){
  return ports.Any(x=>x.Port==number && (x.Address.Equals(System.Net.IPAddress.Loopback)||x.Address.Equals(System.Net.IPAddress.Any)||x.Address.Equals(System.Net.IPAddress.IPv6Any)));
 }
 void Tick(){
  try{
   var net=IPGlobalProperties.GetIPGlobalProperties();
   var ports=net.GetActiveTcpListeners();
   bool available=ProxyListener(ports,upstream);
   bool listening=ports.Any(x=>x.Port==port&&x.Address.ToString()==ip);
   bool home=NetworkInterface.GetAllNetworkInterfaces().Any(a=>a.OperationalStatus==OperationalStatus.Up&&a.GetIPProperties().UnicastAddresses.Any(u=>u.Address.ToString()==ip));
   if(child!=null&&child.HasExited){child.Dispose();child=null;}
   if(enabled&&home&&available&&!listening&&child==null&&DateTime.Now>=retry){
    retry=DateTime.Now.AddSeconds(12);
    child=Process.Start(new ProcessStartInfo(node,"\""+script+"\""){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true});
   }
   bool connected=child!=null&&listening&&net.GetActiveTcpConnections().Any(x=>(x.LocalEndPoint.Port==port||x.LocalEndPoint.Port==secondaryPort)&&x.LocalEndPoint.Address.ToString()==ip&&(paired||x.RemoteEndPoint.Address.ToString()==tv)&&x.State==TcpState.Established);
   state.Text=!enabled?L("TV Link выключен","TV Link disabled"):!home?L("Проверь IP компьютера","Check PC address"):listening?(child==null?L("Порт занят","Port in use"):L("TV Link запущен","TV Link running")):available?L("Запуск TV Link…","Starting TV Link…"):L("Ожидание прокси","Waiting for proxy");
   vpn.Text=available?L("Прокси · порт доступен","Proxy · port open"):L("Прокси · нет подключения","Proxy · unavailable");
   screen.Text=connected?L("Samsung · есть соединение","Samsung · connected"):L("Samsung · нет сеанса через ПК","Samsung · no PC session");
   toggle.Text=enabled?L("Остановить TV Link","Stop TV Link"):L("Включить TV Link","Start TV Link");
   icon.Icon=!enabled?off:available&&listening&&child!=null?good:wait;
   icon.Text="TV Link · "+state.Text;
  }catch(Exception e){state.Text=L("Ошибка запуска","Startup failed");icon.Icon=wait;icon.Text=e.Message.Substring(0,Math.Min(60,e.Message.Length));}
 }
 bool configuring;
 void Configure(){
  if(configuring)return;
  configuring=true;
  timer.Stop();
  try{if(Setup()){Stop();LoadSettings();retry=DateTime.MinValue;Tick();}}
  catch(Exception ex){Alert(ex.Message);}finally{configuring=false;timer.Start();}
 }
 Tray(EventWaitHandle signal,bool auto){
  wake=signal;Find();
  menu.Font=new Font("Segoe UI",10);menu.ShowImageMargin=false;
  state.Font=new Font(menu.Font,FontStyle.Bold);
  menu.Items.AddRange(new ToolStripItem[]{state,vpn,screen,new ToolStripSeparator(),toggle});
  toggle.Click+=(s,e)=>{try{if(enabled)Stop();enabled=!enabled;retry=DateTime.MinValue;Tick();}catch(Exception ex){Alert(ex.Message);}};
  menu.Items.Add(L("Настроить подключение","Connection settings"),null,(s,e)=>Configure());
  string guide=Path.Combine(root,"TV-Link-RU.html");
  if(ru&&File.Exists(guide))menu.Items.Add("Инструкция и помощь",null,(s,e)=>{try{Process.Start(new ProcessStartInfo(guide){UseShellExecute=true});}catch(Exception ex){Alert(ex.Message);}});
  menu.Items.Add(L("Папка автозагрузки","Open startup folder"),null,(s,e)=>Process.Start("explorer.exe","shell:startup"));
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add(L("Остановить и выйти","Stop and quit"),null,(s,e)=>{try{Stop();icon.Visible=false;ExitThread();}catch(Exception ex){Alert(ex.Message);}});
  menu.Opening+=(s,e)=>Tick();
  icon.Icon=wait;icon.ContextMenuStrip=menu;icon.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Configure();};icon.Visible=true;
  timer.Interval=400;int frame=0;timer.Tick+=(s,e)=>{if(wake.WaitOne(0))Configure();else if(++frame%6==0)Tick();};timer.Start();Tick();
  if(!auto)wake.Set();
 }
 [STAThread]static void Main(string[] args){
  Application.EnableVisualStyles();
  if(args.Contains("--check")){try{LoadSettings();}catch{Environment.ExitCode=1;}return;}
  bool fresh;using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\TVLinkBetaOpenMenu",out fresh)){
   if(!fresh){if(!args.Contains("--auto"))signal.Set();return;}
   try{
    try{LoadSettings();}catch{if(!Setup())return;LoadSettings();args=new[]{"--auto"};}
   }catch(Exception ex){MessageBox.Show(ex.Message,"TV Link");return;}
   using(var tray=new Tray(signal,args.Contains("--auto"))){
    try{Application.Run(tray);}finally{
     tray.timer.Dispose();tray.icon.Visible=false;tray.icon.Dispose();tray.menu.Dispose();
     tray.good.Dispose();tray.wait.Dispose();tray.off.Dispose();
    }
   }
  }
 }
}
