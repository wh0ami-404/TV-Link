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
class Tray:ApplicationContext {

 class Config {
  public string pc {get;set;}
  public string tv {get;set;}
  public int port {get;set;}
  public int upstream {get;set;}
 }
 static string ip,tv,node;
 static int port,upstream;
 static bool Private(string s){
  System.Net.IPAddress address;
  if(!System.Net.IPAddress.TryParse(s,out address)||s!=address.ToString())return false;
  var b=address.GetAddressBytes();
  return b.Length==4 && (b[0]==10 || (b[0]==192&&b[1]==168) || (b[0]==172&&b[1]>=16&&b[1]<=31));
 }
 static void LoadSettings(){
  var json=File.ReadAllText(Path.Combine(root,"config.json"));
  var c=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Config>(json);
  ip=c.pc;tv=c.tv;port=c.port;upstream=c.upstream;
  if(!Private(ip)||!Private(tv)||ip==tv||port<1||port>65535||upstream<1||upstream>65535)
   throw new Exception("Check pc, tv, port and upstream in config.json.");
  node=Environment.GetEnvironmentVariable("PATH").Split(';').Where(Path.IsPathRooted)
    .Select(d=>Path.Combine(d,"node.exe")).FirstOrDefault(File.Exists);
  if(node==null)throw new Exception("Node.js is missing from PATH.");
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
 void Find(){
  child=null;
  foreach(Process p in Process.GetProcessesByName("node")){if(Own(p)){child=p;return;}p.Dispose();}
 }
 void Stop(){
  if(child!=null&&!child.HasExited){
   if(!Own(child))throw new Exception("Не удалось подтвердить процесс TV Link.");
   child.Kill();child.WaitForExit(2000);child.Dispose();child=null;
  }
 }
 void Alert(string s){icon.ShowBalloonTip(4500,"TV Link",s,ToolTipIcon.Info);}
 void Tick(){
  try{
   var net=IPGlobalProperties.GetIPGlobalProperties();
   var ports=net.GetActiveTcpListeners();
   bool available=ports.Any(x=>x.Port==upstream&&x.Address.ToString()=="127.0.0.1");
   bool listening=ports.Any(x=>x.Port==port&&x.Address.ToString()==ip);
   bool home=NetworkInterface.GetAllNetworkInterfaces().Any(a=>a.OperationalStatus==OperationalStatus.Up&&a.GetIPProperties().UnicastAddresses.Any(u=>u.Address.ToString()==ip));
   if(child!=null&&child.HasExited){child.Dispose();child=null;}
   if(enabled&&home&&available&&!listening&&child==null&&DateTime.Now>=retry){
    retry=DateTime.Now.AddSeconds(12);
    child=Process.Start(new ProcessStartInfo(node,"\""+script+"\""){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true});
   }
   bool connected=listening&&net.GetActiveTcpConnections().Any(x=>x.LocalEndPoint.Port==port&&x.RemoteEndPoint.Address.ToString()==tv&&x.State==TcpState.Established);
   state.Text=!enabled?"TV Link выключен":!home?"Проверь IP компьютера":listening?(child==null?"Порт занят":"TV Link запущен"):available?"Запуск TV Link…":"Ожидание прокси";
   vpn.Text=available?"Прокси · порт доступен":"Прокси · нет подключения";
   screen.Text=connected?"Samsung · есть соединение":"Samsung · нет сеанса через ПК";
   toggle.Text=enabled?"Остановить TV Link":"Включить TV Link";
   icon.Icon=!enabled?off:available&&listening&&child!=null?good:wait;
   icon.Text="TV Link · "+state.Text;
  }catch(Exception e){state.Text="Ошибка запуска";icon.Icon=wait;icon.Text=e.Message.Substring(0,Math.Min(60,e.Message.Length));}
 }
 void Show(){Tick();menu.Show(Cursor.Position);}
 Tray(EventWaitHandle signal,bool auto){
  wake=signal;Find();
  menu.Font=new Font("Segoe UI",10);menu.ShowImageMargin=false;
  state.Font=new Font(menu.Font,FontStyle.Bold);
  menu.Items.AddRange(new ToolStripItem[]{state,vpn,screen,new ToolStripSeparator(),toggle});
  toggle.Click+=(s,e)=>{try{if(enabled)Stop();enabled=!enabled;retry=DateTime.MinValue;Tick();}catch(Exception ex){Alert(ex.Message);}};
  menu.Items.Add("Папка автозагрузки",null,(s,e)=>Process.Start("explorer.exe","shell:startup"));
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("Остановить и выйти",null,(s,e)=>{try{Stop();icon.Visible=false;ExitThread();}catch(Exception ex){Alert(ex.Message);}});
  menu.Opening+=(s,e)=>Tick();
  icon.Icon=wait;icon.ContextMenuStrip=menu;icon.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Show();};icon.Visible=true;
  timer.Interval=2500;timer.Tick+=(s,e)=>{if(wake.WaitOne(0))Show();else Tick();};timer.Start();Tick();
  if(!auto)Alert("Нажми на значок с треугольником, чтобы открыть меню.");
 }
 [STAThread]static void Main(string[] args){
  try{LoadSettings();}catch(Exception ex){if(args.Contains("--check")){Environment.ExitCode=1;return;}MessageBox.Show(ex.Message,"TV Link");return;}
  if(args.Contains("--check"))return;
  bool fresh;using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\TVLinkOpenMenu",out fresh)){
   if(!fresh){if(!args.Contains("--auto"))signal.Set();return;}
   Application.EnableVisualStyles();Application.Run(new Tray(signal,args.Contains("--auto")));
  }
 }
}
