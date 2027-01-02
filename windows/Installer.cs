using System;
using System.IO;
using System.Net;
using System.IO.Compression;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;

partial class Tray {
 const string cliUrl="https://github.com/Apps2Samsung/Apps2Samsung/releases/download/v3.3.1/Apps2Samsung.Cli-v3.3.1-win-x64.zip";
 const string zipHash="286fc1fcd3c82a3f39a0cff90c5699818300add981bbc44b77e2d1a04289b351";
 const string exeHash="26f62f8e7022c8bc0ac826922c4e602e1f9a108e773e2a01466f80eebd4a01fd";
 const string widgetHash="334e5f5c9c819825874a5ea8df3c9c7b18237e73158feb7d589e62b045e3e26e";
 static bool Matches(string path,string expected){
  if(!File.Exists(path))return false;
  using(var stream=File.OpenRead(path))using(var sha=SHA256.Create())
   return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant()==expected;
 }
 static string GetInstaller(){
  string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TVLink","Apps2Samsung-3.3.1");
  Directory.CreateDirectory(dir);
  string exe=Path.Combine(dir,"apps2samsung-cli.exe");
  if(Matches(exe,exeHash))return exe;
  string tmp=Path.Combine(dir,Guid.NewGuid().ToString("N"));
  try{
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   using(var web=new WebClient()){
    web.Headers[HttpRequestHeader.UserAgent]="TV-Link-Windows";
    web.DownloadFile(cliUrl,tmp+".zip");
   }
   if(!Matches(tmp+".zip",zipHash))throw new InvalidDataException();
   using(var z=ZipFile.OpenRead(tmp+".zip")){
    var entry=z.GetEntry("apps2samsung-cli.exe");
    if(entry==null||entry.Length!=83517889)throw new InvalidDataException();
    entry.ExtractToFile(tmp);
   }
   if(!Matches(tmp,exeHash))throw new InvalidDataException();
   if(File.Exists(exe))File.Replace(tmp,exe,null);else File.Move(tmp,exe);
   return exe;
  }finally{File.Delete(tmp+".zip");File.Delete(tmp);}
 }
 class AppInfo { public string appId {get;set;} public string version {get;set;} }
 class Inventory { public bool ok {get;set;} public AppInfo[] apps {get;set;} }
 static string RunInstaller(string exe,string action,string pcIP,string tvIP){
  if(!Private(pcIP)||!Private(tvIP)||pcIP==tvIP||!Matches(exe,exeHash))throw new InvalidDataException();
  var start=new ProcessStartInfo(exe,action+" --tv "+tvIP+" --local-ip "+pcIP+" --json --quiet"){
   WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,CreateNoWindow=true,
   RedirectStandardOutput=true,RedirectStandardError=true
  };
  using(var p=Process.Start(start)){
   var output=p.StandardOutput.ReadToEndAsync();
   var errors=p.StandardError.ReadToEndAsync();
   if(!p.WaitForExit(action=="installed"?45000:420000)){
    if(!p.HasExited)p.Kill();
    throw new TimeoutException();
   }
   Task.WaitAll(output,errors);
   if(p.ExitCode!=0)throw new InvalidOperationException();
   return output.Result;
  }
 }
 static bool Present(string exe,string a,string b){
  var inventory=new JavaScriptSerializer().Deserialize<Inventory>(RunInstaller(exe,"installed",a,b));
  if(inventory==null||!inventory.ok||inventory.apps==null)throw new InvalidOperationException();
  return inventory.apps.Any(app=>app.appId=="TVLinkOpen.TVLink");
 }
 static string Widget(){
  string path=Path.Combine(root,"TVLink.wgt");
  if(!File.Exists(path)&&Path.GetFileName(Path.GetDirectoryName(path))=="windows")path=Path.GetFullPath(Path.Combine(root,"..","dist","TVLink.wgt"));
  if(!Matches(path,widgetHash))throw new InvalidDataException();
  return path;
 }
 static void Installation(Form owner,string a,string b){
  using(var dlg=new Form()){
   dlg.Text="TV Link";dlg.Font=owner.Font;dlg.BackColor=owner.BackColor;dlg.ForeColor=owner.ForeColor;
   dlg.FormBorderStyle=FormBorderStyle.FixedDialog;dlg.MinimizeBox=false;dlg.MaximizeBox=false;
   dlg.StartPosition=FormStartPosition.CenterParent;dlg.ClientSize=new Size(575,482);
   dlg.AutoScaleDimensions=new SizeF(96,96);dlg.AutoScaleMode=AutoScaleMode.Dpi;
   Caption(dlg,L("Установка на Samsung","Install on Samsung"),24,16,525,44,18,owner.ForeColor,true);
   Caption(dlg,L("1. На ТВ откройте «Приложения» → «Настройки приложений».\n    Введите 12345 с пульта или экранной клавиатуры.\n\n2. Включите Developer Mode. В поле Host PC IP введите",
                 "1. On your TV, open Apps → App Settings. Enter 12345\n    using the remote or the on-screen number pad.\n\n2. Turn on Developer Mode. In Host PC IP, enter"),25,72,525,95,10,owner.ForeColor);
   Caption(dlg,a,42,164,480,37,15,Color.FromArgb(36,79,190),true);
   Caption(dlg,L("3. Нажмите OK и перезагрузите ТВ. Если режим уже включён\n    с этим адресом, сразу переходите к установке.",
                 "3. Select OK and restart the TV. If Developer Mode is already\n    enabled for this computer, continue to installation."),25,207,530,55,10,owner.ForeColor);
   var note=Caption(dlg,L("Для ТВ ","For TV ")+b+L(" программа скачает и запустит Apps2Samsung 3.3.1 с GitHub (около 36 МБ). Для подписи может открыться вход в Samsung Account. Вводите пароль только на сайте Samsung.",
    " this will download and run Apps2Samsung 3.3.1 from GitHub (about 36 MB). Signing may open Samsung Account. Enter your password only on Samsung’s site."),25,273,522,108,10,owner.ForeColor);
   var run=new Button{Text=L("Проверить и установить","Check and install"),Bounds=new Rectangle(298,408,248,44),BackColor=Color.FromArgb(36,79,190),ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
   var close=new Button{Text=L("Назад","Back"),Bounds=new Rectangle(150,408,134,44),DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat};
   close.FlatAppearance.BorderSize=0;run.FlatAppearance.BorderSize=0;
   dlg.Controls.AddRange(new Control[]{run,close});dlg.CancelButton=close;
   bool busy=false;
   dlg.FormClosing+=(s,e)=>{if(busy&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
   run.Click+=async(s,e)=>{
    if(busy)return;
    busy=true;run.Enabled=close.Enabled=false;
    try{
     note.Text=L("Проверяем виджет и загружаем Apps2Samsung…","Checking the widget and downloading Apps2Samsung…");
     string widget=Widget();
     string exe=await Task.Run(()=>GetInstaller());
     note.Text=L("Проверяем приложения телевизора…","Checking installed TV apps…");
     bool exists=await Task.Run(()=>Present(exe,a,b));
     if(!exists){
      note.Text=L("Подписываем и устанавливаем виджет. Если открылся браузер, войдите в Samsung Account. Это может занять несколько минут.","Signing and installing. If a browser opens, sign in to Samsung Account. This can take a few minutes.");
      await Task.Run(()=>RunInstaller(exe,"install \""+widget+"\" --samsung-cert --partner",a,b));
      if(!await Task.Run(()=>Present(exe,a,b)))throw new InvalidOperationException();
     }
     note.Text=(exists?L("TV Link уже установлен. ","TV Link is already installed. "):L("Установка завершена. ","Installed. "))+L("На ТВ откройте TV Link Beta. Выберите «Телефон» (в старой версии «iPhone»). Для ПК вернитесь к настройкам и нажмите «Сохранить».","Open TV Link Beta on your TV. Select Phone (iPhone on older versions). For PC, return to setup and select Save.");
     run.Visible=false;close.Text=L("Готово","Done");
    }catch(InvalidDataException){note.Text=L("Не удалось проверить файлы. Скачайте полный ZIP из релиза и распакуйте заново.","File check failed. Download and extract the full release ZIP again.");}
    catch(WebException){note.Text=L("Не удалось загрузить Apps2Samsung с GitHub. Проверьте интернет или установите TVLink.wgt вручную.","Cannot download Apps2Samsung. Check internet access or install TVLink.wgt manually.");}
    catch(Exception){note.Text=L("Установка не подтверждена. Проверьте IP телевизора, Host PC IP, перезагрузку ТВ и вход в Samsung. Если на экране ТВ есть запрос установки, подтвердите его и повторите проверку.","Installation not confirmed. Check TV IP, Host PC IP, TV restart and Samsung sign-in. If the TV requests installation, confirm it and check again.");}
    finally{busy=false;run.Enabled=close.Enabled=true;}
   };
   dlg.ShowDialog(owner);
  }
 }
}
