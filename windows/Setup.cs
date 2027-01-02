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
 static string RoutedAddress(string tvAddress){
  if(!Private(tvAddress))return null;
  try{using(var socket=new System.Net.Sockets.UdpClient(System.Net.Sockets.AddressFamily.InterNetwork)){
   socket.Connect(System.Net.IPAddress.Parse(tvAddress),8001);
   return ((System.Net.IPEndPoint)socket.Client.LocalEndPoint).Address.ToString();
  }}catch(System.Net.Sockets.SocketException){return null;}
 }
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
 static Label Caption(Control box,string text,int x,int y,int w,int h,float size,Color color,bool bold=false){
  var label=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),ForeColor=color,
   Font=new Font(bold?"Segoe UI Semibold":"Segoe UI",size),BackColor=Color.Transparent};
  box.Controls.Add(label);return label;
 }
 static void ScreenArt(object sender,PaintEventArgs e){
  var g=e.Graphics;
  g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  g.ScaleTransform(((Control)sender).Width/324f,((Control)sender).Height/540f);
  using(var line=new Pen(Color.FromArgb(108,124,145),2)){
   g.DrawRectangle(line,35,49,254,144);
   g.DrawLine(line,90,194,81,204);g.DrawLine(line,234,194,243,204);
   g.DrawLine(line,33,433,291,433);
  }
  var rect=new Rectangle(41,55,242,132);
  using(var sky=new System.Drawing.Drawing2D.LinearGradientBrush(rect,Color.FromArgb(39,59,103),Color.FromArgb(255,165,123),90f))g.FillRectangle(sky,rect);
  using(var sun=new SolidBrush(Color.FromArgb(255,224,164)))g.FillEllipse(sun,172,84,66,66);
  using(var ridge=new SolidBrush(Color.FromArgb(78,75,118)))g.FillPolygon(ridge,new[]{new Point(41,144),new Point(88,119),new Point(125,132),new Point(168,113),new Point(225,152),new Point(283,108),new Point(283,187),new Point(41,187)});
  using(var hill=new SolidBrush(Color.FromArgb(44,55,89)))g.FillPolygon(hill,new[]{new Point(41,113),new Point(118,141),new Point(155,159),new Point(203,134),new Point(283,161),new Point(283,187),new Point(41,187)});
  using(var front=new SolidBrush(Color.FromArgb(23,36,61)))g.FillPolygon(front,new[]{new Point(41,162),new Point(103,173),new Point(174,157),new Point(212,154),new Point(283,128),new Point(283,187),new Point(41,187)});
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
   var ink=Color.FromArgb(26,35,49);
   var muted=Color.FromArgb(78,91,107);
   var blue=Color.FromArgb(36,79,190);
   f.Font=new Font("Segoe UI",10);f.Text="TV Link";f.ForeColor=ink;
   f.BackColor=Color.FromArgb(247,248,250);f.Icon=Draw(Color.Turquoise);
   f.FormBorderStyle=FormBorderStyle.FixedDialog;f.MaximizeBox=false;f.MinimizeBox=false;
   f.StartPosition=FormStartPosition.CenterScreen;f.ClientSize=new Size(850,540);
   f.AutoScaleDimensions=new SizeF(96,96);f.AutoScaleMode=AutoScaleMode.Dpi;
   var side=new Panel{Bounds=new Rectangle(526,0,324,540),BackColor=Color.FromArgb(17,26,43)};
   side.Paint+=ScreenArt;f.Controls.Add(side);
   var pale=Color.FromArgb(193,206,227);
   Caption(side,L("После установки","After installation"),30,222,279,40,17,Color.White,true);
   var summary=Caption(side,"",31,269,278,62,10,pale);
   var endpoint=Caption(side,"",29,332,292,64,15,Color.FromArgb(255,206,163),true);
   endpoint.Font=new Font("Consolas",16,FontStyle.Bold);
   Caption(side,L("Если выберете телефон, после\nустановки ПК можно выключить.","Using a phone? After setup,\nyou can turn off the PC."),31,457,277,65,10,pale);
   var heading=Caption(f,L("Подключение Samsung","Connect your Samsung TV"),30,22,472,45,19,ink,true);
   var status=Caption(f,"",33,74,470,29,10,muted);
   Caption(side,L("Нули слева нужны для ввода с пульта.","Leading zeros match the TV editor."),31,399,287,29,9,pale);
   var pc=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
   pc.Items.AddRange(addresses);
   pc.SelectedIndex=addresses.Length==1?0:Array.IndexOf(addresses,old==null?"":old.pc);
   var target=new TextBox{Text=old==null?"":old.tv,AccessibleName=L("IP телевизора, обязательное поле","TV IP, required")};
   var guide=new Label{Left=33,Top=257,Width=475,Height=53,ForeColor=muted,Font=new Font("Segoe UI",9.5f),
    Text=L("«Все настройки» → «Подключения» или «Общие»\n→ «Сеть» → «Состояние сети» → «Настройки IP» → «IP-адрес».",
           "On the TV, open All Settings → Connection or General\n→ Network → Network Status → IP Settings → IP Address.")};
   target.AccessibleDescription=guide.Text;
   var local=new NumericUpDown{Minimum=1,Maximum=65535,Value=old!=null&&old.port>0&&old.port<=65535?old.port:48763};
   var proxy=new NumericUpDown{Minimum=1,Maximum=65535,Value=old!=null&&old.upstream>0&&old.upstream<=65535?old.upstream:10809};
   string[] labels=ru?new[]{"IP компьютера","IP телевизора (обязательно)","Порт TV Link","Порт HTTP-прокси на ПК"}:new[]{"Computer IP","TV IP (required)","TV Link port","Local HTTP proxy port"};
   Control[] fields={pc,target,local,proxy};
   var basic=new List<Control>{guide};
   var advanced=new List<Control>();
   basic.Add(Caption(f,L("Первый запуск? Введите IP и нажмите «Установить на ТВ».","Enter the TV address. First time? Choose Install on TV."),33,112,475,29,10.5f,ink));
   basic.Add(Caption(f,L("Где найти IP телевизора","Where to find the TV address"),33,230,460,26,10,ink,true));
   basic.Add(Caption(f,L("Адрес этого компьютера","This computer’s address"),33,323,460,26,10,ink,true));
   var pcInfo=Caption(f,"",33,354,465,37,12,ink);
   basic.Add(pcInfo);
   var more=new Button{Bounds=new Rectangle(28,396,460,38),FlatStyle=FlatStyle.Flat,TextAlign=ContentAlignment.MiddleLeft,ForeColor=blue,TabIndex=1};
   more.FlatAppearance.BorderSize=0;f.Controls.Add(more);
   int[] row={109,145,221,221};
   for(int i=0;i<4;i++){
    int x=i==3?272:35, w=i>1?219:456, y=row[i];
    var group=i==1?basic:advanced;
    group.Add(Caption(f,labels[i],x-2,y,w+6,25,10,ink,true));
    var field=fields[i];field.AccessibleName=labels[i];
    field.Font=new Font("Consolas",12);field.BackColor=Color.White;field.ForeColor=ink;
    field.TabIndex=i==1?0:i+1;
    var border=new Panel{Bounds=new Rectangle(x,y+29,w,39),BackColor=Color.White};
    border.Paint+=(sender,args)=>ControlPaint.DrawBorder(args.Graphics,border.ClientRectangle,field.Focused?blue:Color.FromArgb(195,204,217),ButtonBorderStyle.Solid);
    field.GotFocus+=(sender,args)=>border.Invalidate();field.LostFocus+=(sender,args)=>border.Invalidate();
    f.Controls.Add(border);group.Add(border);group.Add(field);
    field.SetBounds(x+10,y+37,w-20,25);f.Controls.Add(field);field.BringToFront();
   }
   pc.FlatStyle=FlatStyle.Flat;target.BorderStyle=BorderStyle.None;
   local.BorderStyle=BorderStyle.None;proxy.BorderStyle=BorderStyle.None;
   var auto=new CheckBox{Left=35,Top=357,Width=470,Height=28,TabIndex=5,Text=L("Узнавать Samsung при смене IP телевизора","Recognize this Samsung when its IP changes"),Checked=old==null||String.IsNullOrEmpty(old.tv)||old.fingerprint!=null};
   advanced.Add(auto);
   advanced.Add(Caption(f,L("Выберите домашний IP компьютера, не адрес VPN.","Choose the PC home address, not the VPN adapter."),33,181,469,31,9.5f,muted));
   advanced.Add(Caption(f,L("Этот порт вводят на ТВ. Меняйте его, только если он занят.","Enter this port on the TV. Change it only if it is busy."),33,296,224,59,9.5f,muted));
   advanced.Add(Caption(f,L("Из настроек Happ или другого прокси. На ТВ не вводится.","From Happ or another proxy app. Do not enter this on the TV."),270,296,223,59,9.5f,muted));
   bool expanded=false,manualPC=false;
   Action<bool> page=show=>{
    expanded=show;f.SuspendLayout();
    foreach(var control in basic)control.Visible=!show;
    foreach(var control in advanced)control.Visible=show;
    heading.Text=show?L("Настройки сети","Network settings"):L("Подключение Samsung","Connect your Samsung TV");
    more.Text=show?L("←  Назад к подключению","←  Back to setup"):L("Дополнительные настройки сети  →","Advanced network settings  →");
    f.ResumeLayout();
   };
   page(false);
   more.Click+=(s,e)=>{page(!expanded);if(expanded)pc.Focus();else target.Focus();};
   pc.SelectionChangeCommitted+=(s,e)=>manualPC=true;
   target.TextChanged+=(s,e)=>{
    string input=target.Text.Trim();
    if(manualPC)return;
    if(addresses.Length>1)pc.SelectedIndex=Array.IndexOf(addresses,old==null?"":old.pc);
    if(!Private(input))return;
    string route=RoutedAddress(input);
    if(route!=input&&addresses.Contains(route)){pc.SelectedItem=route;return;}
    var prefix=input.Substring(0,input.LastIndexOf('.')+1);
    var matches=addresses.Where(x=>x.StartsWith(prefix)&&x!=input).ToArray();
    if(matches.Length==1)pc.SelectedItem=matches[0];
    else if(addresses.Length>1 && (old==null||old.tv!=input))pc.SelectedIndex=-1;
   };
   EventHandler refresh=(s,e)=>{
    pcInfo.Text=Private(pc.Text)?pc.Text:Private(target.Text.Trim())?L("Выберите ПК в настройках сети","Choose the PC in network settings"):L("Сначала укажите IP телевизора","Enter the TV address first");
    bool ready=Private(pc.Text)&&Private(target.Text.Trim())&&target.Text.Trim()!=pc.Text;
    summary.Text=addresses.Length==0?L("Подключите ПК к сети и откройте окно заново.","Connect to your LAN and reopen setup."):!ready?L("Укажите IP телевизора. Если адрес ПК не выбран, откройте настройки сети.","Enter the TV IP. If needed, choose the PC in network settings."):L("На ТВ выберите «Компьютер» → ↓. Введите IP и порт TV Link","On TV choose Computer → ↓. Enter the IP and TV Link port");
    endpoint.Text=!ready?"":"IP    "+String.Join(".",pc.Text.Split('.').Select(x=>x.PadLeft(3,'0')))+"\n"+L("Порт  ","Port  ")+local.Value.ToString("00000");
    bool found=ProxyListener(IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners(),(int)proxy.Value);
    status.ForeColor=found?Color.FromArgb(0,108,76):muted;
    status.Text=found?L("●  Порт прокси на ПК доступен","●  Local proxy port is open"):L("Установка доступна. Для просмотра через ПК включите прокси.","Ready to install. Start the proxy for PC playback.");
   };
   var poll=new System.Windows.Forms.Timer{Interval=3000};
   poll.Tick+=refresh;poll.Start();f.FormClosed+=(s,e)=>poll.Dispose();
   target.TextChanged+=refresh;pc.SelectedIndexChanged+=refresh;local.ValueChanged+=refresh;proxy.ValueChanged+=refresh;refresh(null,null);
   var ok=new Button{Text=L("Сохранить","Save"),Left=317,Top=468,Width=174,Height=43,TabIndex=6,BackColor=blue,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
   var cancel=new Button{Text=L("Отмена","Cancel"),Left=209,Top=468,TabIndex=7,Width=100,Height=42,FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};
   cancel.FlatAppearance.BorderSize=0;ok.FlatAppearance.BorderSize=0;
   var install=new Button{Text=L("Установить на ТВ","Install on TV"),Bounds=new Rectangle(35,468,170,43),TabIndex=5,ForeColor=blue,FlatStyle=FlatStyle.Flat};
   install.Click+=(s,e)=>{
    string a=pc.Text,b=target.Text.Trim();
    if(Private(b)&&!Private(a)){page(true);MessageBox.Show(f,L("Выберите домашнюю сеть ПК.","Select the computer's home network."));return;}
    if(!Private(b)||a==b){page(false);MessageBox.Show(f,L("Введите IP телевизора. Он отличается от IP компьютера.","Enter the TV address, which differs from the PC address.")+"\n\n"+guide.Text);target.Focus();return;}
    string route=RoutedAddress(b);
    if(route!=b&&route!=a&&addresses.Contains(route)){
     pc.SelectedItem=route;manualPC=false;
     MessageBox.Show(f,L("Для связи с ТВ Windows выбрала другой адрес. В поле Host PC IP на ТВ введите ","Windows uses another address for this TV. Set Host PC IP on the TV to ")+route+L(" и перезапустите ТВ."," and restart the TV."),"TV Link");
     a=route;
    }
    Installation(f,a,b);
   };
   f.Controls.AddRange(new Control[]{guide,auto,ok,cancel,install});
   f.AcceptButton=ok;f.CancelButton=cancel;f.Shown+=(s,e)=>target.Focus();
   ok.Click+=(s,e)=>{
    try{
     var a=pc.Text;var b=target.Text.Trim();
     if(Private(b)&&!Private(a)){page(true);throw new Exception(L("Выберите IP компьютера в домашней сети.","Choose your computer's local IP address."));}
     if(!Private(b)||a==b){
      string message=b.Length==0?L("Введите IP телевизора для режима «Компьютер».","Enter the TV IP to use Computer mode."):
       a==b?L("Здесь нужен адрес телевизора. Вы ввели адрес компьютера.","Enter the TV address here. This is the computer address."):
       L("Проверьте IP телевизора. Введите четыре числа через точку без порта.","Enter the TV's private IPv4 address with four numbers and no port.");
      MessageBox.Show(f,message+"\n\n"+guide.Text,"TV Link",MessageBoxButtons.OK,MessageBoxIcon.Information);
      page(false);target.Focus();target.SelectAll();return;
     }
     if(IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(x=>x.Port==local.Value&&(x.Address.ToString()==a||x.Address.ToString()=="0.0.0.0")) && !(old!=null && old.pc==a && old.port==local.Value && IsOwnRelay()))
      {page(true);throw new Exception(L("Порт TV Link занят. Выберите свободный порт и введите его на ТВ.","Choose a free TV Link port and enter the same port on the TV."));}
     if(old!=null && old.port>0 && a==old.pc && b==old.tv && local.Value==old.port && proxy.Value==old.upstream && auto.Checked==(old.fingerprint!=null)){
      f.DialogResult=DialogResult.Cancel;return;
     }
     f.UseWaitCursor=true;
     var data=new Dictionary<string,object>{{"pc",a},{"tv",b},{"port",(int)local.Value},{"upstream",(int)proxy.Value}};
     if(auto.Checked)data.Add("fingerprint",Pair(a,b));
     if(old!=null && old.secondaryPort>0 && old.secondaryPort!=local.Value)
      data.Add("secondaryPort",old.secondaryPort);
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
