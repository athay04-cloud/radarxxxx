const assert=require('node:assert/strict'),run=eval(require('fs').readFileSync('offer.js','utf8'))
const q='kacamata anti radiasi'
global.window={}
global.location=new URL('https://shopee.co.id/')
global.HTMLInputElement=global.HTMLTextAreaElement=class {set value(v){this.value=v}}
global.InputEvent=class extends Event{}
const el={isConnected:true,getClientRects:()=>[1],focus(){},dispatchEvent(){},value:''}
const input={...el,closest:()=>({querySelectorAll:()=>[go]})}
let clicks=0
const go={...el,click(){clicks++}}
const card={...el,innerText:'Kacamata anti radiasi\nRp120.000',href:'https://shopee.co.id/Kacamata-i.123.456?extra=1',querySelector:()=>null}
const box={...el}
const convert={...go,innerText:'Buat Link'}
global.document={querySelector:()=>null,body:{innerText:''},querySelectorAll:s=>s.startsWith('input.shopee')?[input]:s==='a[href]'?[card,card,{...card,href:'https://shopee.co.id/shop/2'},{...card,href:'https://example.com/spam-i.123.444'}]:s==='textarea'?[box]:s.startsWith('button')?[convert]:[]}
assert.equal(run('marketStart',q),'ready')
for(const ch of q)run('marketType',q)
assert.equal(input.value,q);assert.equal(run('marketGo',q),'ok')
location=new URL('https://shopee.co.id/search?keyword='+encodeURIComponent(q))
const url='https://shopee.co.id/product/123/456'
assert.deepEqual(run('marketList',q),[{nama:'Kacamata anti radiasi',url}])
assert.equal(run('marketList','laptop'),'wait')
location=new URL('https://affiliate.shopee.co.id/offer/custom_link')
document.body.innerText='https://s.shopee.co.id/OLD'
assert.equal(run('prepare',url),'occupied')
document.body.innerText=''
assert.equal(run('prepare',url),'prepared')
assert.equal(box.value,url)
assert.equal(run('convert',url),'ok')
assert.equal(clicks,2)
assert.equal(run('converted',url),'wait')
document.body.innerText='https://s.shopee.co.id/TEST'
assert.equal(run('converted',url),document.body.innerText)
document.body.innerText+=' https://s.shopee.co.id/EXTRA'
assert.equal(run('converted',url),'ambiguous')
console.log('OK market typing, product URL, keyword isolation, custom conversion, stale and ambiguous links')
document.body.innerText=''
location=new URL('https://shopee.co.id/search/?keyword=lilin+aromatik')
const split={...card,innerText:'',href:'/Lilin-i.100.101',closest:()=>({...el,innerText:'Lilin aromatik\nRp\n10.000',querySelectorAll:()=>[split],querySelector:()=>null})}
document.querySelectorAll=s=>s==='a[href]'?[split]:[]
assert.equal(run('marketList','lilin aromatik')[0].nama,'Lilin aromatik')
assert.match(run('diagnose','aromaterapi'),/berbeda/)
split.closest=()=>null
split.querySelector=s=>s==='img[alt]'?{alt:'Lilin aromatik vanilla'}:null
assert.equal(run('marketList','lilin aromatik')[0].nama,'Lilin aromatik vanilla')
split.querySelector=()=>null
assert.match(run('diagnose','lilin aromatik'),/URL produk 1, judul terbaca 0/)
document.body.innerText='Tidak ada hasil'
assert.equal(run('marketList','lilin aromatik'),'empty')
console.log('OK nested card, image title without price, mismatch, missing title, empty page')
location=new URL('https://affiliate.shopee.co.id/offer/custom_link')
const short='https://s.shopee.co.id/Example123'
const output={...el,disabled:true,value:short}
const dialog={...el,innerText:'Link dari Link Khusus (Custom Link)\nMohon salin link singkat\nSalin Link',querySelectorAll:()=>[],contains:n=>n===output}
const copy={...go,innerText:'Salin Link',parentElement:dialog}
document.body.innerText='https://s.shopee.co.id/OTHER'
document.querySelectorAll=sel=>sel.startsWith('button')?[copy]:sel==='textarea,input,a[href]'?[box,output]:[]
assert.equal(run('converted',url),short)
assert.equal(run('converted',url+'1'),'reset')
output.value=''
assert.equal(run('converted',url),'wait')
output.value=short
box.value=url+'2'
assert.equal(run('converted',url),'changed')
box.value=url
assert.equal(run('prepare',url),'occupied')
console.log('OK disabled result, dialog scoping, old link, product mismatch')
