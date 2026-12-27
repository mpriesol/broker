using System.Drawing.Imaging;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.InteropServices;
using System.Text.Json;

record Config(string Hub,string Model,string Task,
    string TrayHotkey="Ctrl+Alt+B", string CaptureToggleHotkey="Ctrl+Alt+S",
    bool HideTrayWhenPaused=false);
record Result(string text,string[] answers);

class Broker : ApplicationContext {
    [STAThread]
    static void Main(){
        ApplicationConfiguration.Initialize();
        using var mutex=new Mutex(true,"Local\\ServiceBrokerTray",out bool first);
        if(!first)return;
        try { using var app=new Broker(); Application.Run(app); }
        catch(Exception e){MessageBox.Show(e.Message,"Service Broker");}
    }
    readonly Config cfg=JsonSerializer.Deserialize<Config>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"settings.json")))!
        ?? throw new Exception("Chýba konfigurácia.");
    readonly HttpClient http=new(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(75)};
    readonly NotifyIcon icon=new();
    readonly ToolStripMenuItem toggle=new("Zapnúť medzerník");
    readonly HotKey key=new();
    string api=Environment.GetEnvironmentVariable("OPENAI_API_KEY")??"";
    string token=Environment.GetEnvironmentVariable("BROKER_WRITE_TOKEN")??"";
    bool active,busy,showPaused,dialogOpen;
    readonly ToolStripMenuItem hide=new("Skryť ikonu pri pozastavení");
    public Broker(){
        if(!Uri.TryCreate(cfg.Hub,UriKind.Absolute,out var endpoint)||endpoint.Scheme!="https"||endpoint.AbsolutePath.TrimEnd('/')!="/broker")throw new Exception("Hub vyžaduje HTTPS a cestu /broker.");
        icon.ContextMenuStrip=new ContextMenuStrip();
        icon.ContextMenuStrip.Items.Add(toggle);
        icon.ContextMenuStrip.Items.Add("Otvoriť mobilný web",null,(_,_)=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(cfg.Hub){UseShellExecute=true}));
        toggle.Click+=(_,_)=>Switch();
        icon.ContextMenuStrip.Items.Add("Prístupové kľúče",null,(_,_)=>Credentials());
        icon.ContextMenuStrip.Items.Add("Ukončiť",null,(_,_)=>ExitThread());
        key.Pressed=ProcessScreen;
        key.ToggleCapture=()=>Switch(fromShortcut:true);
        key.ToggleTray=ToggleTray;
        icon.ContextMenuStrip.Items.Insert(1,hide);
        hide.Click+=(_,_)=>ToggleTray();
        toggle.ShortcutKeyDisplayString=cfg.CaptureToggleHotkey;
        hide.ShortcutKeyDisplayString=cfg.TrayHotkey;
        showPaused=!cfg.HideTrayWhenPaused;
        try {
            var tray=Shortcut.Parse(cfg.TrayHotkey);
            var capture=Shortcut.Parse(cfg.CaptureToggleHotkey);
            if(tray==capture)throw new FormatException("Skratky musia byť odlišné.");
            key.Bind(2,tray,cfg.TrayHotkey);
            key.Bind(3,capture,cfg.CaptureToggleHotkey);
        } catch(Exception error) {
            showPaused=true;
            hide.Enabled=false;
            key.Unbind();
            MessageBox.Show(error.Message+" Ovládanie cez ikonu zostáva dostupné. Uprav settings.json a reštartuj aplikáciu.","Service Broker");
        }
        Refresh();
        if(icon.Visible)icon.ShowBalloonTip(4000,"Service Broker","Pozastavené. Pravým tlačidlom otvor menu ikony.",ToolTipIcon.Info);
    }
    void ToggleTray(){
        if(dialogOpen || !hide.Enabled)return;
        if(active || busy){
            icon.ShowBalloonTip(3000,"Service Broker","Ikonu môžeš skryť po pozastavení a dokončení spracovania.",ToolTipIcon.Info);
            return;
        }
        showPaused=!showPaused;
        Refresh();
    }
    void Credentials(){
        if(dialogOpen || busy)return;
        dialogOpen=true;
        try { EditCredentials(); } finally {dialogOpen=false;}
    }
    void EditCredentials(){
        if(active){key.Stop();active=false;Refresh();}
        using var form=new Form{Text="Service Broker • len na toto spustenie",ClientSize=new Size(400,200),
            StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false};
        TextBox Field(string caption,string value,int y){
            form.Controls.Add(new Label{Text=caption,Left=15,Top=y,Width=370});
            var field=new TextBox{Left=15,Top=y+24,Width=370,Text=value,UseSystemPasswordChar=true};
            form.Controls.Add(field);return field;
        }
        var a=Field("OpenAI API key",api,10);
        var b=Field("Kód na zápis pre "+cfg.Hub,token,75);
        var save=new Button{Text="Použiť",Left=280,Top=150,Width=105,Height=32,DialogResult=DialogResult.OK};
        form.Controls.Add(save);form.AcceptButton=save;
        if(form.ShowDialog()==DialogResult.OK){api=a.Text.Trim();token=b.Text.Trim();}
    }
    void Switch(bool fromShortcut=false){
        if(dialogOpen)return;
        if(active){key.Stop();active=false;}
        else {
            if(busy)return;
            if(api==""||token=="")Credentials();
            if(api==""||token=="")return;
            dialogOpen=true;
            try {
            if(!fromShortcut && MessageBox.Show("Každý samostatný medzerník odošle všetky monitory do OpenAI a výsledok na "+cfg.Hub+
                ". Počas snímania nebude písať medzery. Zapnúť?","Service Broker",MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            if(!key.Start()){MessageBox.Show("Medzerník sa nepodarilo zaregistrovať.");return;}
            active=true;
            } finally {dialogOpen=false;}
        }
        Refresh();
    }
    void Refresh(){
        toggle.Text=active?"Pozastaviť snímanie":"Zapnúť medzerník";
        icon.Icon=busy?SystemIcons.Information:active?SystemIcons.Warning:SystemIcons.Application;
        icon.Visible=active||busy||showPaused;
        hide.Enabled=key.Bound && !active && !busy;
        toggle.Enabled=active||!busy;
        icon.Text="Service Broker • "+(busy?"Spracúvam":active?"Medzerník aktívny":"Pozastavené");
    }
    static string Capture(){
        var r=SystemInformation.VirtualScreen;
        using var bitmap=new Bitmap(r.Width,r.Height);
        using(var g=Graphics.FromImage(bitmap))g.CopyFromScreen(r.Location,Point.Empty,r.Size);
        using var stream=new MemoryStream();
        bitmap.Save(stream,ImageFormat.Png);
        return "data:image/png;base64,"+Convert.ToBase64String(stream.ToArray());
    }
    async Task<JsonDocument?> Send(string url,string credential,object body,bool parse){
        using var request=new HttpRequestMessage(HttpMethod.Post,url){Content=JsonContent.Create(body)};
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",credential);
        using var response=await http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return parse?JsonDocument.Parse(await response.Content.ReadAsStringAsync()):null;
    }
    async Task<Result> Analyze(string image){
        var schema=new {type="object",additionalProperties=false,required=new[]{"answers","text"},
            properties=new {text=new{type="string"},answers=new{type="array",items=new{type="string",@enum="ABCDEFGH".Select(c=>c.ToString()).ToArray()}}}};
        var body=new {model=cfg.Model,store=false,max_output_tokens=1200,
            instructions=cfg.Task,input=new[]{new{role="user",content=new object[]{
                new{type="input_text",text="Vyhodnoť otázku na snímke."},new{type="input_image",image_url=image,detail="high"}}}},
            text=new{format=new{type="json_schema",name="answer",strict=true,schema}}};
        using var doc=await Send("https://api.openai.com/v1/responses",api,body,true);
        var root=doc!.RootElement;
        if(root.GetProperty("status").GetString()=="completed")
        foreach(var item in root.GetProperty("output").EnumerateArray()){
            if(item.GetProperty("type").GetString()!="message")continue;
            foreach(var part in item.GetProperty("content").EnumerateArray()){
                if(part.GetProperty("type").GetString()!="output_text")continue;
                var r=JsonSerializer.Deserialize<Result>(part.GetProperty("text").GetString()!)!;
                return r with {answers=r.answers.Distinct().Order().ToArray()};
            }
        }
        throw new Exception("Odpoveď nie je úplná.");
    }
    async void ProcessScreen(){
        if(!active||busy)return;
        busy=true;Refresh();
        var stage="OpenAI";
        try{
            Result result;
            try{result=await Analyze(Capture());}
            catch(Exception e){
                icon.ShowBalloonTip(5000,stage,e.Message,ToolTipIcon.Error);
                result=new("Spracovanie zlyhalo. Skontroluj aplikáciu v počítači.",[]);
            }
            stage="Hub";
            await Send(cfg.Hub.TrimEnd('/')+"/result",token,result,false);
        }catch(Exception e){icon.ShowBalloonTip(5000,stage,e.Message,ToolTipIcon.Error);}
        finally{busy=false;Refresh();}
    }
    protected override void ExitThreadCore(){
        key.Stop();key.Unbind();key.DestroyHandle();icon.Visible=false;icon.Dispose();http.Dispose();base.ExitThreadCore();
    }
}
class HotKey:NativeWindow {
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    public Action? Pressed,ToggleTray,ToggleCapture;
    public bool Bound {get;private set;}
    public void Bind(int id,Shortcut shortcut,string name){
        if(!RegisterHotKey(Handle,id,shortcut.Modifiers|0x4000,shortcut.Key))
            throw new InvalidOperationException("Skratku "+name+" sa nepodarilo zaregistrovať.");
        Bound=true;
    }
    public void Unbind(){
        UnregisterHotKey(Handle,2);
        UnregisterHotKey(Handle,3);
        Bound=false;
    }
    public HotKey(){CreateHandle(new CreateParams());}
    public bool Start()=>RegisterHotKey(Handle,1,0x4000,0x20);
    public void Stop()=>UnregisterHotKey(Handle,1);
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312 && m.WParam==1)Pressed?.Invoke();
        else if(m.Msg==0x312 && Bound && m.WParam==2)ToggleTray?.Invoke();
        else if(m.Msg==0x312 && Bound && m.WParam==3)ToggleCapture?.Invoke();
        else base.WndProc(ref m);
    }
}
