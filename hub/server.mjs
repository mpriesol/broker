import http from 'node:http'
import {randomUUID,timingSafeEqual} from 'node:crypto'
import {readFileSync} from 'node:fs'
const {READ_TOKEN:read,WRITE_TOKEN:write,PORT=8080}=process.env
if(![read,write].every(t=>typeof t==="string"&&/^[A-Za-z0-9_-]{32,128}$/.test(t))||read===write) throw Error('Nastav dva rôzne tokeny s dĺžkou aspoň 32 znakov.')
const files=new Map(['index.html','app.js','style.css'].map((name,i)=>[i?'/'+name:'/',[readFileSync(new URL(name,import.meta.url)),['html','javascript','css'][i]]]))
let last, expiration
const readers = new Set()
http.createServer(async(req,res)=>{
 res.setHeader('Cache-Control','no-store')
 res.setHeader('Content-Security-Policy',"default-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'")
 res.setHeader('X-Content-Type-Options','nosniff')
 const end=(code,data)=>{res.writeHead(code,{'Content-Type':'application/json'});res.end(JSON.stringify(data))}
 const file = req.url === '/broker' ? files.get('/') :
  req.url.startsWith('/broker/') && files.get(req.url.slice(7))
 if(file && req.method==='GET'){
  res.writeHead(200,{'Content-Type':'text/'+file[1]+'; charset=utf-8'})
  return res.end(file[0])
 }
 if(req.url!='/broker/result'||!['GET','POST'].includes(req.method))return end(404)
 const post=req.method==='POST'
 const actual=Buffer.from(req.headers.authorization||''),expected=Buffer.from('Bearer '+(post?write:read))
 if(actual.length!==expected.length||!timingSafeEqual(actual,expected))return end(401)
 if(!post){
  if(req.headers['x-last-result'] !== (last?.id ?? '-'))return end(200,last??null)
  if(readers.size>=32)return end(429)
  const reply=()=>end(200,last??null)
  readers.add(reply)
  const timer=setTimeout(()=>{readers.delete(reply);reply()},20000)
  res.on('close',()=>{clearTimeout(timer);readers.delete(reply)})
  return
 }
 try{
  let body=''
  req.setEncoding('utf8')
  for await(const part of req){
   body+=part
   if(body.length>65536)return end(413)
  }
  const {text,answers}=JSON.parse(body)
  if(typeof text!=='string'||!text.trim()||text.length>5000||!Array.isArray(answers)||answers.length>8||new Set(answers).size!==answers.length||answers.some(a=>typeof a!=="string"||!/^[A-H]$/.test(a)))return end(400)
  const id=randomUUID()
  last={text,answers:answers.sort(),id,time:Date.now()}
  clearTimeout(expiration)
  for(const reply of readers)reply()
  readers.clear()
  expiration=setTimeout(()=>{if(last?.id===id)last=undefined},600000).unref()
  end(204)
 }catch{end(400)}
}).listen(PORT,'0.0.0.0')
