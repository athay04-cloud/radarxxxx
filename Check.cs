using System;
using System.Web.Script.Serialization;
public partial class App{
static string MockResponse(object data,string reason){
var j=new JavaScriptSerializer();
return j.Serialize(new{candidates=new[]{new{finishReason=reason,content=new{parts=new object[]{new{thought=true,text="ignore"},new{text=j.Serialize(data)}}}}}});}
public static void Check(){
var link="https://s.shopee.co.id/TEST";
var test=new System.Collections.Generic.Dictionary<string,object>{{"balasan","Halo semua!"},{"link",link},{"cocok",true}};
string expected="Halo semua!\r\n"+link;
if(Compose(test)!=expected)throw new Exception("draft format");
Console.WriteLine("OK plain draft");
var intent=ReplyUrl(new Entry{path="/demo/status/123",draft=expected});
if(!intent.Contains("in_reply_to=123")||!intent.Contains(Uri.EscapeDataString(expected)))throw new Exception("reply intent");
Console.WriteLine("OK X intent with draft and link");
string[] fields={"balasan","tema","kebutuhan","kiasan","kata","alternatif"};
var data=new{promosi="ya",balasan="Semoga perjalanan lancar!",tema="hujan",kebutuhan="tetap kering",kiasan="",kata="jas hujan",alternatif="ponco"};
var p=ValidatePlan(DecodeAI(MockResponse(data,"STOP"),fields),"hujan",data.balasan);
if(Field(p,"kata")!="jas hujan"||!object.Equals(p["cocok"],true))throw new Exception("plan");
var sample=new{gaya="Observasi",skor="9,8,8,9,7,8,7",balasan="Isi tas ikut mandi tiap pulang kerja.",tema="hujan",kebutuhan="tas tetap kering",kiasan="",kata="cover tas",alternatif="pelindung tas"};
var weak=new{gaya="Umum",skor="4,2,3,4,3,2,2",balasan="Wah semoga sehat selalu ya.",tema="hujan",kebutuhan="",kiasan="",kata="",alternatif=""};
var f=new[]{"promosi","opsi1","opsi2","opsi3","opsi4","opsi5"};
var generated=DecodeAI(MockResponse(new{promosi="ya",opsi1=weak,opsi2=weak,opsi3=sample,opsi4=weak,opsi5=weak},"STOP"),f);
var pick=BestDraft(generated,"Kehujanan sampai isi tas basah");
if(Field(pick,"balasan")!=sample.balasan||Rating(sample.skor)!=825||Rating("11,2,2,2,2,2,2")!=-1)throw new Exception("rating "+Rating(sample.skor));
if(object.Equals(BestDraft(generated,"korban longsor")["cocok"],true))throw new Exception("sensitive");
generated["promosi"]="tidak";
if(object.Equals(BestDraft(generated,"Perdebatan bahasa daerah")["cocok"],true))throw new Exception("no promotion");
if(AddCTA(sample.balasan,"Klik sekarang!")!=sample.balasan||!AddCTA(sample.balasan,"Cek ukuran yang pas buat tasmu.").Contains("ukuran"))throw new Exception("CTA");
if(!Payload("test",data,f).Contains("opsi5"))throw new Exception("schema");
Console.WriteLine("OK 5 options, weights, sensitive, no promotion, CTA");
var body=Payload("test",data,fields);
if(!body.Contains("responseJsonSchema")||!body.Contains("systemInstruction")||body.Contains("x-goog-api-key"))throw new Exception("request");
var select=DecodeAI(MockResponse(new{nomor=1,fungsi="hujan"},"STOP"),new[]{"nomor","fungsi"});
if((int)select["nomor"]!=1)throw new Exception("selection");
bool blocked=false;
try{DecodeAI(MockResponse(data,"MAX_TOKENS"),fields);}catch{blocked=true;}
if(!blocked)throw new Exception("incomplete");
if(!GeminiError(429,"RequestsPerDay").Contains("harian")||!GeminiError(429,"TokensPerMinute").Contains("menit")||!GeminiError(400,"API_KEY_INVALID").Contains("ditolak"))throw new Exception("errors");
Console.WriteLine("OK schema, draft, selection, incomplete, quota, key");}}
class CheckGemini{public static void Main(){App.Check();}}
