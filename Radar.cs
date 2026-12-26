using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Net;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using System.Collections.Generic;
using P=System.IntPtr;
[ComVisible(true),Guid("4E8A3389-C9D8-4BD2-B6B5-124FEE6CC14D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Env{[PreserveSig]int Ready(int hr,P p);}
[ComVisible(true),Guid("6C4819F3-C9B7-4260-8127-C9F5BDE7F68C"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Ctrl{[PreserveSig]int OnMade(int hr,P p);}
[ComVisible(true),Guid("49511172-CC67-4BCA-9923-137112F4C4CC"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface Result{[PreserveSig]int Done(int hr,[MarshalAs(UnmanagedType.LPWStr)]string value);}
[ComVisible(true),ClassInterface(ClassInterfaceType.None)]
public partial class App:Form,Env,Ctrl,Result{
[DllImport(@"C:\Program Files\Microsoft Office\root\Office16\WebView2Loader.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
static extern int CreateCoreWebView2EnvironmentWithOptions(string path,string folder,P options,[MarshalAs(UnmanagedType.Interface)]Env e);
delegate int Create(P p,P hwnd,[MarshalAs(UnmanagedType.Interface)]Ctrl cb);
delegate int Get(P p,out P v);
delegate int SetRect(P p,Rectangle r);
delegate int Nav(P p,[MarshalAs(UnmanagedType.LPWStr)]string url);
delegate int Run(P p,[MarshalAs(UnmanagedType.LPWStr)]string script,[MarshalAs(UnmanagedType.Interface)]Result cb);
static T V<T>(P p,int i)where T:class{return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(p),8*i),typeof(T)) as T;}
P core,controller;
Panel web=new Panel(),side=new Panel();
TextBox aid=new TextBox(),list=new TextBox(),log=new TextBox();
NumericUpDown min=new NumericUpDown();
CheckBox auto=new CheckBox();
ComboBox sites=new ComboBox();
Timer clock=new Timer();
string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RadarRamaiDesktop");
string[] urls={"https://www.facebook.com/","https://www.instagram.com/","https://www.threads.com/","https://x.com/home"};
JavaScriptSerializer json=new JavaScriptSerializer();
string engine,last="";
int generation;
bool active;
Color green=Color.FromArgb(10,121,102),ink=Color.FromArgb(23,47,60);
void Add(Control c,int y,int h,int x=20,int w=316){c.SetBounds(x,y,w,h);side.Controls.Add(c);}
void LabelAt(string s,int y,int h=23,float size=10){var l=new Label{Text=s,ForeColor=ink,Font=new Font("Segoe UI",size,FontStyle.Bold)};Add(l,y,h);}
void Btn(string s,int y,int x,int w,Action a){var b=new Button{Text=s,FlatStyle=FlatStyle.Flat,BackColor=green,ForeColor=Color.White,Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;b.Click+=(o,e)=>{try{a();}catch(Exception ex){Log(ex.Message);}};Add(b,y,34,x,w);}
void Log(string s){if(testing)File.AppendAllText("test-result.txt"," "+s);if(s==last)return;last=s;log.Text=DateTime.Now.ToString("HH:mm:ss")+"   "+s+"\r\n"+log.Text.Substring(0,Math.Min(3000,log.Text.Length));}
bool shopOnly;
App shop;
CheckBox live=new CheckBox{Text="Cari otomatis di Penawaran Produk",Checked=true};
TaskCompletionSource<string> pending;
const string offerUrl="https://affiliate.shopee.co.id/offer/product_offer";
string shopCode;
const string marketUrl="https://shopee.co.id/";
const string convertUrl="https://affiliate.shopee.co.id/offer/custom_link";
bool marketMode=true;
Dictionary<string,object>[] marketProducts;
void ChooseShop(){
if(drafting){Log("Tunggu draf selesai.");return;}
var mode=MessageBox.Show(this,"Ya = Shopee biasa (pencarian produk)\nTidak = Penawaran Produk Affiliate\nBatal = pertahankan pilihan","Sumber produk",MessageBoxButtons.YesNoCancel);
if(mode==DialogResult.Cancel)return;
Stop("Mengganti sumber produk.");marketMode=mode==DialogResult.Yes;shopPaused=false;
bool exists=shop!=null&&!shop.IsDisposed;
Offers();if(exists&&shop.core!=P.Zero)NavigateShop(marketMode?marketUrl:offerUrl);
Log(marketMode?"Shopee biasa aktif.":"Penawaran Produk aktif.");}
void NavigateShop(string url){Marshal.ThrowExceptionForHR(V<Nav>(shop.core,5)(shop.core,url));}
async Task<string> MarketSearch(int g,string q){
Offers();Log("Shopee biasa mencari "+q);
string r="wait";
for(int i=0;i<25&&r=="wait";i++){await Task.Delay(450);r=await Step(g,"status");}
if(r=="custom"){NavigateShop(marketUrl);await Task.Delay(1200);}
if(r=="other"||r=="wait")throw new Exception("Buka beranda Shopee dan periksa login.");
for(int i=0;i<18;i++){
r=await Step(g,"marketList",q);if(r.StartsWith("["))break;
r=await Step(g,"marketStart",q);if(r=="ready")break;
await Task.Delay(500);}
if(r=="ready"){
for(int i=0;i<q.Length;i++){
await Task.Delay(300);r=await Step(g,"marketType",q);
if(r=="filled")break;
if(r!="typing")throw new Exception("Isi kolom pencarian berubah.");}
await Task.Delay(1000);
if(r!="filled"||await Step(g,"marketGo",q)!="ok")throw new Exception("Periksa kolom Shopee.");
nextSearchUtc=DateTime.UtcNow.AddSeconds(10);
Log("Pencarian dikirim. Menunggu kartu produk...");await Task.Delay(1900);
for(int i=0;i<22;i++){
r=await Step(g,"marketList",q);if(r.StartsWith("["))break;
if(r=="empty"&&i>=4)throw new TimeoutException("Shopee menampilkan hasil kosong.");
if(i==4||i==11){Log(await Step(g,"diagnose",q));await Step(g,"reveal",q);}
await Task.Delay(600);}
if(!r.StartsWith("["))throw new TimeoutException("Batas waktu membaca hasil. "+await Step(g,"diagnose",q));}
if(!r.StartsWith("["))throw new Exception("Kolom pencarian Shopee belum tersedia.");
marketProducts=json.Deserialize<Dictionary<string,object>[]>(r);
var titles=Array.ConvertAll(marketProducts,p=>Field(p,"nama"));
Log(titles.Length+" produk terbaca. "+titles[0]);return json.Serialize(titles);}
async Task<string> MarketLink(int g,string q,int idx,string title,Dictionary<string,object> answer){
var url=Field(marketProducts[idx],"url");
if(!System.Text.RegularExpressions.Regex.IsMatch(url,@"^https://shopee\.co\.id/product/\d+/\d+$"))throw new Exception("URL produk tidak valid.");
var raw=await Step(g,"marketList",q);
if(!raw.StartsWith("[")||!Array.Exists(json.Deserialize<Dictionary<string,object>[]>(raw),p=>Field(p,"url")==url&&Field(p,"nama")==title))throw new Exception("Produk berubah. Ulangi pencarian.");
Log("Produk terpilih "+title+" | "+url);
NavigateShop(convertUrl);
await Task.Delay(1300);
string r="wait";
for(int i=0;i<24;i++){r=await Step(g,"prepare",url);if(r=="prepared"||r=="occupied")break;await Task.Delay(600);}
if(r=="occupied")throw new Exception("Tutup hasil lama dan kosongkan kolom Link Khusus sebelum mencoba lagi.");
if(r!="prepared")throw new Exception("Periksa login dan kolom kosong Link Kustom. URL produk ada di log.");
for(int i=0;i<10;i++){await Task.Delay(450);r=await Step(g,"convert",url);if(r!="wait")break;}
if(r!="ok")throw new Exception("Tombol pembuatan link belum terbaca.");
for(int i=0;i<24;i++){
await Task.Delay(550);var link=await Step(g,"converted",url);
if(link=="ambiguous")throw new Exception("Lebih dari satu link di hasil Shopee. Periksa dialog Salin Link.");
if(link=="changed"||link=="reset")throw new Exception("Halaman atau produk berubah. Link belum dipasang.");
if(!System.Text.RegularExpressions.Regex.IsMatch(link,@"^https://(s\.shopee\.co\.id|shopee\.ee)/[a-zA-Z0-9_-]+(\?[^\s]+)?$"))continue;
answer["link"]=link;answer["product"]=title;Log("Link Kustom terbaca untuk "+title);shop.Hide();Activate();return json.Serialize(answer);}
throw new Exception("Link Kustom belum terbaca. Periksa halaman Affiliate.");}

void Offers(){
if(shop==null||shop.IsDisposed){
shop=new App();shop.shopOnly=true;shop.sendUrl=marketMode?marketUrl:offerUrl;shop.side.Visible=false;shop.Text="Shopee / Radar Gemini";shop.WindowState=FormWindowState.Normal;shop.Size=new Size(1110,740);
shop.FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;shop.Hide();}};
shop.Show(this);
}else{shop.Show();shop.Activate();}
}
void CheckRun(int g){if(g!=generation||IsDisposed||shop==null||shop.IsDisposed)throw new OperationCanceledException();}
async Task<string> Step(int g,string op,string arg=""){
CheckRun(g);
if(shop.core==P.Zero)return "wait";
var t=new TaskCompletionSource<string>();shop.pending=t;
string script=shopCode.Trim()+"("+json.Serialize(op)+","+json.Serialize(arg)+")";
Marshal.ThrowExceptionForHR(V<Run>(shop.core,29)(shop.core,script,shop));
if(await Task.WhenAny(t.Task,Task.Delay(6000))!=t.Task)throw new Exception("Shopee tidak merespons.");
CheckRun(g);var v=await t.Task;
if(v==null||v=="null")return "wait";
if(v.StartsWith("["))return v;
var status=json.Deserialize<string>(v);
if(status=="blocked"){
shopPaused=true;
Log("Shopee dijeda. Periksa verifikasi di jendela Shopee, lalu klik Cari + link atau Start.");
throw new Exception("Verifikasi atau halaman tidak tersedia. Pencarian dijeda.");
}
return status;
}
void CheckSearch(int g){
if(g!=generation||IsDisposed)throw new OperationCanceledException();
if(shopPaused)throw new Exception("Pencarian Shopee masih dijeda.");
}
bool shopPaused;
DateTime nextSearchUtc=DateTime.MinValue;
async Task<string> Search(int g,string q,bool preview){
CheckSearch(g);
while(DateTime.UtcNow<nextSearchUtc){await Task.Delay(250);CheckSearch(g);}
if(marketMode)return await MarketSearch(g,q);
Offers();Log("Mencari di Penawaran Produk: "+q);
string r="";
for(int i=0;i<25;i++){await Task.Delay(550);r=await Step(g,"search",q);if(r!="login"&&r!="wait")break;}
if(r.StartsWith("[")){Log("Memakai hasil yang tampil: "+q);return r;}
if(r!="ready")throw new Exception(r=="close"?"Tutup dialog Shopee sebelumnya lalu coba lagi.":"Penawaran Produk belum terbaca ("+r+"). Periksa halaman Shopee.");
Log("Mengetik di Shopee, jeda 300 ms per karakter.");
for(int i=0;i<q.Length;i++){
await Task.Delay(300);
r=await Step(g,"type",q);
if(r=="filled")break;
if(r!="typing")throw new Exception("Kolom berubah. Pencarian dibatalkan.");
}
if(r!="filled")throw new Exception("Kata kunci belum lengkap.");
await Task.Delay(1000);
nextSearchUtc=DateTime.UtcNow.AddSeconds(10);
if(await Step(g,"go",q)!="ok")throw new Exception("Periksa kolom Cari Shopee.");
if(preview)Log("Pencarian dikirim. Menunggu hasil Shopee.");
await Task.Delay(1500);
for(int i=0;i<20;i++){r=await Step(g,"list");if(r.StartsWith("["))return r;await Task.Delay(600);}
throw new TimeoutException("Hasil baru belum terdeteksi. Cek halaman Shopee.");
}
async Task<string> MakeLink(int g,string title,Dictionary<string,object> answer){
if(await Step(g,"pick",title)!="ok")throw new Exception("Kartu produk berubah atau ganda. Dibatalkan.");
for(int i=0;i<22;i++){await Task.Delay(500);var link=await Step(g,"link");
if(!System.Text.RegularExpressions.Regex.IsMatch(link,@"^https://(s\.shopee\.co\.id|shopee\.ee)/[a-zA-Z0-9_-]+(\?[^\s]+)?$"))continue;
answer["link"]=link;answer["product"]=title;Log("Link Shopee terbaca untuk "+title);shop.Hide();V<Nav>(shop.core,5)(shop.core,offerUrl);Activate();return json.Serialize(answer);}
throw new Exception("Buat Link diklik, tetapi tautan belum terbaca. Periksa dialog Shopee.");}

async void TrySearch(){
if(drafting){Log("Tunggu proses sebelumnya.");return;}
shopPaused=false;var entry=xrank.SelectedItem as Entry;string body=xd.Text.Trim(),text=xt.Text;

if(entry==null||body.Length<5){
var query=Microsoft.VisualBasic.Interaction.InputBox("Uji pencarian tanpa draf","Penawaran Produk","",-1,-1).Trim();
if(query=="")return; Stop("Uji pencarian");drafting=true;try{await Search(generation,query,true);}catch(Exception ex){Log(ex.Message);}finally{drafting=false;}return;}
if(body.Contains("https://")){Log("Draf sudah berisi tautan.");return;}
Stop("Menganalisis tema draf ini...");int g=generation;drafting=true;
try{
var plan=await FromReply(text,body);
if(g!=generation||entry!=xrank.SelectedItem||body!=xd.Text.Trim())return;
var a=json.Deserialize<Dictionary<string,object>>(await LinkForPlan(text,plan,g));
if(g!=generation||entry!=xrank.SelectedItem||body!=xd.Text.Trim())return;
if(!object.Equals(a["cocok"],true)){Log(Field(a,"alasan"));return;}
string result=Compose(a);if(result==""){Log("Cek panjang dan isi draf.");return;}
xd.Text=result;OpenDraft(entry);
}catch(OperationCanceledException){}catch(Exception e){Log(e.Message);}finally{drafting=false;}
}
async Task<string> FindOffer(object req,int g){
var text=((Dictionary<string,object>)req)["teks"].ToString();
Log("AI membaca konteks dan menulis balasan...");
var plan=await Plan(text);
return await LinkForPlan(text,plan,g);}
async Task<string> LinkForPlan(string text,Dictionary<string,object> plan,int g){
if(g!=generation)throw new OperationCanceledException();
if(Field(plan,"gaya")!="")Log("Gaya "+Field(plan,"gaya")+" | Nilai draf "+Field(plan,"nilai")+"/100");
if(!object.Equals(plan["cocok"],true))return json.Serialize(plan);
string reply=Field(plan,"balasan");Log("Tema balasan: "+Field(plan,"tema"));string failure="";
try{
foreach(string q in new[]{Field(plan,"kata"),Field(plan,"alternatif")}){
if(q=="")continue;plan["kata"]=q;Log("Kata dari balasan: "+q);
string[] names;
try{names=json.Deserialize<string[]>(await Search(g,q,false));}
catch(TimeoutException ex){failure=q+" - "+ex.Message;Log(failure);continue;}
var choices=new List<object>();for(int i=0;i<names.Length;i++)choices.Add(new {nomor=i+1,nama=names[i]});
var answer=await MatchOffer(text,plan,choices);CheckRun(g);
if(!answer.ContainsKey("nomor")||!object.Equals(answer["cocok"],true)){failure=q+" - "+Field(answer,"alasan");Log(failure);continue;}
int idx=Convert.ToInt32(answer["nomor"])-1;
if(idx<0||idx>=names.Length||UnsafeFit(text,names[idx]))continue;
if(marketMode)return await MarketLink(g,q,idx,names[idx],answer);
return await MakeLink(g,names[idx],answer);}
return json.Serialize(Keep(reply,"Draf tanpa tautan. "+(failure==""?"Pilihan produk tidak valid.":failure)));
}catch(OperationCanceledException){throw;}catch(Exception ex){if(g!=generation)throw new OperationCanceledException();return json.Serialize(Keep(reply,"Shopee: "+ex.Message));}
}

public App(){
Text="Radar Ramai AI • Gemini / CTA";Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.None;MinimumSize=new Size(870,560);WindowState=FormWindowState.Maximized;
side.Width=370;side.Dock=DockStyle.Left;side.BackColor=Color.FromArgb(239,245,244);side.AutoScroll=true;web.Dock=DockStyle.Fill;web.BackColor=Color.White;Controls.Add(web);Controls.Add(side);
LabelAt("Radar Ramai",15,41,21);LabelAt("CTA  /  Tanpa antrean",61,22,9);side.Controls[side.Controls.Count-1].Width=193;
sites.DropDownStyle=ComboBoxStyle.DropDownList;sites.Items.AddRange(new string[]{"Facebook","Instagram","Threads","X (Twitter)"});sites.SelectedIndex=3;sites.SelectedIndexChanged+=(o,e)=>{bool x=sites.SelectedIndex==3;ToggleX();auto.Checked=false;auto.Enabled=!x;auto.Text=x?"X  /  Tinjau dan kirim sendiri":"Kirim otomatis satu kali per sesi";OpenSite();};Add(sites,91,31,20,195);
Btn("Muat ulang",87,223,113,OpenSite);
LabelAt("ID mode katalog",137);side.Controls[side.Controls.Count-1].Width=202;LabelAt("Skor min.",137,23,10);side.Controls[side.Controls.Count-1].SetBounds(235,137,100,24);
Add(aid,163,30,20,204);min.Minimum=1;min.Maximum=100;min.Value=60;Add(min,163,30,235,101);
Add(live,201,29);live.CheckedChanged+=(o,e)=>{aid.Enabled=list.Enabled=!live.Checked;};aid.Enabled=list.Enabled=false;LabelAt("Katalog opsional • nonaktifkan centang untuk mengisi",231,24,9);
list.Multiline=true;list.ScrollBars=ScrollBars.Vertical;list.AcceptsReturn=true;Add(list,257,112);
Btn("Simpan",381,20,94,Save);Btn("Tes AI",381,121,91,Test);Btn("API Gemini",381,219,117,Setup);
auto.Text="Kirim otomatis satu kali per sesi";Add(auto,425,28);
Btn("Mulai",463,20,100,Start);Btn("Jeda",463,128,96,()=>Stop("Jeda. Mulai untuk memindai dari posisi ini."));Btn("Stop",463,232,104,()=>{auto.Checked=false;Stop("Berhenti.");});
LabelAt("Aktivitas sesi",514);log.Multiline=true;log.ReadOnly=true;log.BackColor=Color.White;log.ScrollBars=ScrollBars.Vertical;Add(log,542,145);
Btn("Uji skor",699,20,145,()=>Log("Simulasi 1200 suka + 50 komentar = "+Math.Round(20*Math.Log10(1+1200+3*50))+"/100"));Btn("Sumber Shopee",746,20,152,ChooseShop);
Btn("Cari + link",746,180,156,TrySearch);
Btn("Buka produk katalog manual",790,20,316,()=>Shopee("https://shopee.co.id/"));Btn("Tambah produk manual",831,20,316,AddProduct);
Btn("Panduan",699,174,162,()=>MessageBox.Show("Login X lalu klik Start. Radar memilih satu dari lima draf Gemini dan membuka balasan di X. Tinjau dan kirim di X. Klik Start lagi untuk melanjutkan. Telegram hanya untuk notifikasi. Nilai draf adalah perkiraan kualitas teks, bukan prediksi klik. ≈ rata-rata sejak terbit, Δ perubahan dua pembacaan. Tanpa batas usia. Skor relatif berdasarkan prediksi laju interaksi, bukan persentase viral. Bobot model diperbarui saat tweet dibaca ulang. Radar terus berjalan setelah draf tersimpan. Saat terhubung listrik, aplikasi meminta Windows tetap aktif. Verifikasi, gangguan jaringan dan batas layanan bisa menghentikan proses.\n1. Pilih platform dan login langsung di situs. Jangan masukkan sandi di katalog.\n2. Klik API Gemini, simpan kunci lalu Tes AI. Biaya mengikuti paket Google.\n3. Untuk pencarian langsung, pilih Sumber Shopee, login Shopee dan Affiliate lalu Cari + link. Tutup dialog lama sebelum pencarian baru. Biarkan centang pencarian aktif. ID dan katalog tidak diperlukan. Contoh baris katalog manual (ganti URL):\nkopi,espresso | Grinder | https://shopee.co.id/product/123/456 | Cek ukuran gilingan.\n4. Uji tanpa centang. Verifikasi tautan dan komisi sebelum memakai kirim otomatis. Gunakan di tempat yang mengizinkan promosi. Satu sesi maksimal 30 langkah atau satu percobaan kirim. Jeda atau Stop tidak menghapus teks yang sudah ditempel.\n5. Teks postingan, draf dan informasi produk dikirim ke Gemini. Angka interaksi menentukan skor. AI menilai relevansi dan menulis balasan. Gambar dan video tidak diproses.","Radar Ramai"));
if(testing)folder=Path.Combine(Path.GetTempPath(),"RadarTest");Directory.CreateDirectory(folder);if(!testing)LoadModel();
using(var file=new StreamReader(typeof(App).Assembly.GetManifestResourceStream("shop.js")))shopCode=file.ReadToEnd();using(var sr=new StreamReader(typeof(App).Assembly.GetManifestResourceStream("engine.js")))engine=sr.ReadToEnd();
string f=Path.Combine(folder,"produk.txt");if(File.Exists(f)){var lines=File.ReadAllLines(f);if(lines.Length>=3){aid.Text=lines[0];decimal n;if(decimal.TryParse(lines[1],out n)&&n>=1&&n<=100)min.Value=n;list.Text=String.Join("\r\n",lines,2,lines.Length-2);}}
clock.Interval=650;clock.Tick+=(s,e)=>{if(active&&core!=P.Zero)V<Run>(core,29)(core,"window.ramai?.poll?.()",this);};
MakeX();web.Resize+=(s,e)=>Fit();Shown+=(s,e)=>{if(!shopOnly&&!testing)TelegramInit();Init();};
}
void Init(){try{Log("Menyiapkan browser...");Marshal.ThrowExceptionForHR(CreateCoreWebView2EnvironmentWithOptions(null,Path.Combine(folder,"Browser"),P.Zero,this));}catch(Exception e){Log(e.Message);}}
public int Ready(int hr,P p){try{Marshal.ThrowExceptionForHR(hr);Marshal.ThrowExceptionForHR(V<Create>(p,3)(p,web.Handle,this));}catch(Exception e){Log(e.Message);}return 0;}
public int OnMade(int hr,P p){try{Marshal.ThrowExceptionForHR(hr);controller=p;Marshal.AddRef(p);Marshal.ThrowExceptionForHR(V<Get>(p,25)(p,out core));Fit();if(testing){V<Nav>(core,6)(core,"<article style='height:300px'>saran kopi? 2000 suka</article>");clock.Interval=2300;clock.Tick+=(sender,args)=>{clock.Stop();P url;V<Get>(core,4)(core,out url);Log(Marshal.PtrToStringUni(url));var testcode=engine.Trim().Replace("if(location.protocol","if(false)return; //if(location.protocol")+"({aid:'123',list:'kopi | Grinder | https://shopee.co.id/product/123/456 | Cek ukuran.',min:50,auto:false,platform:0}); window.ramai.poll()";V<Run>(core,29)(core,"try{"+testcode+"}catch(e){String(e)}",this);};clock.Start();}else if(shopOnly)V<Nav>(core,5)(core,sendUrl==""?offerUrl:sendUrl);else OpenSite();}catch(Exception e){Log(e.Message);}return 0;}
void Fit(){if(WindowState==FormWindowState.Minimized||web.Width<20||web.Height<20)return;if(controller!=P.Zero)V<SetRect>(controller,6)(controller,web.ClientRectangle);}
void Exec(string code){if(core!=P.Zero)V<Run>(core,29)(core,code,null);}
void Stop(string msg){if(scanning)Awake(false);scanTimer.Stop();scanning=false;generation++;active=false;clock.Stop();if(sites.SelectedIndex!=3)Exec("window.ramai?.pauseScan?.()");Log(msg);}
void OpenSite(){if(core==P.Zero){Log("Browser belum siap.");return;}Stop(sites.SelectedIndex==3?"Login X lalu klik Start. X melarang skrip otomatis dan dapat menangguhkan akun.":"Login di "+sites.Text+" lalu pilih Mulai.");V<Nav>(core,5)(core,urls[sites.SelectedIndex]);}
void Shopee(string url){if(core==P.Zero)return;Stop("Login di Shopee atau buka produk. Kembali dengan Muat ulang.");V<Nav>(core,5)(core,url);}
void AddProduct(){
if(core==P.Zero)return;
P ptr;Marshal.ThrowExceptionForHR(V<Get>(core,4)(core,out ptr));string url=Marshal.PtrToStringUni(ptr);Marshal.FreeCoTaskMem(ptr);
url=url.Split('?','#')[0];
if(!System.Text.RegularExpressions.Regex.IsMatch(url,@"^https://shopee\.co\.id/(product/\d+/\d+|[^?#\s]+-i\.\d+\.\d+)$")){Log("Buka halaman produk shopee.co.id dahulu.");return;}
string name=Microsoft.VisualBasic.Interaction.InputBox("Nama produk sesuai halaman Shopee","Simpan produk","", -1,-1).Trim().Replace("|"," ");
if(name.Length==0)return;
string keys=Microsoft.VisualBasic.Interaction.InputBox("Kata kunci dipisah koma","Topik","",-1,-1).Trim().Replace("|"," ");
if(keys.Length==0)return;
list.Text=(list.Text.Trim()+"\r\n"+keys+" | "+name+" | "+url+" | Cek ukuran dan kompatibilitas dengan perangkat sebelum membeli.").Trim();
Save();Log("Produk ditambahkan. Klik Muat ulang untuk kembali ke beranda.");}
void Save(){File.WriteAllText(Path.Combine(folder,"produk.txt"),aid.Text+"\r\n"+min.Value+"\r\n"+list.Text);Log("Pengaturan tersimpan.");}
void Start(){shopPaused=false;if(sites.SelectedIndex==3){RunX();return;}if(core==P.Zero)return;if(shop!=null&&!shop.IsDisposed)shop.Hide();Stop("Memulai");Save();active=true;clock.Start();Exec(engine.Trim()+"("+json.Serialize(new {live=live.Checked,aid=live.Checked?"":aid.Text,list=live.Checked?"":list.Text,min=min.Value,auto=auto.Checked,platform=sites.SelectedIndex})+")");Log(auto.Checked?"Mode otomatis aktif":"Mode tinjau aktif");auto.Checked=false;}
public int Done(int hr,string value){if(scanning){ScanResult(value);return 0;}if(shopOnly){var t=pending;pending=null;if(t!=null)BeginInvoke(new Action(()=>t.TrySetResult(value)));return 0;}if(testing){File.AppendAllText("test-result.txt"," Browser "+hr+" "+value);BeginInvoke(new Action(Close));return 0;}if(!active)return 0;try{if(hr<0||value==null||value=="null"){Stop("Buka beranda dan tunggu sampai selesai dimuat.");return 0;}var d=json.Deserialize<Dictionary<string,object>>(value);Log(d["status"].ToString());if(d.ContainsKey("req")&&d["req"]!=null)Reply(d["req"],generation);}catch(Exception ex){Log(ex.Message);}return 0;}
async void Reply(object req,int g){try{var data=req as Dictionary<string,object>;string result=data!=null&&data.ContainsKey("live")&&object.Equals(data["live"],true)?await FindOffer(req,g):await Catalog(data);if(g==generation)Exec("window.ramai?.result?.("+result+")");}catch(Exception ex){if(g==generation)Stop(ex.Message);}}
static bool testing;[STAThread]static void Main(string[] args){ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;Application.EnableVisualStyles();if(args.Length>0&&args[0]=="--test"){try{testing=true;using(App a=new App()){if(a.engine.Length<5000)throw new Exception();File.WriteAllText("test-result.txt","Dashboard OK "+a.engine.Length);a.Opacity=0;a.ShowInTaskbar=false;var timeout=new Timer{Interval=12000};timeout.Tick+=(s,e)=>a.Close();timeout.Start();Application.Run(a);}}catch(Exception ex){File.WriteAllText("test-result.txt",ex.ToString());}return;}try{Application.Run(new App());}catch(Exception ex){MessageBox.Show(ex.Message,"Radar Ramai");}}
}

