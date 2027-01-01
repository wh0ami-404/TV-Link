using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Net.NetworkInformation;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Collections.Generic;

partial class Tray {
 static bool ru=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ru";
 static string L(string russian,string english){return ru?russian:english;}
 static string Pair(string pc,string tvIP) {
  string runtime=Runtime();
  if(runtime==null)throw new Exception(L("Распакуйте архив целиком или установите Node.js.","Extract the entire archive or install Node.js."));
  var start=new ProcessStartInfo(runtime,"\""+script+"\" --pair "+pc+" "+tvIP){
   UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=root
  };
  using(var p=Process.Start(start)){
   if(!p.WaitForExit(5000)){p.Kill();throw new Exception(L("Телевизор не ответил.","TV did not respond."));}
   string hash=p.StandardOutput.ReadToEnd().Trim();
   if(p.ExitCode!=0||!System.Text.RegularExpressions.Regex.IsMatch(hash,"^[0-9a-f]{64}$"))
    throw new Exception(L("Включите Samsung и проверьте IP. Если ТВ не поддерживает проверку устройства, снимите галочку для фиксированного IP.","Check the TV address and turn the TV on. If pairing is unsupported, uncheck recognition to use a fixed TV IP."));
   return hash;
  }
 }
 static bool Setup(){
  var json=new JavaScriptSerializer();
  string file=Path.Combine(root,"config.json");
  Config old=null;
  try{old=json.Deserialize<Config>(File.ReadAllText(file));}catch{}
  var addresses=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up)
   .OrderByDescending(n=>n.GetIPProperties().GatewayAddresses.Count>0)
   .SelectMany(n=>n.GetIPProperties().UnicastAddresses).Select(a=>a.Address.ToString()).Where(Private).Distinct().ToArray();
  using(var f=new Form()){
   var navy=Color.FromArgb(19,31,48);
   var teal=Color.FromArgb(0,104,96);
   var muted=Color.FromArgb(71,88,104);
   f.Font=new Font("Segoe UI",10);f.Text="TV Link Beta";f.ForeColor=navy;
   f.BackColor=Color.FromArgb(246,248,251);f.Icon=Draw(Color.Turquoise);
   f.FormBorderStyle=FormBorderStyle.FixedDialog;f.MaximizeBox=false;f.MinimizeBox=false;
   f.StartPosition=FormStartPosition.CenterScreen;f.ClientSize=new Size(540,614);
   f.AutoScaleDimensions=new SizeF(96,96);f.AutoScaleMode=AutoScaleMode.Dpi;
   var header=new Panel{Bounds=new Rectangle(0,0,540,100),BackColor=navy};
   header.Controls.Add(new Label{Text="▶   TV LINK     /     WINDOWS",Bounds=new Rectangle(28,15,470,22),ForeColor=Color.Turquoise,Font=new Font("Segoe UI",9,FontStyle.Bold)});
   header.Controls.Add(new Label{Text=L("Подключение Samsung","Connect your Samsung TV"),Bounds=new Rectangle(25,41,500,49),ForeColor=Color.White,Font=new Font("Segoe UI",19,FontStyle.Bold)});
   var hint=new Label{Text=L("Для просмотра через iPhone это окно можно закрыть.","Watching via iPhone? You can close this window."),Left=27,Top=119,Width=490,Height=29,ForeColor=muted};
   var pc=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
   pc.Items.AddRange(addresses);
   if(addresses.Length>0)pc.SelectedIndex=Math.Max(0,Array.IndexOf(addresses,old==null?"":old.pc));
   var target=new TextBox{Text=old==null?"":old.tv,AccessibleName=L("IP телевизора, обязательное поле","TV IP, required")};
   var guide=new Label{Left=28,Top=231,Width=490,Height=46,ForeColor=muted,
    Text=L("На ТВ откройте «Все настройки» → «Подключения» или «Общие»\n→ «Сеть» → «Состояние сети» → «Настройки IP» → «IP-адрес».",
           "On the TV, open All Settings → Connection or General\n→ Network → Network Status → IP Settings → IP Address.")};
   target.AccessibleDescription=guide.Text;
   var local=new NumericUpDown{Minimum=1,Maximum=65535,Value=old!=null&&old.port>0&&old.port<=65535?old.port:48763};
   var proxy=new NumericUpDown{Minimum=1,Maximum=65535,Value=old!=null&&old.upstream>0&&old.upstream<=65535?old.upstream:10809};
   string[] labels=ru?new[]{"IP компьютера","IP телевизора (обязательно)","Порт TV Link","Порт HTTP-прокси на ПК"}:new[]{"Computer IP","TV IP (required)","TV Link port","Local HTTP proxy port"};
   Control[] fields={pc,target,local,proxy};
   for(int i=0;i<4;i++){
    f.Controls.Add(new Label{Text=labels[i],Left=28,Top=162+41*i+(i>=2?49:0),Width=234,Height=27});
    fields[i].SetBounds(264,158+41*i+(i>=2?49:0),246,30);f.Controls.Add(fields[i]);
   }
   var auto=new CheckBox{Left=28,Top=371,Width=490,Height=27,Text=L("Узнавать Samsung при смене IP телевизора","Recognize this Samsung when its IP changes"),Checked=old==null||String.IsNullOrEmpty(old.tv)||old.fingerprint!=null};
   var status=new Label{Left=28,Top=408,Width=488,Height=26};
   var card=new Panel{Bounds=new Rectangle(28,442,482,86),BackColor=Color.FromArgb(221,242,239)};
   var summary=new Label{Left=14,Top=10,Width=456,Height=23,ForeColor=teal};
   var endpoint=new Label{Left=12,Top=35,Width=458,Height=44,ForeColor=navy,Font=new Font("Consolas",16,FontStyle.Bold)};
   card.Controls.AddRange(new Control[]{summary,endpoint});
   EventHandler refresh=(s,e)=>{
    summary.Text=addresses.Length==0?L("Подключите ПК к сети и откройте окно заново.","Connect to your LAN and reopen setup."):L("На ТВ выберите «Компьютер» и введите","On the TV, choose Computer and enter");
    endpoint.Text=addresses.Length==0?"":String.Join(".",pc.Text.Split('.').Select(x=>x.PadLeft(3,'0')))+"  :  "+local.Value.ToString("00000");
    bool found=IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(x=>x.Port==proxy.Value&&x.Address.ToString()=="127.0.0.1");
    status.ForeColor=found?teal:Color.FromArgb(148,78,3);
    status.Text=found?L("●  Порт прокси доступен на ПК","●  Local proxy port is open"):L("●  Запустите прокси на ПК или проверьте его порт","●  Start your local proxy or check the port");
   };
   var poll=new System.Windows.Forms.Timer{Interval=3000};
   poll.Tick+=refresh;poll.Start();f.FormClosed+=(s,e)=>poll.Dispose();
   pc.SelectedIndexChanged+=refresh;local.ValueChanged+=refresh;proxy.ValueChanged+=refresh;refresh(null,null);
   var ok=new Button{Text=L("Сохранить","Save"),Left=342,Top=550,Width=168,Height=42,BackColor=teal,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
   var cancel=new Button{Text=L("Отмена","Cancel"),Left=207,Top=550,Width=120,Height=42,FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};
   cancel.FlatAppearance.BorderSize=0;ok.FlatAppearance.BorderSize=0;
   f.Controls.AddRange(new Control[]{header,hint,guide,auto,status,card,ok,cancel});
   f.AcceptButton=ok;f.CancelButton=cancel;f.Shown+=(s,e)=>target.Focus();
   ok.Click+=(s,e)=>{
    try{
     var a=pc.Text;var b=target.Text.Trim();
     if(!Private(a))throw new Exception(L("Выберите IP компьютера в домашней сети.","Choose your computer's local IP address."));
     if(!Private(b)||a==b){
      string message=b.Length==0?L("Введите IP телевизора для режима «Компьютер».","Enter the TV IP to use Computer mode."):
       a==b?L("Здесь нужен адрес телевизора. Вы ввели адрес компьютера.","Enter the TV address here. This is the computer address."):
       L("Проверьте IP телевизора. Введите четыре числа через точку без порта.","Enter the TV's private IPv4 address with four numbers and no port.");
      MessageBox.Show(f,message+"\n\n"+guide.Text,"TV Link",MessageBoxButtons.OK,MessageBoxIcon.Information);
      target.Focus();target.SelectAll();return;
     }
     if(IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(x=>x.Port==local.Value&&(x.Address.ToString()==a||x.Address.ToString()=="0.0.0.0")) && !(old!=null && old.pc==a && old.port==local.Value && IsOwnRelay()))
      throw new Exception(L("Порт TV Link занят. Выберите другой, например 48764.","TV Link port is in use. Try a different port, such as 48764."));
     f.UseWaitCursor=true;
     var data=new Dictionary<string,object>{{"pc",a},{"tv",b},{"port",(int)local.Value},{"upstream",(int)proxy.Value}};
     if(auto.Checked)data.Add("fingerprint",Pair(a,b));
     string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
     File.WriteAllText(tmp,json.Serialize(data));
     if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
     f.DialogResult=DialogResult.OK;
    }catch(Exception ex){MessageBox.Show(f,ex.Message,"TV Link");}finally{f.UseWaitCursor=false;}
   };
   return f.ShowDialog()==DialogResult.OK;
  }
 }
}
