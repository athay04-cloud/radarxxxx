using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;
public partial class App{
TextBox xt=new TextBox(),xd=new TextBox();
NumericUpDown[] xn={new NumericUpDown(),new NumericUpDown(),new NumericUpDown()};
ListBox xrank=new ListBox();
List<Control> other=new List<Control>(),only=new List<Control>();
void ToggleX(){log.SetBounds(20,sites.SelectedIndex==3?570:542,316,sites.SelectedIndex==3?118:145);side.AutoScrollPosition=Point.Empty;foreach(Control n in other)n.Visible=sites.SelectedIndex!=3;foreach(Control n in only)n.Visible=sites.SelectedIndex==3;}
void XNav(string u){if(core!=IntPtr.Zero)V<Nav>(core,5)(core,u);}
void MakeX(){
foreach(Control n in side.Controls)if(n.Top>=135&&n.Top<=514||n.Top>=790)other.Add(n);
int start=side.Controls.Count;
Btn("Start",136,20,84,RunX);Btn("Stop",136,110,88,()=>Stop("Radar dihentikan."));Btn("Minimalkan",136,204,132,()=>WindowState=FormWindowState.Minimized);
LabelAt("Indonesia • Semua usia • Skor adaptif",178,22,9);
scanTimer.Interval=12000;scanTimer.Tick+=(sender,args)=>TickX();
xt.ReadOnly=true;xt.Multiline=true;xt.ScrollBars=ScrollBars.Vertical;Add(xt,202,64);
LabelAt("Suka                  Balasan              Repost",272,22,9);
for(int i=0;i<3;i++){xn[i].ReadOnly=true;xn[i].Maximum=1000000000;xn[i].ThousandsSeparator=true;Add(xn[i],294,28,20+107*i,101);}
Btn("Buka tweet",330,20,179,()=>{var item=xrank.SelectedItem as Entry;if(item!=null&&item.path!=null){Stop("Pemindaian dijeda.");XNav("https://x.com"+item.path);}});Btn("Produk + draf",330,211,125,XDraft);
xrank.HorizontalScrollbar=true;Add(xrank,372,53);Add(rates,515,52);xrank.SelectedIndexChanged+=(s,e)=>{var p=xrank.SelectedItem as Entry;if(p!=null){DisplayX();if(xd.Text!=p.draft)xd.Text=p.draft;}};
xd.TextChanged+=(s,e)=>{var selected=xrank.SelectedItem as Entry;if(selected!=null)selected.draft=xd.Text;};xd.Multiline=true;xd.ScrollBars=ScrollBars.Vertical;Add(xd,430,73,20,225);
Btn("Salin",430,251,85,()=>{if(xd.TextLength>0)Clipboard.SetText(xd.Text);});
Btn("Buka di X",469,251,85,Review);
Btn("Tes AI",790,20,149,Test);Btn("API Gemini",790,176,160,Setup);
for(int i=start;i<side.Controls.Count;i++)only.Add(side.Controls[i]);ToggleX();
}

class Entry{
public string path,body,draft="";public bool attempted; public decimal[] v;public DateTime born,at;public double[] features,baseline,rate;public double score;public bool measured;
public override string ToString(){return (measured?"Δ ":"≈ ")+score.ToString("0")+" • "+Math.Max(1,(int)(DateTime.UtcNow-born).TotalMinutes)+" m • "+body.Replace("\n"," ").Replace("\r"," ");}
public void Update(double[] values,double age,DateTime now,App owner){
v=new decimal[]{(decimal)values[0],(decimal)values[1],(decimal)values[2]};
born=now.AddMinutes(-age);
double dt=(now-at).TotalMinutes;
if(baseline!=null&&dt<4.9&&measured)return;
measured=baseline!=null&&dt>=4.9;
rate=new double[4];
for(int i=0;i<4;i++)rate[i]=values[i]<0||(measured&&baseline[i]<0)?-1:Math.Max(0,values[i]-(measured?baseline[i]:0))/(measured?dt:Math.Max(1,age));
if(baseline==null||measured){
if(measured&&features!=null)owner.Learn(features,Math.Log(1+rate[0]+rate[1]+rate[2]));
baseline=values;at=now;
double a=Math.Log(1+age)/6;
features=new double[]{1,a,Math.Min(3,a*a),Math.Log(1+rate[0])/3,Math.Log(1+rate[1])/2,Math.Log(1+rate[2])/2,
Math.Log(1+Math.Max(0,rate[3]))/6,values[3]<0?1:0,values[2]/(values[0]+values[2]+10),values[1]/(values[0]+values[1]+10),Math.Log(1+values[0]+values[1]+values[2])/8,measured?1:0};
}
}
}
double[] weights={0.25,-0.28,-0.12,1.45,0.75,1.1,0.32,0,1.25,0.45,0.48,0};
int samples;
Random explore=new Random();
string modelFile{get{return System.IO.Path.Combine(folder,testing?"uji-model.json":"radar-laju-v1.json");}}
void LoadModel(){
try{var data=json.Deserialize<double[]>(System.IO.File.ReadAllText(modelFile));if(data.Length!=weights.Length+1)return;
for(int i=0;i<data.Length;i++)if(double.IsInfinity(data[i])||double.IsNaN(data[i]))return;
samples=(int)data[0];Array.Copy(data,1,weights,0,weights.Length);}catch{}}
double Estimate(double[] x){double y=0;for(int i=0;i<x.Length;i++)y+=weights[i]*x[i];return y;}
void Learn(double[] x,double y){
double norm=1;foreach(double v in x)norm+=v*v;
double error=Math.Max(-3,Math.Min(3,y-Estimate(x)));
for(int i=0;i<x.Length;i++)weights[i]+=0.24*error*x[i]/norm;
samples++;
try{var data=new List<double>{samples};data.AddRange(weights);System.IO.File.WriteAllText(modelFile,json.Serialize(data));}catch{Log("Model hanya tersimpan di memori sesi.");}}
void Choose(DateTime now){
var ready=new List<Entry>();foreach(var e in saved.Values)if((now-e.at).TotalMinutes>=4.9)ready.Add(e);
ready.Sort((a,b)=>b.score.CompareTo(a.score));
while(ready.Count>0&&checks.Count<3){int i=checks.Count==2?explore.Next(ready.Count):0;checks.Enqueue(ready[i].path);ready.RemoveAt(i);}
}
Timer scanTimer=new Timer();bool scanning,inflight;int miss,stuck;long lastY;
DateTime until,next;string target;Queue<string> checks=new Queue<string>();
Dictionary<string,Entry> saved=new Dictionary<string,Entry>();
Label rates=new Label();
void DisplayX(){
var e=xrank.SelectedItem as Entry;if(e==null)return;
xt.Text=e.body;for(int i=0;i<3;i++)xn[i].Value=Math.Min(xn[i].Maximum,e.v[i]);
rates.Text=(e.measured?"Terukur":"Rata-rata")+" / menit   "+e.rate[0].ToString("0.0")+" suka • "+e.rate[1].ToString("0.0")+" balasan\r\n"+(e.rate[3]<0?"Tayangan tak terbaca":e.rate[3].ToString("0.0")+" tayangan/menit")+" • "+e.rate[2].ToString("0.0")+" repost/menit";}
void RunX(){shopPaused=false;retry=DateTime.MinValue;
if(core==IntPtr.Zero){Log("Tunggu browser siap lalu klik Start.");return;}
Stop("Memantau beranda X tanpa kata kunci.");
saved.Clear();checks.Clear();xrank.Items.Clear();xt.Clear();xd.Clear();rates.Text="Menunggu tweet berbahasa Indonesia.";foreach(var n in xn)n.Value=0;
Awake(true);until=DateTime.UtcNow.AddHours(8);next=DateTime.UtcNow.AddMinutes(5).AddSeconds(12);scanning=true;inflight=false;stuck=miss=0;lastY=-1;target="/home";XNav("https://x.com/home");scanTimer.Start();}
void Advance(){
target=checks.Count>0?checks.Dequeue():"/home";stuck=0;lastY=-1;
if(!testing)XNav("https://x.com"+target);}
void TickX(){
if(!scanning)return;
var now=DateTime.UtcNow;
Awake(true);if(now>=until){Stop("Sesi 8 jam selesai. "+xrank.Items.Count+" kandidat.");return;}
if(inflight){if(++miss>6)Stop("Browser tidak merespons. Pulihkan jendela.");return;}
if(now>=next&&target=="/home"){
next=now.AddMinutes(5);
Choose(now);if(checks.Count==0)next=now.AddSeconds(30);
if(checks.Count>0){Log("Cek ulang kandidat teratas dan sampel pembanding.");Advance();return;}
}
inflight=true;miss=0;V<Run>(core,29)(core,@"(()=>{
if(location.origin!=='https://x.com')return {state:'wait'}
if(location.pathname.startsWith('/i/flow')||location.pathname==='/login'||document.querySelector('[data-testid=""loginButton""],[data-testid=""error-detail""],iframe[src*=""captcha""]'))return {state:'login'}
const home=location.pathname==='/home'
if(!home&&!/^\/\w+\/status\/\d+$/.test(location.pathname))return {state:'wait'}
function num(t){
const m=(t||'').toLowerCase().match(/(\d[\d.,]*)\s*(rb|ribu|jt|juta|k|m|b)?\b/)
if(!m)return 0
return Math.round(m[2]?parseFloat(m[1].replace(',','.'))*({rb:1e3,ribu:1e3,k:1e3,m:1e6,jt:1e6,juta:1e6,b:1e9}[m[2]]):Number(m[1].replace(/\D/g,'')))
}
const main=document.querySelector('[data-testid=""primaryColumn""]')?.innerText||''
if(/rate limit exceeded|batas (laju|permintaan)|too many requests|terlalu banyak permintaan/i.test(main))return {state:'limit'}
const root=document.querySelector('[data-testid=""primaryColumn""]')||document.querySelector('main')||document
const cells=[...root.querySelectorAll('article,[role=""article""],[data-testid=""tweet""],[data-testid=""cellInnerDiv""],a[href*=""/status/""] time')]
const articles=[...new Set(cells.map(n=>n.closest('article,[role=""article""],[data-testid=""tweet""]')||n.querySelector('article,[role=""article""],[data-testid=""tweet""]')||n.closest('[data-testid=""cellInnerDiv""]')).filter(Boolean))]
const rows=[],stats={lang:0,path:0,date:0,metrics:0,ad:0},seen=new Set()
for(const el of articles){
if(el.closest('[data-testid=""placementTracking""]')||el.querySelector('[data-testid=""placementTracking""]')){stats.ad++;continue}
const time=el.querySelector('time')
const anchor=time?.closest('a[href*=""/status/""]')||el.querySelector('a[href*=""/status/""]')
const url=anchor?.pathname?.match(/^\/\w+\/status\/\d+/)?.[0]
if(!url){stats.path++;continue}
if(seen.has(url)||(!home&&url!==location.pathname))continue
const txt=el.querySelector('[data-testid=""tweetText""]')||el.querySelector('div[lang]')
const text=(txt?.innerText||txt?.textContent||el.querySelector('video[aria-label]')?.getAttribute('aria-label')||'').trim()
const lang=txt?.lang||txt?.closest('[lang]')?.lang||''
const words=new Set(text.toLowerCase().match(/\b(yang|ini|itu|kok|aku|kamu|kita|banget|lag[i]|aja|gocek|amanah|padahal|mukanya|kena|macet|liburan|terhalang|suka|bisa|sudah|udah|kalo|kalau|bikin|sih|nggak|gak|gue|buat|dari|dengan|ternyata|sayang|gimana|mau|kalian|lagi|lihat|sampai|ada|wkwk+)\b/g)||[])
if(!text||(!/^(id|in)(-|$)/i.test(lang)&&words.size<2)){stats.lang++;continue}
let stamp=Date.parse(time?.dateTime||time?.getAttribute('datetime')||'')
if(!Number.isFinite(stamp)){const id=url.split('/').pop();if(id.length>=17)stamp=Number(BigInt(id)>>22n)+1288834974657}
const age=(Date.now()-stamp)/60000
if(!Number.isFinite(age)||age< -1){stats.date++;continue}
const group=el.querySelector('[role=""group""][aria-label]')?.getAttribute('aria-label')||''
const labels=[...el.querySelectorAll('button[aria-label],[role=""button""][aria-label],a[aria-label]')]
function count(key,pattern){
const btn=el.querySelector('[data-testid=""'+key+'""],[data-testid=""un'+key+'""]')||labels.find(b=>pattern.test(b.getAttribute('aria-label')))
if(btn){const label=btn.getAttribute('aria-label')||'';if(/\d/.test(label+btn.innerText))return num(label)||num(btn.innerText)}
const segment=group.split(/,\s+|;\s*/).find(s=>pattern.test(s))
return segment?num(segment):btn?0:-1
}
const likes=count('like',/\b(likes?|suka|menyukai|disukai)\b/i),replies=count('reply',/\b(replies|reply|balas|balasan)\b/i),shares=count('retweet',/\b(reposts?|retweets?|posting ulang|memposting ulang)\b/i)
const views=count('analytics',/\b(views?|tayangan|dilihat|penayangan)\b/i)
if(likes<0||replies<0||shares<0){stats.metrics++;continue}
seen.add(url);rows.push({url,text:text.slice(0,1200),likes,replies,shares,views,age:Math.max(0,age)})
}
let sc=document.scrollingElement||document.documentElement
for(let n=articles[0]?.parentElement||root;n&&n!==document;n=n.parentElement){
if(n.scrollHeight>n.clientHeight+50&&/auto|scroll/.test(getComputedStyle(n).overflowY)){sc=n;break}}
let y=sc.scrollTop||0
if(home){
const step=Math.max(380,(sc.clientHeight||innerHeight)*.75)
sc.scrollTop=y+step
if(sc.scrollTop===y){const bottom=articles.at(-1);if(bottom)bottom.scrollIntoView({block:'start'});else window.scrollBy(0,step)}
}
return {state:location.pathname,y,n:articles.length,rows,stats,owner:document.querySelector('a[data-testid=""AppTabBar_Profile_Link""]')?.pathname||''}
})()",this);}
void ScanResult(string raw){
inflight=false;
try{
var d=json.Deserialize<D>(raw??"null");string state=d==null?"wait":d["state"].ToString();
if(state=="login"||state=="limit"){Stop("Login, verifikasi atau batas X. Periksa halaman.");return;}
if(state!=target){if(++stuck>=4){if(target!="/home")Advance();else Stop("Beranda tidak terbaca. Periksa X.");}return;}
DateTime now=DateTime.UtcNow;bool got=false;
var previous=xrank.SelectedItem as Entry;
foreach(D r in (System.Collections.IEnumerable)d["rows"]){
string path=r["url"].ToString();double age=Convert.ToDouble(r["age"]);
if(age<0||!System.Text.RegularExpressions.Regex.IsMatch(path,@"^/\w+/status/\d+$")||(target!="/home"&&path!=target))continue;
Entry e;if(!saved.TryGetValue(path,out e))e=new Entry{body=r["text"].ToString(),path=path};
e.Update(new double[]{Convert.ToDouble(r["likes"]),Convert.ToDouble(r["replies"]),Convert.ToDouble(r["shares"]),Convert.ToDouble(r["views"])},age,now,this);
saved[path]=e;got=true;
}
var items=new List<Entry>();foreach(var p in new List<string>(saved.Keys)){
var e=saved[p];if(e.attempted&&(now-e.at).TotalHours>1){saved.Remove(p);continue;}e.score=100/(1+Math.Exp(1.7-Estimate(e.features)));items.Add(e);}
items.Sort((a,b)=>b.score.CompareTo(a.score));xrank.BeginUpdate();xrank.Items.Clear();
foreach(var e in items){xrank.Items.Add(e);if(xrank.Items.Count>=100)break;}
if(xrank.Items.Count>0)xrank.SelectedIndex=previous!=null&&xrank.Items.Contains(previous)?xrank.Items.IndexOf(previous):0;
else{xt.Clear();rates.Text="Belum ada tweet berbahasa Indonesia yang terbaca.";foreach(var n in xn)n.Value=0;}
xrank.EndUpdate();
if(target=="/home"&&!drafting){for(int k=0;k<items.Count;k++){if(!opened.Contains(items[k].path)&&!items[k].attempted&&items[k].draft==""){AutoDraft(items[k]);break;}}}
if(target!="/home"){if(got||++stuck>=3){Advance();if(target=="/home")next=DateTime.UtcNow.AddMinutes(5);}return;}
long y=Convert.ToInt64(d["y"]);stuck=y==lastY?stuck+1:0;lastY=y;
if(stuck>=6){Log("Beranda tidak bergerak. Menunggu siklus berikutnya.");stuck=0;XNav("https://x.com/home");return;}
string summary="Kartu "+d["n"]+" | terbaca "+saved.Count+" | sampel "+samples;
if(d.ContainsKey("stats")){var stats=(D)d["stats"];summary+=" | dilewati: bahasa/teks "+stats["lang"]+", angka "+stats["metrics"]+", URL "+stats["path"]+", waktu "+stats["date"]+", iklan "+stats["ad"];}
Log(summary);
}catch(Exception ex){Stop("Gagal membaca X. "+ex.Message);}}
static string Compose(D a){
if(!a.ContainsKey("link")||!a.ContainsKey("balasan")||!a.ContainsKey("cocok")||!object.Equals(a["cocok"],true))return "";
string link=Convert.ToString(a["link"]),body=Convert.ToString(a["balasan"]).Trim();
if(!System.Text.RegularExpressions.Regex.IsMatch(link,@"^https://(s\.shopee\.co\.id|shopee\.ee)/[a-zA-Z0-9_-]+(\?[^\s]+)?$")||body.Length<5||body.Length>205||System.Text.RegularExpressions.Regex.IsMatch(body,@"https?:|www\.|@"))return "";
return body+"\r\n"+link;
}
static string ReplyUrl(Entry e){return "https://x.com/intent/tweet?in_reply_to="+System.IO.Path.GetFileName(e.path)+"&text="+Uri.EscapeDataString(e.draft);}
readonly HashSet<string> opened=new HashSet<string>();
void OpenDraft(Entry e){
if(e==null||String.IsNullOrWhiteSpace(e.draft)||!System.Text.RegularExpressions.Regex.IsMatch(e.path??"", @"^/\w+/status/\d+$")){Log("Tujuan tidak valid. Draf tidak dibuka.");return;}
Stop("Draf dibuka di X. Klik Balas di X, lalu Start untuk melanjutkan.");
opened.Add(e.path);
if(!xrank.Items.Contains(e))xrank.Items.Insert(0,e);
xrank.SelectedItem=e;xd.Text=e.draft;
XNav(ReplyUrl(e));NotifyDraft(e);}
void Review(){var e=xrank.SelectedItem as Entry;if(e==null||string.IsNullOrWhiteSpace(e.draft)){Log("Pilih postingan dengan draf terlebih dahulu.");return;}
Stop("Periksa tujuan dan isi balasan sebelum mengirim.");XNav(ReplyUrl(e));}
bool drafting;DateTime retry=DateTime.MinValue;
async void AutoDraft(Entry item){
if(drafting||item.attempted||item.draft!=""||DateTime.UtcNow<retry)return;
item.attempted=true;drafting=true;
int run=generation;
try{if(testing)return;
var offer=json.Deserialize<D>(await FindOffer(new D{{"teks",item.body}},run));
if(run!=generation||item.draft!="")return;
string affiliate=Compose(offer);
if(affiliate!=""){
item.draft=affiliate;
OpenDraft(item);return;
}
item.draft=Field(offer,"balasan");
if(item.draft!="")OpenDraft(item);
Log(Field(offer,"alasan"));
}catch(Exception err){retry=DateTime.UtcNow.AddSeconds(45);if(run==generation)Log("Draf belum siap. "+err.Message);}
finally{drafting=false;if(run==generation&&xrank.SelectedItem==item&&xd.Text=="")xd.Text=item.draft;}
}
async void XDraft(){if(drafting){Log("Pencarian sedang berjalan.");return;}string t=xt.Text.Trim();if(t==""){Log("Tempel teks postingan dahulu.");return;}
Stop("Memeriksa kecocokan produk...");int g=generation;drafting=true;try{var a=json.Deserialize<D>(await FindOffer(new D{{"teks",t}},g));if(g!=generation||xt.Text.Trim()!=t)return;if(Compose(a)!=""){xd.Text=Compose(a);}else{xd.Text=Field(a,"balasan");Log(Field(a,"alasan"));}var selected=xrank.SelectedItem as Entry;if(selected!=null&&xd.Text!="")OpenDraft(selected);}catch(Exception e){if(g==generation)Log(e.Message);}finally{drafting=false;}}
}
