using System;
using System.Net;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using D=System.Collections.Generic.Dictionary<string,object>;
public partial class App {
const string modelName="gemini-3.1-flash-lite";
static string keyPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RadarRamaiDesktop","gemini.dat");
static string ReadKey(){
if(!File.Exists(keyPath))return "";
try{return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(keyPath),null,DataProtectionScope.CurrentUser));}
catch{throw new Exception("Kunci tidak dapat dibaca. Simpan ulang di API Gemini.");}}
void Setup(){
using(var f=new Form{Text="Radar Gemini  /  API Gemini",ClientSize=new Size(460,286),Font=Font,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
var box=new TextBox{UseSystemPasswordChar=true,MaxLength=512};box.SetBounds(18,141,422,30);
var info=new Label{Text="Gemini 3.1 Flash-Lite    /    "+(File.Exists(keyPath)?"Kunci tersimpan":"Belum ada kunci")+"\r\n\r\nRadar mengirim teks postingan, draf dan informasi produk ke Gemini. Biaya mengikuti paket Google. Kunci dienkripsi untuk akun Windows ini.\r\n\r\nMasukkan API key baru"};info.SetBounds(18,10,424,130);
var url=new LinkLabel{Text="Buka Google AI Studio",AutoSize=true,Left=18,Top=178};
url.Click+=(s,e)=>{try{System.Diagnostics.Process.Start("https://aistudio.google.com/apikey");}catch{MessageBox.Show("https://aistudio.google.com/apikey");}};
var save=new Button{Text="Simpan",Left=18,Top=225,Width=125,Height=38};
var remove=new Button{Text="Hapus kunci",Left=157,Top=225,Width=140,Height=38};
var close=new Button{Text="Batal",Left=312,Top=225,Width=128,Height=38,DialogResult=DialogResult.Cancel};
save.Click+=(s,e)=>{string k=box.Text.Trim();if(!System.Text.RegularExpressions.Regex.IsMatch(k,@"^(?!sk-)[A-Za-z0-9._~-]{20,512}$")){MessageBox.Show(f,"Periksa format API key Gemini.");return;}
try{Directory.CreateDirectory(Path.GetDirectoryName(keyPath));File.WriteAllBytes(keyPath,ProtectedData.Protect(Encoding.UTF8.GetBytes(k),null,DataProtectionScope.CurrentUser));box.Clear();Log("Kunci API tersimpan. Klik Tes AI.");f.Close();}catch{MessageBox.Show(f,"Kunci gagal disimpan.");}};
remove.Click+=(s,e)=>{if(MessageBox.Show(f,"Hapus kunci dari Radar di laptop ini?","API Gemini",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
try{File.Delete(keyPath);Log("Kunci lokal dihapus.");f.Close();}catch{MessageBox.Show(f,"Gagal menghapus kunci.");}};
f.Controls.AddRange(new Control[]{box,info,url,save,remove,close});f.AcceptButton=save;f.CancelButton=close;f.ShowDialog(this);}}
static string Payload(string task,object input,string[] fields){
var j=new JavaScriptSerializer();var props=new D();
var optionProps=new D();foreach(string name in optionKeys)optionProps[name]=new{type="string"};
foreach(string field in fields){
if(Array.IndexOf(optionsAI,field)>=0)props[field]=new{type="object",properties=optionProps,required=optionKeys};
else props[field]=new {type=field=="nomor"?"integer":"string"};}
return j.Serialize(new{
systemInstruction=new{parts=new[]{new{text=common+task}}},
contents=new[]{new{role="user",parts=new[]{new{text=j.Serialize(input)}}}},
generationConfig=new{maxOutputTokens=2600,responseMimeType="application/json",responseJsonSchema=new{type="object",properties=props,required=fields},thinkingConfig=new{thinkingLevel="MINIMAL"}}});}
static string GeminiError(int code,string raw){
if(code==429){
if(raw.IndexOf("PerDay",StringComparison.OrdinalIgnoreCase)>=0)return "Gemini 429. Kuota harian tercapai. Cek Google AI Studio.";
if(raw.IndexOf("PerMinute",StringComparison.OrdinalIgnoreCase)>=0)return "Gemini 429. Batas per menit tercapai. Tunggu sebelum mencoba lagi.";
return "Gemini 429. Cek kuota dan batas permintaan proyek di Google AI Studio.";}
if(code==401||raw.Contains("API_KEY_INVALID")||raw.Contains("API_KEY_EXPIRED"))return "Kunci Gemini ditolak. Periksa API Gemini.";
if(code==403)return "Gemini 403. Periksa izin kunci dan akses proyek.";
if(code==404)return "Model Gemini tidak tersedia untuk proyek ini.";
if(code>=500)return "Layanan Gemini bermasalah. Coba lagi nanti.";
return "Gemini HTTP "+code+". Periksa konfigurasi permintaan dan proyek.";}
static D DecodeAI(string raw,string[] fields){
var j=new JavaScriptSerializer();var r=j.Deserialize<D>(raw);
if(r==null||!r.ContainsKey("candidates")||r["candidates"]==null)throw new Exception("Gemini tidak memberikan kandidat jawaban.");
foreach(D msg in (System.Collections.IEnumerable)r["candidates"]){
if(Field(msg,"finishReason")!="STOP"||!msg.ContainsKey("content"))throw new Exception("Jawaban Gemini terhenti atau dibatasi.");
var content=(D)msg["content"];var output=new StringBuilder();
if(!content.ContainsKey("parts"))continue;
foreach(D part in (System.Collections.IEnumerable)content["parts"]){
if(part.ContainsKey("thought")&&object.Equals(part["thought"],true))continue;
output.Append(Field(part,"text"));}
if(output.Length==0)continue;
var result=j.Deserialize<D>(output.ToString());
foreach(var key in fields)if(result==null||!result.ContainsKey(key)||(key=="nomor"?!(result[key] is int):Array.IndexOf(optionsAI,key)>=0?!(result[key] is D):!(result[key] is string)))throw new Exception("Format respons Gemini tidak sesuai.");
return result;}
throw new Exception("Tidak ada teks dari Gemini.");}
static async Task<D> Generate(string task,object input,params string[] fields){
var key=ReadKey();if(key=="")throw new Exception("Klik API Gemini dan simpan kunci terlebih dahulu.");
using(var client=new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})){
client.Timeout=TimeSpan.FromSeconds(45);
client.DefaultRequestHeaders.Add("x-goog-api-key",key);
try{
using(var data=new System.Net.Http.StringContent(Payload(task,input,fields),Encoding.UTF8,"application/json"))
using(var response=await client.PostAsync("https://generativelanguage.googleapis.com/v1beta/models/"+modelName+":generateContent",data).ConfigureAwait(false)){
int code=(int)response.StatusCode;
if(!response.IsSuccessStatusCode)throw new Exception(GeminiError(code,await response.Content.ReadAsStringAsync().ConfigureAwait(false)));
return DecodeAI(await response.Content.ReadAsStringAsync().ConfigureAwait(false),fields);}}
catch(TaskCanceledException){throw new Exception("Gemini belum merespons dalam 45 detik.");}
catch(System.Net.Http.HttpRequestException){throw new Exception("Tidak dapat terhubung ke Google Gemini.");}
catch(ArgumentException){throw new Exception("Respons Gemini tidak terbaca.");}
}}
}

