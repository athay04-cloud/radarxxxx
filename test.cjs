const assert=require('node:assert/strict'),run=eval(require('fs').readFileSync('offer.js','utf8'))
global.window={}; global.location={origin:'https://affiliate.shopee.co.id',pathname:'/offer/product_offer'}
let clicked=0
const el={getClientRects:()=>[1],children:[]}
const input={...el,placeholder:'Cari Produk dengan Komisi Ekstra',value:'kopi'}
const b={...el,textContent:'Buat Link',innerText:'Buat Link',closest:()=>b,scrollIntoView(){},click(){clicked++},parentElement:{innerText:'Kopi Hitam Bubuk Robusta Gunung Lawu Original Berat 1 Kg Rp48.000 Buat Link'}}
const modal={...el,innerText:'https://s.shopee.co.id/TEST',querySelectorAll:()=>[]}
global.document={querySelector:()=>null,querySelectorAll:q=>q==='input'?[input]:q.startsWith('button')?[b]:clicked&&q.includes('dialog')?[modal]:[]}
let names=run('search','kopi')
assert.match(names[0],/^Kopi Hitam/)
assert.equal(run('pick','Susu'),'ambiguous')
input.value='teh';assert.equal(run('pick',names[0]),'changed')
input.value='kopi';assert.equal(run('pick',names[0]),'ok')
assert.equal(clicked,1);assert.equal(run('link'),modal.innerText)
modal.innerText+=' https://s.shopee.co.id/OTHER';assert.equal(run('link'),'wait')
console.log('OK cards, changed query, unique link')

clicked=0
let submits=0
let events=[]
const cari={...el,textContent:'Cari',closest:()=>cari,click(){submits++}}
global.HTMLInputElement=class {set value(v){this.value=v}}
global.InputEvent=class extends Event{}
Object.assign(input,{isConnected:true,focus(){},dispatchEvent(e){if(e.type==='input')events.push(this.value)}})
document.querySelectorAll=q=>q==='input'?[input]:q.startsWith('button')?[b,cari]:[]
const query='jas hujan'
assert.equal(run('search',query),'ready')
for(let i=1;i<=query.length;i++){
 assert.equal(run('type',query),i===query.length?'filled':'typing')
 assert.equal(input.value,query.slice(0,i))
 assert.equal(submits,0)
}
assert.deepEqual(events,['','j','ja','jas','jas ','jas h','jas hu','jas huj','jas huja','jas hujan'])
assert.equal(run('go',query),'ok')
assert.equal(run('go',query),'changed')
assert.equal(submits,1)
assert.equal(run('search','helm'),'ready')
input.value='edit'
assert.equal(run('type','helm'),'changed')
assert.equal(input.value,'edit')
location.pathname='/verify/traffic/error'
for(let op of ['search','type','go','list','pick','link'])assert.equal(run(op,'helm'),'blocked')
assert.equal(submits,1)
console.log('OK incremental input, one submit, user edit preserved, verification paused')
