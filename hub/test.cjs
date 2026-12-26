const {chromium}=require('playwright')
const assert=require('node:assert/strict')
const read='a'.repeat(40),write='b'.repeat(40)
const server=require('child_process').spawn(process.execPath,['server.mjs'],{env:{...process.env,PORT:'18187',READ_TOKEN:read,WRITE_TOKEN:write}})
const url='http://127.0.0.1:18187/broker'
async function call(t,answers){
 return (await fetch(url+'/result',{method:answers?'POST':'GET',headers:{Authorization:'Bearer '+t},body:answers?JSON.stringify({answers,text:'Ukážka'}):undefined})).status
}
async function test(){
 const browser=await chromium.launch({executablePath:process.env.CHROME||'/usr/bin/chromium',args:['--no-sandbox']})
 try{
 const p=await browser.newPage({viewport:{width:360,height:740}})
 p.setDefaultTimeout(6000)
 await p.addInitScript(()=>{window.calls=[];navigator.vibrate=v=>{calls.push(v);return true}})
 await p.goto(url)
 assert.equal(await call(write),401)
 assert.equal(await call(read,['A']),401)
 assert.equal(await call(write,['X']),400)
 assert.equal(await call(write,['A','A']),400)
 await p.fill('#key',read)
 await p.click('form button')
 await p.waitForSelector('#session',{state:'visible'})
 assert.equal(await call(write,['A','C']),204)
 await p.waitForFunction(()=>window.calls.length===1)
 assert.equal(await p.innerText('#answer'),'A + C')
 await p.waitForTimeout(1400)
 assert.deepEqual(await p.evaluate(()=>calls),[[220,1100,220,170,220,170,220]])
 assert.equal(await call(write,[]),204)
 await p.waitForFunction(()=>document.querySelector('#answer').textContent==='Bez odpovede')
 assert.equal(await p.evaluate(()=>calls.length),1)
 assert.equal(await call(write,['B']),204)
 await p.waitForFunction(()=>window.calls.length===2)
 assert.deepEqual(await p.evaluate(()=>calls[1]),[220,170,220])
 assert(await p.evaluate(()=>document.body.scrollWidth<=360))
 console.log('OK')
 }finally{await browser.close()}
}
test().finally(()=>server.kill())
