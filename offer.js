((op,arg)=>{
if(location.pathname.startsWith('/verify/')||document.querySelector('iframe[src*="captcha"],[id="captcha"],[role="dialog"][aria-label*="Verifikasi"]')||/Verifikasi untuk melanjutkan|Halaman Tidak Tersedia/i.test(document.body?.innerText?.slice(0,700)||''))return 'blocked'
const market=location.origin==='https://shopee.co.id'
const custom=location.origin==='https://affiliate.shopee.co.id'&&/^\/offer\/custom_link\/?$/.test(location.pathname)
if(op==='status')return market?'market':custom?'custom':'other'
if(market||custom){
const visible=q=>[...document.querySelectorAll(q)].filter(n=>n.getClientRects().length&&!n.disabled)
const clean=s=>(s||'').trim().replace(/\s+/g,' ').toLowerCase()
const rendered=(root,q)=>[...root.querySelectorAll(q)].filter(n=>n.getClientRects().length)
const shortLinks=values=>[...new Set(values.flatMap(v=>String(v||'').match(/https:\/\/(?:s\.shopee\.co\.id|shopee\.ee)\/[A-Za-z0-9_-]+(?:\?[^\s"'<>]*)?/gi)||[]))]
function resultLinks(){
const fields=rendered(document,'textarea,input,a[href]')
const nodes=rendered(document,'[role="dialog"],.ant-modal-content,.el-dialog,[class*="modal-content"],[class*="modalContent"],[class*="dialog-content"]')
for(const btn of rendered(document,'button,[role=button]')){
if(!/^(salin link|salin tautan|copy link)$/i.test(clean(btn.innerText)))continue
let p=btn.parentElement
for(let i=0;i<8&&p&&p!==document.body;i++,p=p.parentElement){
if(/mohon salin link singkat|link dari link khusus|copy short link/i.test(p.innerText||'')){nodes.push(p);break}
}}
const dialogs=[...new Set(nodes)].filter(n=>/mohon salin link singkat|link dari link khusus|salin link|copy short link|copy link/i.test(n.innerText||''))
const scope=dialogs.length?dialogs:[document.body]
const values=scope.map(n=>n?.innerText)
for(const n of fields){
if(dialogs.length&&!dialogs.some(d=>d.contains(n)))continue
values.push(n.value,n.href,n.getAttribute?.('value'),n.textContent,n.getAttribute?.('data-clipboard-text'))
}
for(const d of dialogs)for(const n of rendered(d,'[data-clipboard-text]'))values.push(n.getAttribute('data-clipboard-text'))
return shortLinks(values)
}

if(custom){
const box=()=>visible('textarea').filter(n=>!n.readOnly)
const submit=()=>visible('button,[role=button]').filter(n=>/^(buat link|dapatkan link|ubah link|konversi link|generate link|get link|convert link)$/i.test(clean(n.innerText)))
if(op==='prepare'){
if(!/^https:\/\/shopee\.co\.id\/product\/\d+\/\d+$/.test(arg))return 'bad'
const a=box()
if(resultLinks().length)return 'occupied'
if(a.length!==1)return 'wait'
if(a[0].value.trim())return 'occupied'
const x=a[0];window.radarConvert={x,arg}
x.focus();Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype,'value').set.call(x,arg)
for(const t of ['input','change'])x.dispatchEvent(new Event(t,{bubbles:true}))
return 'prepared'
}
const s=window.radarConvert
if(!s||arg!==s.arg)return 'reset'
if(op==='convert'){
if(s.sent||!s.x.isConnected||s.x.value.trim()!==arg||resultLinks().length)return 'changed'
const buttons=submit();if(buttons.length!==1)return 'wait'
s.sent=true;buttons[0].click();return 'ok'
}
if(op==='converted'&&s.sent){
if(s.x.value.trim()&&s.x.value.trim()!==arg)return 'changed'
const links=resultLinks()
return links.length===1?links[0]:links.length>1?'ambiguous':'wait'
}
return 'wait'
}
if(op==='marketList'||op==='diagnose'||op==='reveal'){
const diagnose=op==='diagnose'
const fail=s=>diagnose?s:'wait'
if(/\/login|\/signup/.test(location.pathname))return fail('Shopee meminta login.')
const active=new URL(location.href)
if(!/^\/search\/?$/.test(active.pathname))return fail('Halaman belum berpindah ke hasil pencarian.')
const keyword=active.searchParams.get('keyword')||active.searchParams.get('q')
const normalize=t=>clean(t).normalize('NFKC')
if(!keyword||normalize(keyword)!==normalize(arg))return fail('Kata kunci di halaman berbeda dari pencarian.')
const body=document.body?.innerText||''
if(/tidak ada hasil|produk tidak ditemukan|tidak menemukan hasil/i.test(body))return diagnose?'Shopee menampilkan hasil kosong.':'empty'
if(op==='reveal'){
const grid=document.querySelector('.shopee-search-item-result__items,.shopee-search-item-result,[data-sqe="item"]')
if(grid)grid.scrollIntoView({block:'start'})
else window.scrollBy(0,Math.floor(window.innerHeight*.65))
return 'revealed'
}
const out=[],seen=new Set(),anchors=[...document.querySelectorAll('a[href]')]
let matched=0
function product(a){
try{
const u=new URL(a.href,location.href)
if(u.origin!==location.origin)return ''
const m=u.pathname.match(/(?:-i\.|^\/product\/)(\d+)[./](\d+)\/?$/)
return m?'https://shopee.co.id/product/'+m[1]+'/'+m[2]:''
}catch{return ''}
}
for(const a of anchors){
const href=product(a)
if(!href||seen.has(href))continue
matched++
let root=a.closest?.('[data-sqe="item"],.shopee-search-item-result__item,li')||a
if(root!==a&&[...root.querySelectorAll('a[href]')].some(n=>product(n)&&product(n)!==href))root=a
if(!a.getClientRects().length&&!root.getClientRects().length)continue
const txt=root.innerText||root.textContent||''
const img=root.querySelector('img[alt]')
const candidates=[a.title,a.getAttribute?.('aria-label'),img?.alt,root.querySelector('[data-sqe="name"],[data-sqe="item-name"]')?.textContent,...txt.split(/Rp\s*[\d.]/i)[0].split(/\n/)]
const label=candidates.map(x=>(x||'').split(/Rp\s*\d/i)[0].replace(/\s+/g,' ').trim()).filter(x=>x.length>=3&&/[a-z]/i.test(x)&&!(/^(rp\s*\d|diskon|gratis ongkir|\d+%|star\+?$|shopee mall$|terlaris$|produk$|product image|image$|https?:|tambah ke keranjang|sponsored$|iklan$)/i.test(x))).sort((a,b)=>b.length-a.length)[0]
if(!label)continue
seen.add(href);out.push({nama:label.slice(0,180),url:href})
if(out.length===12)break
}
if(diagnose)return 'Tautan halaman '+anchors.length+', URL produk '+matched+', judul terbaca '+out.length+'.'
return out.length?out:'wait'
}

if(op==='marketStart'){
const boxes=visible('input.shopee-searchbar-input__input,.shopee-searchbar input,input[role=combobox],input[type=search]').filter(n=>!n.readOnly)
if(boxes.length!==1)return 'wait'
const x=boxes[0],root=x.closest('.shopee-searchbar,form,[role=search]')
if(!root)return 'wait'
const buttons=[...root.querySelectorAll('button')].filter(n=>n.getClientRects().length&&!n.disabled);const icon=buttons.filter(n=>n.querySelector?.('svg.icon-search,.icon-search')||n.type==='submit'&&root.tagName==='FORM');const b=icon.length===1?icon:buttons
if(b.length!==1)return 'wait'
window.radarMarket={x,b:b[0],arg,typed:'',chars:Array.from(arg)}
x.focus()
Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set.call(x,'')
x.dispatchEvent(new Event('input',{bubbles:true}));return 'ready'
}
const s=window.radarMarket
if(!s||s.arg!==arg||s.sent||!s.x.isConnected||s.x.value!==s.typed)return 'changed'
if(op==='marketType'&&s.chars.length){
const ch=s.chars.shift();s.typed+=ch
Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set.call(s.x,s.typed)
s.x.dispatchEvent(new InputEvent('input',{bubbles:true,data:ch,inputType:'insertText'}))
return s.chars.length?'typing':'filled'
}
if(op==='marketGo'&&s.typed===arg&&s.b.isConnected&&!s.b.disabled){s.sent=true;s.b.click();return 'ok'}
return 'wait'
}

if(location.origin!=='https://affiliate.shopee.co.id'||!location.pathname.startsWith('/offer/product_offer'))return 'login'
const all=(q,r=document)=>[...r.querySelectorAll(q)].filter(n=>n.getClientRects().length)
const button=t=>all('button,[role=button],a,span,div').filter(n=>n.textContent?.trim()===t&&!Array.from(n.children).some(c=>c.textContent.trim()===t)).map(n=>n.closest('button,[role=button]')||n).filter(n=>!n.disabled)
const modals=()=>all('[role=dialog],.ant-modal-content,.el-dialog,[class*="modal-content"],[class*="modalContent"],[class*="dialog-content"]')
function cards(){
const out=[]
for(const b of new Set(button('Buat Link'))){
let p=b
for(let i=0;i<9&&p;i++,p=p.parentElement){
let label=p.innerText.trim()
if(!/Rp\s*[\d.]+/i.test(label))continue
if(label.split('Buat Link').length!==2||label.length>500)break
out.push({b,label:label.split(/Rp\s*\d/)[0].replace(/\s+/g,' ').trim().slice(0,150)})
break
}}
return out.filter(o=>o.label.length>3).slice(0,12)
}
const names=()=>cards().map(o=>o.label)
if(op==='search'){
if(modals().length)return 'close'
const fields=all('input').filter(x=>!x.disabled&&!x.readOnly&&/cari produk|nama produk/i.test(x.placeholder||x.getAttribute('aria-label')||''))
if(fields.length===1&&fields[0].value.trim().toLowerCase()===arg.toLowerCase()&&!all('[aria-busy=true],.ant-spin-spinning').length){
 const a=names()
 if(a.some(t=>t.toLowerCase().includes(arg.toLowerCase()))){window.radarOffer={same:true,q:arg,x:fields[0]};return a}
}
const bs=[...new Set(button('Cari'))]
if(bs.length!==1)return 'wait'
if(modals().length)return 'close'
let p=bs[0],inputs=fields.length===1?fields:[]
for(let i=0;!inputs.length&&i<8&&p;i++,p=p.parentElement){
inputs=all('input:not([type]),input[type=text],input[type=search]',p).filter(x=>!x.disabled&&!x.readOnly)
if(inputs.length)break
}
if(inputs.length!==1)return 'input'
const x=inputs[0]
if(!arg||arg.length>100)return 'input'
window.radarOffer={x,old:JSON.stringify(names()),same:x.value.trim()===arg,q:arg,chars:Array.from(arg),typed:'',sent:false}
x.focus()
if(x.value){
Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set.call(x,'')
x.dispatchEvent(new Event('input',{bubbles:true}))
}
return 'ready'
}
const state=window.radarOffer
if(!state)return 'reset'
if(op==='type'||op==='go'){
const x=state.x
if(!x.isConnected||x.disabled||x.readOnly||state.sent||modals().length||x.value!==state.typed||state.q!==arg)return 'changed'
if(op==='type'){
if(!state.chars.length)return 'changed'
const ch=state.chars.shift()
state.typed+=ch
Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set.call(x,state.typed)
x.dispatchEvent(new InputEvent('input',{bubbles:true,data:ch,inputType:'insertText'}))
if(state.chars.length)return 'typing'
x.dispatchEvent(new Event('change',{bubbles:true}))
return 'filled'
}

if(state.x.value.trim()!==state.q)return 'input'
const choices=[...new Set(button('Cari'))]
if(choices.length!==1)return 'input'
state.sent=true;choices[0].click();return 'ok'
}
if(op==='list'){
const a=names()
if(!a.length||(!state.same&&state.old===JSON.stringify(a))||all('[aria-busy=true],.ant-spin-spinning').length)return 'wait'
return a
}
if(op==='pick'){
if(state.x.value.trim().toLowerCase()!==state.q.toLowerCase()||all('[aria-busy=true],.ant-spin-spinning').length)return 'changed'
const a=cards().filter(o=>o.label===arg)
if(a.length!==1||modals().length)return 'ambiguous'
a[0].b.scrollIntoView({block:'center'});a[0].b.click();return 'ok'
}
if(op==='link'){
const urls=new Set()
for(const modal of modals()){
const values=[modal.innerText,...all('input,textarea,a',modal).map(n=>n.value||n.href||'')]
for(const v of values)for(const u of v.match(/https:\/\/(?:s\.shopee\.co\.id|shopee\.ee)\/[A-Za-z0-9_-]+(?:\?[^\s"'<>]*)?/gi)||[])urls.add(u)
}
return urls.size===1?[...urls][0]:'wait'
}
})


