const el=id=>document.getElementById(id)
let token='', generation=0, last=null, seen='', queue=Promise.resolve()
function pattern(answers){
 const times=[]
 for(const letter of answers){
  if(times.length)times.push(1100)
  for(let i=0;i<letter.charCodeAt(0)-64;i++){
   if(i)times.push(170)
   times.push(220)
  }
 }
 return times
}
function buzz(answers){
 const times=pattern(answers), current=generation
 if(!times.length)return
 queue=queue.then(()=>{
  if(current!==generation||document.hidden)return
  if(!navigator.vibrate?.(times)){
   el('notice').textContent='Vibrácie nie sú dostupné. Skontroluj nastavenia mobilu.'
   return
  }
  return new Promise(resolve=>setTimeout(resolve,times.reduce((a,b)=>a+b,0)+1200))
 })
}
function show(data){
 last=data
 const answers=data?.answers||[]
 el('answer').textContent=data?(answers.join(' + ')||'Bez odpovede'):'Čakám na otázku'
 el('answer').classList.toggle('ready',!!answers.length)
 el('stamp').textContent=data?'VÝSLEDOK · '+new Date(data.time).toLocaleTimeString('sk-SK'):'POSLEDNÝ VÝSLEDOK'
 el('detail').textContent=data?.text||''
 el('pattern').textContent=answers.map(a=>'•'.repeat(a.charCodeAt(0)-64)).join('  /  ')
 el('repeat').disabled=!answers.length
}
function leave(){
 generation++
 token=seen=''
 queue=Promise.resolve()
 navigator.vibrate?.(0)
 show(null)
 el('login').hidden=false
 el('session').hidden=true
 el('notice').textContent=''
}
async function poll(id,first=false){
 if(id!==generation)return
 try{
  const res=await fetch('/broker/result',{credentials:'omit',redirect:'error',headers:{Authorization:'Bearer '+token},signal:AbortSignal.timeout(7000)})
  if(id!==generation)return
  if(res.status===401){leave();el('notice').textContent='Neplatný kľúč na čítanie.';return}
  if(!res.ok)throw Error()
  const data=await res.json()
  if(id!==generation)return
  el('login').hidden=true
  el('session').hidden=false
  el('state').textContent='● Pripojené'
  if(data?.id!==last?.id)show(data)
  if(data&&seen!==data.id&&!document.hidden){
   seen=data.id
   if(!first&&el('sound').checked)buzz(data.answers)
  }
 }catch{
  if(id!==generation)return
  if(first){leave();el('notice').textContent='Server je nedostupný.';return}
  el('state').textContent='Obnovujem spojenie…'
  show(null)
 }
 setTimeout(()=>poll(id),1200)
}
document.querySelector('form').onsubmit=e=>{
 e.preventDefault()
 token=el('key').value.trim()
 el('key').value=''
 el('notice').textContent=''
 poll(++generation,true)
}
el('leave').onclick=leave
el('repeat').onclick=()=>buzz(last.answers)
el('test').onclick=()=>buzz(['A','C'])
