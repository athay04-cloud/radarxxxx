using System;
using System.IO;
using System.Net;
using System.Text;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using D=System.Collections.Generic.Dictionary<string,object>;
public partial class App{
string botKey="",peer="",pair="";long cursor;
DateTime expires;bool polling;Timer tgTimer=new Timer{Interval=3200};int session;
string tgFile{get{return Path.Combine(folder,"telegram-radar.bin");}}

[System.Runtime.InteropServices.DllImport("kernel32.dll")]static extern uint SetThreadExecutionState(uint flags);
void Awake(bool run){if(!testing)SetThreadExecutionState(run&&SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Online?0x80000001u:0x80000000u);}
void TelegramInit(){
Btn("Telegram",54,230,106,SettingsTg);
tgTimer.Tick+=(s,e)=>Poll();
FormClosed+=(s,e)=>{session++;tgTimer.Stop();};
if(testing)return;
try{var p=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(tgFile),null,DataProtectionScope.CurrentUser)).Split('\n');if(p.Length==2){botKey=p[0];peer=p[1];}}catch{}
}
string tgNotice="";
static string Problem(Exception ex){
var w=ex as WebException;
if(w==null)return ex is IOException||ex is UnauthorizedAccessException?"Penyimpanan lokal gagal. Periksa izin folder aplikasi.":"Respons tidak terbaca ("+ex.GetType().Name+").";
var http=w.Response as HttpWebResponse;
if(http!=null){int code=(int)http.StatusCode;http.Dispose();return HttpProblem(code);}
switch(w.Status){
case WebExceptionStatus.TrustFailure:return "Sertifikat tidak dipercaya. Periksa jam Windows dan jaringan.";
case WebExceptionStatus.SecureChannelFailure:return "TLS gagal. Periksa pembaruan Windows dan jaringan.";
case WebExceptionStatus.NameResolutionFailure:return "DNS gagal menemukan api.telegram.org.";
case WebExceptionStatus.Timeout:return "Telegram tidak menjawab dalam 20 detik.";
default:return "Koneksi api.telegram.org gagal ("+w.Status+").";}}
static string HttpProblem(int code){
switch(code){
case 401:case 404:return "HTTP "+code+" • Periksa token terbaru dari BotFather.";
case 403:return "HTTP 403 • Akses ditolak. Cek izin bot pada chat.";
case 407:return "HTTP 407 • Jaringan meminta login proxy.";
case 409:return "HTTP 409 • Tutup Radar lain dan periksa webhook bot.";
case 429:return "HTTP 429 • Tunggu sebelum mencoba lagi.";
default:return "Telegram HTTP "+code+". Coba lagi nanti.";}}
void SettingsTg(){
using(var f=new Form{Text="Telegram • Radar",ClientSize=new System.Drawing.Size(465,360),StartPosition=FormStartPosition.CenterParent,Font=Font}){
var l=new Label{Text=peer!=""?"Telegram terhubung. Draf dengan atau tanpa tautan dikirim ke chat pribadi.":"Buat bot khusus di @BotFather dengan /newbot. Tempel token di bawah, klik Hubungkan, lalu tekan Start di Telegram."};l.SetBounds(16,14,430,65);
var t=new TextBox{UseSystemPasswordChar=true};t.SetBounds(16,82,430,30);
var link=new Button{Text="Hubungkan"};link.SetBounds(16,123,136,36);
var test=new Button{Text="Tes alert",Enabled=peer!=""};test.SetBounds(159,123,136,36);
var clear=new Button{Text="Putuskan"};clear.SetBounds(302,123,144,36);
var hint=new Label{Text="Data tweet, skor, draf dan link Shopee dikirim ke Telegram. Token disimpan terenkripsi untuk pengguna Windows ini. Gunakan bot khusus tanpa webhook."};hint.SetBounds(16,171,433,84);
var help=new Label{Text="Jika browser tidak terbuka, salin perintah yang muncul di sini ke chat pribadi bot. Jangan bagikan kode ini."};help.SetBounds(16,252,435,51);
var cmd=new TextBox{ReadOnly=true};cmd.SetBounds(16,307,430,32);
f.Controls.AddRange(new Control[]{l,t,link,test,clear,hint,help,cmd});
link.Click+=async(s,e)=>{
string k=t.Text.Trim();if(!Regex.IsMatch(k,@"^\d+:[A-Za-z0-9_-]{20,}$")){l.Text="Periksa token dari BotFather.";return;}
link.Enabled=false;int old=session;string step="Token";tgNotice="";cmd.Clear();l.Text="Memeriksa token…";
try{var me=(D)await Api(k,"getMe",new{});step="Webhook";var hook=(D)await Api(k,"getWebhookInfo",new{});
if(old!=session||f.IsDisposed)return;
if(Convert.ToString(hook["url"])!=""){l.Text="Bot sudah memiliki webhook. Buat bot khusus Radar.";return;}
step="Penyimpanan";ResetTg();botKey=k;pair=Guid.NewGuid().ToString("N");expires=DateTime.UtcNow.AddMinutes(5);
t.Clear();tgTimer.Start();string url="https://t.me/"+me["username"]+"?start="+pair;
l.Text="Tekan Start di Telegram dalam 5 menit. Jangan bagikan tautan pemasangan.";test.Enabled=false;
help.Text="Buka @"+me["username"]+" di Telegram dan kirim perintah ini jika Start tidak muncul. Berlaku 5 menit.";cmd.Text="/start "+pair;
try{System.Diagnostics.Process.Start(url);}catch{l.Text="Token valid. Browser gagal terbuka. Gunakan perintah di bawah.";}
}catch(Exception ex){if(!f.IsDisposed)l.Text=step+" • "+Problem(ex);}finally{if(!f.IsDisposed)link.Enabled=true;}};
test.Click+=(s,e)=>{f.Close();NotifyDraft(null);};
clear.Click+=(s,e)=>{ResetTg();f.Close();Log("Telegram diputus.");};
var ui=new Timer{Interval=700};ui.Tick+=(s,e)=>{if(tgNotice!=""){l.Text=tgNotice;tgNotice="";}if(peer!=""&&!test.Enabled){cmd.Clear();help.Text="Pemasangan selesai.";l.Text="Telegram terhubung. Klik Tes alert.";test.Enabled=true;}};ui.Start();f.ShowDialog(this);ui.Dispose();}
}
void ResetTg(){session++;tgTimer.Stop();botKey=peer=pair="";cursor=0;if(File.Exists(tgFile))File.Delete(tgFile);}
static Task<object> Api(string key,string method,object payload){return Task.Run(()=>{
var j=new JavaScriptSerializer();var req=(HttpWebRequest)WebRequest.Create("https://api.telegram.org/bot"+key+"/"+method);
req.AllowAutoRedirect=false;req.Method="POST";req.ContentType="application/json";req.Timeout=20000;req.ReadWriteTimeout=20000;
var bytes=Encoding.UTF8.GetBytes(j.Serialize(payload));req.ContentLength=bytes.Length;
using(var s=req.GetRequestStream())s.Write(bytes,0,bytes.Length);
using(var resp=req.GetResponse())using(var rd=new StreamReader(resp.GetResponseStream())){var a=j.Deserialize<D>(rd.ReadToEnd());if(!object.Equals(a["ok"],true))throw new Exception();return a["result"];}
});}
static string Field(D d,string k){return d!=null&&d.ContainsKey(k)?Convert.ToString(d[k]):"";}
static D Obj(D d,string k){return d!=null&&d.ContainsKey(k)?d[k] as D:null;}
static string Private(D msg,D from){var chat=Obj(msg,"chat");string id=Field(chat,"id");return Field(chat,"type")=="private"&&id==Field(from,"id")?id:"";}

string sendUrl="";
async void Poll(){
if(polling||botKey=="")return;
if(DateTime.UtcNow>=expires){pair="";tgTimer.Stop();tgNotice="Waktu pemasangan habis.";Log("Waktu Telegram habis. Pasangkan ulang atau gunakan draf lokal.");return;}
int n=session;polling=true;
try{
var updates=(System.Collections.IEnumerable)await Api(botKey,"getUpdates",new{offset=cursor,timeout=0,allowed_updates=new[]{"message"}});
foreach(D u in updates){
if(n!=session||IsDisposed)return;cursor=Convert.ToInt64(u["update_id"])+1;
var m=Obj(u,"message");
if(pair!=""&&Field(m,"text")=="/start "+pair&&Private(m,Obj(m,"from"))!=""){
peer=Private(m,Obj(m,"from"));pair="";tgTimer.Stop();
File.WriteAllBytes(tgFile,ProtectedData.Protect(Encoding.UTF8.GetBytes(botKey+"\n"+peer),null,DataProtectionScope.CurrentUser));
Log("Telegram terhubung.");await Api(botKey,"sendMessage",new{chat_id=peer,text="Radar terhubung. Draf afiliasi akan muncul di sini."});return;}
}}catch(Exception ex){if(n==session&&!IsDisposed){tgNotice=Problem(ex);Log(tgNotice);}}finally{polling=false;}}
async void NotifyDraft(Entry e){
if(peer==""||botKey==""||testing)return;
int n=session;
string notification=e==null?"Tes Radar CTA. Notifikasi aktif.":"Radar CTA | Skor tweet "+e.score.ToString("0")+"/100\nhttps://x.com"+e.path+"\n\n"+e.body+"\n\nDraf di laptop\n"+e.draft;
try{await Api(botKey,"sendMessage",new{chat_id=peer,text=notification,link_preview_options=new{is_disabled=true}});
if(n==session&&!IsDisposed)Log("Notifikasi Telegram terkirim.");}
catch(Exception ex){if(n==session&&!IsDisposed)Log(Problem(ex));}}
}
