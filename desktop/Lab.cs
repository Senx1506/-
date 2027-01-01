using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;
class Lab:Form {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 [StructLayout(LayoutKind.Sequential)] struct Device{ public ushort Page,Usage;public uint Flags;public IntPtr Window; }
 [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(Device[] dev,uint count,uint size);
 [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr input,uint command,IntPtr data,ref uint size,uint header);
 readonly WebView2 web=new WebView2();
 readonly NotifyIcon tray=new NotifyIcon();
 readonly ContextMenuStrip menu=new ContextMenuStrip();
 readonly TrayStyle style;
 readonly TrayVolume volume;
 readonly ToolStripMenuItem power=new ToolStripMenuItem("全局音效");
 readonly ToolStripMenuItem switches=new ToolStripMenuItem("切换轴体");
 readonly ToolStripMenuItem startup=new ToolStripMenuItem("登录后启动");
 readonly ToolStripMenuItem skip=new ToolStripMenuItem("排除应用");
 readonly bool[] held=new bool[256];
 readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SwitchLab");
 const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string origin="https://switchlab.local/index.html";
 bool enabled,ready,quit,hot,testing;
 IntPtr last;bool excluded;
 string skipFile;
 [STAThread] static int Main(string[] args){
  Application.EnableVisualStyles();
  bool test=args.Length>0&&args[0]=="--test";
  using(var mutex=new System.Threading.Mutex(true,test?"SwitchLab.Test":"SwitchLab.Desktop",out created)){
   if(!created)return 2;
   Application.Run(new Lab(test));
  }
  return Environment.ExitCode;
 }
 static bool created;
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
 [StructLayout(LayoutKind.Sequential)] struct BoundsRect{public int L,T,R,B;}
 void SetMinimum(double scale,Rectangle area){
  MinimumSize=new Size(Math.Min(area.Width,(int)Math.Ceiling(984*scale)),Math.Min(area.Height,(int)Math.Ceiling(640*scale)));
 }
 protected override void OnLoad(EventArgs e){
  base.OnLoad(e);
  var area=Screen.FromHandle(Handle).WorkingArea;
  double scale=GetDpiForWindow(Handle)/96.0;
  SetMinimum(scale,area);
  int w=Math.Min(area.Width,(int)(1320*scale)),h=Math.Min(area.Height,(int)(850*scale));
  Bounds=new Rectangle(area.X+(area.Width-w)/2,area.Y+(area.Height-h)/2,w,h);
 }
 Lab(bool test){
  testing=test;Text="Switch Lab · 轴体试听室";AutoScaleMode=AutoScaleMode.None;
  StartPosition=FormStartPosition.CenterScreen;Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  Directory.CreateDirectory(folder);skipFile=Path.Combine(folder,"excluded.txt");
  style=new TrayStyle(menu,Icon);
  volume=new TrayVolume(style);
  volume.Changed=n=>Send("volume:"+n);
  menu.Items.Add("打开试听室",null,(s,e)=>Open());
  menu.Items.Add(power);power.Click+=(s,e)=>EnableSound(!enabled);
  menu.Items.Add(switches);
  menu.Items.Add(new ToolStripControlHost(volume){Padding=Padding.Empty,Margin=Padding.Empty});
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add(skip);LoadSkip();
  menu.Items.Add(startup);
  using(var k=Registry.CurrentUser.OpenSubKey(run)) startup.Checked=k!=null&&k.GetValue("SwitchLab")!=null;
  startup.Click+=(s,e)=>{
   try{using(var k=Registry.CurrentUser.CreateSubKey(run)){
    if(startup.Checked)k.DeleteValue("SwitchLab",false);else k.SetValue("SwitchLab","\""+Application.ExecutablePath+"\"");
    startup.Checked=!startup.Checked;
   }}catch(Exception ex){MessageBox.Show(ex.Message);}
  };
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("退出 Switch Lab",null,(s,e)=>{quit=true;Close();});
  menu.Opening+=(s,e)=>{
   style.Scale=GetDpiForWindow(Handle)/96f;
   style.LayoutMenu(menu);
   style.LayoutMenu((ToolStripDropDownMenu)switches.DropDown);
   style.LayoutMenu((ToolStripDropDownMenu)skip.DropDown);
  };
  tray.Text="Switch Lab · 全局音效关闭";tray.Icon=Icon;tray.ContextMenuStrip=menu;tray.DoubleClick+=(s,e)=>Open();
  tray.Visible=!test;
  Controls.Add(web);web.Dock=DockStyle.Fill;
  Shown+=Init;
  FormClosing+=(s,e)=>{
   if(!testing&&!quit&&ready&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();tray.ShowBalloonTip(1500,"Switch Lab","已最小化到托盘，右键可退出。",ToolTipIcon.Info);}
  };
  FormClosed+=(s,e)=>{if(enabled)Register(false);if(hot)UnregisterHotKey(Handle,1);tray.Dispose();};
 }
 void Open(){Show();WindowState=FormWindowState.Normal;Activate();}
 void LoadSkip(){
  skip.DropDownItems.Clear();last=IntPtr.Zero;
  skip.DropDownItems.Add("添加程序…",null,(s,e)=>{
   using(var d=new OpenFileDialog{Filter="应用程序|*.exe"}){
    if(d.ShowDialog()==DialogResult.OK){
     File.AppendAllText(skipFile,Path.GetFileNameWithoutExtension(d.FileName)+Environment.NewLine);LoadSkip();
    }
   }
  });
  if(File.Exists(skipFile))foreach(string name in File.ReadAllLines(skipFile)){
   if(name.Length==0)continue;
   var item=skip.DropDownItems.Add("移除 "+name+".exe");item.Tag=name;
   item.Click+=(s,e)=>{File.WriteAllLines(skipFile,Array.FindAll(File.ReadAllLines(skipFile),x=>x!=name));LoadSkip();};
  }
 }
 void Send(string msg){if(ready)web.CoreWebView2.PostWebMessageAsString(msg);}
 bool Register(bool on){
  var d=new Device{Page=1,Usage=6,Flags=on?0x100u:1u,Window=on?Handle:IntPtr.Zero};
  return RegisterRawInputDevices(new[]{d},1,(uint)Marshal.SizeOf(d));
 }
 void EnableSound(bool on){
  if(!ready||on==enabled)return;
  if(!Register(on)){MessageBox.Show("无法切换全局音效");return;}
  Array.Clear(held,0,held.Length);enabled=on;power.Checked=on;
  tray.Text="Switch Lab · 全局音效"+(on?"开启":"关闭");Text=tray.Text;Send(on?"on":"off");
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x02E0){
   var b=(BoundsRect)Marshal.PtrToStructure(m.LParam,typeof(BoundsRect));
   var rect=Rectangle.FromLTRB(b.L,b.T,b.R,b.B);
   SetMinimum((m.WParam.ToInt32()&65535)/96.0,Screen.FromRectangle(rect).WorkingArea);
   Bounds=rect;
   return;
  }
  if(m.Msg==0x312&&m.WParam.ToInt32()==1)EnableSound(!enabled);
  if(m.Msg==0xff&&enabled){
   if(m.WParam==new IntPtr(1))InputSound(m.LParam);
   else last=IntPtr.Zero;
  }
  base.WndProc(ref m);
 }
 void InputSound(IntPtr handle){
  var window=GetForegroundWindow();if(window==IntPtr.Zero||window==Handle)return;
  if(window!=last){
   last=window;Array.Clear(held,0,held.Length);excluded=false;
   uint id;GetWindowThreadProcessId(window,out id);
   try{using(var p=Process.GetProcessById((int)id)){
    foreach(ToolStripItem i in skip.DropDownItems)if(String.Equals(i.Tag as string,p.ProcessName,StringComparison.OrdinalIgnoreCase))excluded=true;
   }}catch{excluded=true;}
  }
  if(excluded)return;
  uint bytes=40;var ptr=Marshal.AllocHGlobal(40);
  try{
   if(GetRawInputData(handle,0x10000003,ptr,ref bytes,24)!=40||Marshal.ReadInt32(ptr)!=1)return;
   int key=Marshal.ReadInt16(ptr,30);if(key<1||key>=255)return;
   bool down=(Marshal.ReadInt16(ptr,26)&1)==0;
   if(held[key]==down)return;
   held[key]=down;
   string sound=key==32?"Space":key==13?"Enter":key==8?"Backspace":key==16?"ShiftLeft":"Tap";
   Send((down?"+":"-")+sound);
  }finally{Marshal.FreeHGlobal(ptr);}
 }
 async void Init(object sender,EventArgs args){
  try{
   var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(folder,testing?"Test":"Web"),new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
   await web.EnsureCoreWebView2Async(env);
   var core=web.CoreWebView2;
   core.SetVirtualHostNameToFolderMapping("switchlab.local",Path.Combine(Application.StartupPath,"ui"),CoreWebView2HostResourceAccessKind.DenyCors);
   core.NavigationStarting+=(s,e)=>{if(e.Uri!=origin||ready)e.Cancel=true;};
   core.NewWindowRequested+=(s,e)=>{e.Handled=true;if(e.Uri.StartsWith("https://www.cherry.de/"))Process.Start(e.Uri);};
   core.Settings.AreDevToolsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;
   core.WebMessageReceived+=async (s,e)=>{
    if(e.Source!=origin)return;
    string msg=e.TryGetWebMessageAsString();
    if(msg.StartsWith("ready:")){
     ready=true;int n=0;
     foreach(var name in msg.Substring(6).Split('|')){
      int index=n++;switches.DropDownItems.Add(name,null,(a,b)=>Send("switch:"+index));
     }
     hot=!testing&&RegisterHotKey(Handle,1,0x4003,0x77);
     if(hot){power.ShortcutKeyDisplayString="Ctrl+Alt+F8";Send("hot");}
     if(testing){
      menu.Show(new Point(30,30));
      await System.Threading.Tasks.Task.Delay(350);
      using(var bmp=new Bitmap(menu.Width,menu.Height)){
       menu.DrawToBitmap(bmp,menu.ClientRectangle);
       using(var image=new Bitmap(bmp.Width,bmp.Height)){
        using(var g=Graphics.FromImage(image)){g.SetClip(menu.Region,System.Drawing.Drawing2D.CombineMode.Replace);g.DrawImageUnscaled(bmp,0,0);}
        image.Save("tray-preview.png",System.Drawing.Imaging.ImageFormat.Png);
       }
      }
      menu.Close();
      string metrics=await core.ExecuteScriptAsync("[devicePixelRatio,innerWidth,innerHeight,document.documentElement.scrollWidth]");
      File.WriteAllText("dpi-test.txt","DPI="+GetDpiForWindow(Handle)+" client="+web.ClientSize+" web="+metrics);
      Hide();EnableSound(true);Send("+Space");Send("-Space");Send("test");
     }
    }else if(msg.StartsWith("state:")){
     string[] fields=msg.Split(':');int n,v;
     if(fields.Length==3&&Int32.TryParse(fields[1],out n)&&Int32.TryParse(fields[2],out v)&&n>=0&&n<switches.DropDownItems.Count){
      style.Current=switches.DropDownItems[n].Text;
      for(int i=0;i<switches.DropDownItems.Count;i++)((ToolStripMenuItem)switches.DropDownItems[i]).Checked=i==n;
      if(!volume.Capture){volume.Value=v;volume.Invalidate();}
      switches.Invalidate();
     }
    }else if(msg=="toggle")EnableSound(!enabled);
    else if(testing&&msg.StartsWith("test:")){File.WriteAllText("result.txt",msg);Environment.ExitCode=msg=="test:ok"&&enabled?0:1;Close();}
   };
   core.Navigate(origin);
  }catch(Exception ex){if(testing)File.WriteAllText("result.txt",ex.ToString());else MessageBox.Show(ex.Message);Environment.ExitCode=1;quit=true;Close();}
 }
}

