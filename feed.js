(cfg=>{
if(location.protocol!=='https:'||!/(^|\.)(facebook\.com|instagram\.com|threads\.net|threads\.com|x\.com|twitter\.com)$/.test(location.hostname))return
const isX=/(^|\.)(x|twitter)\.com$/.test(location.hostname)
if(isX!==(cfg.platform===3))return
if(isX)cfg.auto=false
if(globalThis.ramai){globalThis.ramai.pauseScan();globalThis.ramai.remove();delete globalThis.ramai}
let db={},pending,resolveAI
const chrome={storage:{local:{get:(key,cb)=>cb?cb({aid:cfg.aid,list:cfg.list,min:cfg.min}):db,set:o=>Object.assign(db,o)}},runtime:{sendMessage:m=>new Promise(resolve=>{pending=m.data;resolveAI=resolve})}}

if(globalThis.ramai){globalThis.ramai.hidden=!globalThis.ramai.hidden;if(globalThis.ramai.hidden)globalThis.ramai.pauseScan();return}
const host=globalThis.ramai=document.createElement('div')
host.style.cssText='position:fixed;right:14px;top:60px;z-index:2147483647'
document.body.append(host);host.hidden=true
const root=host.attachShadow({mode:'closed'})
root.innerHTML='<style>section{width:min(320px,85vw);max-height:78vh;overflow:auto;background:#fff;color:#163433;padding:18px;border-radius:18px;box-shadow:0 6px 40px #102b3840;font:14px/1.5 system-ui}b{font-size:20px}button,input,textarea{font:inherit;border:1px solid #ccdada;border-radius:9px;padding:7px;margin:4px 0;background:#eff5f4;color:inherit}button{cursor:pointer}input,textarea{width:100%;box-sizing:border-box;background:white}summary{cursor:pointer;margin:10px 0}#go,#paste{background:#006d60;color:white}#status{background:#fff2d9;padding:9px;border-radius:8px;margin:9px 0}small{display:block;white-space:pre-wrap}</style><section><button id="close" style="float:right">x</button><b>Radar Ramai AI</b><details open><summary>Produk & pengaturan</summary>ID Affiliate Shopee<input id="aid" inputmode="numeric">Produk per baris<small>Kata kunci | Nama | URL produk | Tips</small><textarea id="list" rows="5" placeholder="kopi,espresso | Grinder | URL panjang Shopee | Cek ukuran gilingannya."></textarea>Skor minimum (1-100)<input type="number" id="min" value="60" min="1" max="100"><button id="save">Simpan</button> <button id="demo">Simulasi</button></details><button id="test">Tes Gemini</button><br><label><input style="width:auto" id="auto" type="checkbox"> Kirim otomatis sekali (sesi berikutnya)</label><br><button id="go">Mulai / lanjut</button> <button id="stop">Berhenti</button><div id="status">Siapkan daftar produk dahulu.</div><small id="post"></small><textarea id="draft" rows="6" placeholder="Draf komentar"></textarea><button id="paste">Tempel ke kolom aktif</button> <button id="copy">Salin</button><small>Klik kolom komentar kosong pada postingan yang tepat, kemudian tekan Tempel. Mode otomatis berhenti setelah satu percobaan.</small></section>'
const $=id=>root.getElementById(id),say=t=>$('status').textContent=t
if(isX){
$('paste').hidden=true
root.querySelector('section>small:last-child').textContent='X • Salin draf, buka Balas pada postingan yang sesuai, lalu tinjau dan kirim sendiri.'
root.querySelector('label').style.display='none';root.querySelector('details').open=false
}
let timer,editor,items=[],steps,seen=new Set(),aid,min
chrome.storage.local.get(['aid','list','min'],o=>{for(const k of Object.keys(o))$(k).value=o[k];if(o.list)root.querySelector('details').open=false})
function config(){
aid=$('aid').value.trim();min=Number($('min').value)
if(cfg.live){items=[];return}
if(!/^\d+$/.test(aid)||!(min>=1&&min<=100))throw Error('Cek ID numerik dan skor.')
items=$('list').value.trim().split(/\n+/).map((line,i)=>{
const [keys,name,url,tip]=line.split('|').map(x=>x.trim())
if(!keys||!name||!tip||!/^https:\/\/shopee\.co\.id\/(product\/\d+\/\d+|[^?#\s]+-i\.\d+\.\d+)([?#]|$)/i.test(url))throw Error('Cek baris '+(i+1)+'. Gunakan URL panjang produk Shopee dan isi empat bagian.')
return {keys:keys.toLowerCase().split(',').map(k=>k.trim()).filter(Boolean),name,url:url.split(/[?#]/)[0],tip}
})
}
function score(t){
let total=0,found=false
for(const [label,w] of [['suka|likes?|reaksi|reactions?',1],['komentar|comments?|balasan|replies|reply',3],['dibagikan|kali dibagikan|shares?|reposts?|retweets?|posting ulang|memposting ulang',5]]){
const m=t.toLowerCase().match(new RegExp('([\\d.,]+)\\s*(rb|ribu|jt|juta|k|m)?\\s*(?:'+label+')\\b'))
if(m){found=true;total+=w*(m[2]?parseFloat(m[1].replace(',','.'))*(/^(jt|juta|m)$/.test(m[2])?1e6:1000):Number(m[1].replace(/\D/g,'')))}
}
return found?Math.min(100,Math.round(20*Math.log10(1+total))):null
}
function draft(p,key,id){
return 'Kalau soal '+key+', '+p.tip+' Salah satu opsi yang bisa dibandingkan adalah '+p.name+'.\nhttps://s.shopee.co.id/an_redir?origin_link='+encodeURIComponent(p.url)+'?&affiliate_id='+id+'&sub_id=radar-'+location.hostname.split('.').slice(-2)[0]+'-feed-organik-01'
}
host.pauseScan=stop;let epoch=0; function stop(){epoch++;clearInterval(timer);timer=null}
$('save').onclick=async()=>{stop();try{config();await chrome.storage.local.set({aid,min,list:$('list').value});seen.clear();say('Tersimpan di browser ini.');root.querySelector('details').open=false}catch(e){say(e.message)}}
$('demo').onclick=()=>{stop();const t='Ada saran buat seduh kopi? 1,2 rb suka 50 komentar';$('post').textContent=t;say('Simulasi · skor '+score(t)+'/100');$('draft').value=draft({name:'grinder manual',tip:'coba sesuaikan ukuran gilingan dengan metode seduh.',url:'contoh'},'kopi','0').split('https:')[0]+'[contoh tanpa tautan]'}

const ai=(teks,p)=>chrome.runtime.sendMessage({type:'ai',data:{teks,pilihan:[{nomor:1,nama:p.name,tips:p.tip}]}})
$('test').onclick=async()=>{
stop();say('Menguji AI tanpa mengirim...')
try{const a=await ai('Minta rekomendasi grinder kopi buat pemula dong',{name:'Grinder manual',tip:'Cek ukuran gilingan'})
say(a.error||'AI terhubung. '+a.alasan);$('draft').value=a.balasan||''}catch(e){say(e.message)}
}
let busy=false,auto=false
const pause=ms=>new Promise(resolve=>setTimeout(resolve,ms))
function one(el,q,re){
const nodes=[...el.querySelectorAll(q)].filter(n=>n.getClientRects().length&&n.closest('article,[role=article],[data-pressable-container]')===el&&re.test((n.getAttribute('aria-label')||n.placeholder||n.innerText||'').trim()))
return nodes.length===1?nodes[0]:null
}
async function scan(){
if(busy||!host.isConnected)return

if(document.hidden||++steps>30){stop();say('Pemindaian berhenti. Tekan lanjut untuk mulai lagi.');return}
let count=0,best=null
for(const el of document.querySelectorAll(isX?'article[data-testid="tweet"]':'article,[role=article],[data-pressable-container]')){
const r=el.getBoundingClientRect()
if(r.bottom<60||r.top>innerHeight||r.height<90)continue
count++
const body=()=>isX?el.querySelector('[data-testid="tweetText"]')?.innerText||'':el.innerText||''
const t=body()
if(!t.trim()||isX&&el.querySelector('[data-testid="placementTracking"]'))continue
const s=score(isX?Array.from(el.querySelectorAll('[role="group"][aria-label],button[aria-label]'),n=>n.getAttribute('aria-label')).join(' '):t+' '+Array.from(el.querySelectorAll('[aria-label]'),x=>x.ariaLabel).join(' '))
if(s===null)continue
best=Math.max(best||0,s)
const key=isX?(el.querySelector('a[href*="/status/"] time')?.closest('a')?.pathname||t):t.slice(0,120)
if(s<min||seen.has(key)||/bersponsor|sponsored|duka cita|meninggal|bencana/i.test(t))continue
const words=' '+t.toLowerCase().replace(/[^\p{L}\d]+/gu,' ')+' '
let matches=items.flatMap(p=>p.keys.filter(k=>words.includes(' '+k+' ')).map(k=>({p,k}))).sort((a,b)=>b.k.length-a.k.length)
if(cfg.live)matches=[{p:{name:'Penawaran Produk',tip:''},k:'topik'}]
if(!matches.length)continue
let {p,k}=matches[0]
seen.add(key);editor=null;el.scrollIntoView({block:'center'})
const run=epoch,valid=()=>epoch===run&&!document.hidden&&el.isConnected&&(isX?body()===t:el.innerText.startsWith(key))
busy=true
try{
say('AI membaca teks • skor '+s);$('post').textContent=t.slice(0,230)
const options=[...new Set(matches.map(m=>m.p))].slice(0,8)
const a=await chrome.runtime.sendMessage({type:'ai',data:{live:cfg.live,teks:t.slice(0,1800),pilihan:options.map((item,i)=>({nomor:i+1,nama:item.name,tips:item.tip}))}})
if(a.cocok===true&&!cfg.live){
if(!Number.isInteger(a.nomor)||!options[a.nomor-1]){say('AI belum memilih produk.');return}
p=options[a.nomor-1]
}
if(run!==epoch)return
if(a.error)throw Error(a.error)
if(valid()&&a.cocok!==true&&a.balasan){$('draft').value=a.balasan;host.hidden=false;stop();say('Draf tanpa tautan • '+a.alasan);return}
if(!valid()||a.cocok!==true||typeof a.balasan!=='string'||a.balasan.length<12||a.balasan.length>320||/https?|www\.|@|\.\w{2,}\b|\d{7}/i.test(a.balasan)){say('Dilewati • '+(a.alasan||'Konteks berubah'));return}
if(cfg.live){if(!a.link)throw Error('Tautan Shopee belum tersedia.');p.name=a.product}
const msg=a.balasan.trim()+'\n'+(cfg.live?a.link:draft(p,k,aid).split('\n').pop())
$('draft').value=msg;say('Skor '+s+' • '+p.name+' • '+a.alasan)
if(isX||!auto){host.hidden=false;stop();return}
const find=()=>one(el,'textarea,[contenteditable=true]',/komentar|comment|balas|reply/i)
if(!find()){
one(el,'button,[role=button]',/^(komentar|comment|balas|reply|beri komentar)$/i)?.click()
await pause(1500)
}
if(!valid())return
const box=find(),value=()=> (box.value??box.innerText).trim()
if(!box||value()){say('Kolom tidak pasti, dilewati.');return}
const id='sent:'+location.hostname+':'+Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(key)))).join('-')
if(localStorage.getItem('radar:'+id)|| (await chrome.storage.local.get(id))[id]||!valid()||value())return
box.focus()
if(!valid()||document.activeElement!==box||!document.execCommand('insertText',false,msg))throw Error('Gagal mengisi. Periksa draf.')
say('Akan dikirim dalam 5 detik. Tekan Berhenti untuk batal.')
await pause(5000)
if(run!==epoch)return
const send=()=>one(el,'button,[role=button]',/^(kirim|kirim komentar|post|posting|send|send comment|post comment|publish|terbitkan)$/i)
const btn=send()
if(!valid()||document.activeElement!==box||find()!==box||value()!==msg||!btn||btn.disabled||btn.ariaDisabled==='true'||$('draft').value!==msg)throw Error('Pengiriman dibatalkan. Cek kolom dan draf.')
await chrome.storage.local.set({[id]:true})
if(run!==epoch)return
if(!valid()||send()!==btn||find()!==box||value()!==msg)throw Error('Kolom berubah. Dibatalkan.')
localStorage.setItem('radar:'+id,'1');stop();btn.click();say('Tombol kirim diklik. Cek hasil di postingan. Tidak ada percobaan ulang.')
}catch(e){if(run===epoch){stop();say(e.message)}}
finally{busy=false}
return
}
say('Langkah '+steps+'/30 · '+count+' postingan · '+(best===null?'angka interaksi belum terbaca':'skor tertinggi '+best))
window.scrollBy(0,innerHeight*.68)
}
$('go').onclick=()=>{stop();try{config()}catch(e){say(e.message);return}auto=!isX&&$('auto').checked;$('auto').checked=false;steps=0;$('draft').value='';$('post').textContent='';timer=setInterval(scan,2800);scan()}
$('stop').onclick=()=>{stop();say('Berhenti.')}
$('close').onclick=()=>{stop();host.hidden=true}

$('copy').onclick=async()=>{try{await navigator.clipboard.writeText($('draft').value);say('Disalin.')}catch{$('draft').select();say('Tekan Ctrl+C.')}}
$('paste').onclick=()=>{
const t=$('draft').value
if(!t||!editor?.isConnected||!editor.getClientRects().length||(editor.value??editor.innerText).trim())return say('Klik dulu kolom komentar kosong yang terlihat.')
editor.focus()
say(document.execCommand('insertText',false,t)?'Periksa teks dan tujuan sebelum mengirim.':'Gunakan Salin lalu Ctrl+V.')
}

host.poll=()=>{const req=pending;pending=null;return {status:$('status').textContent,req}}
host.result=x=>{if(resolveAI)resolveAI(x)}
$('auto').checked=cfg.auto
$('go').click()
})
