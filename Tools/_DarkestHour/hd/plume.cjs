// Offline orthographic volume render for the 64 px/m client. Run at repository root.
const fs = require('node:fs'), z = require('node:zlib')
const dest = 'Resources/Textures/_TDH/Combat/plume.rsi/'
fs.mkdirSync(dest,{recursive:true})
function word(n){const b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(k,d){const b=Buffer.concat([Buffer.from(k),d]);return Buffer.concat([word(d.length),b,word(z.crc32(b))])}
function png(path,w,h,data){
 fs.writeFileSync(path,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
  chunk('IHDR',Buffer.concat([word(w),word(h),Buffer.from([8,6,0,0,0])])),
  chunk('IDAT',z.deflateSync(data)),chunk('IEND',Buffer.alloc(0))]))
}
let seed=27
const grid=Float32Array.from({length:64**3},()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296))
const cell=(x,y,z)=>grid[(x&63)+64*(y&63)+4096*(z&63)]
const lerp=(x,y,f)=>x+f*(y-x), ease=x=>x*x*(3-2*x)
function noise(x,y,z){
 const i=Math.floor(x),j=Math.floor(y),k=Math.floor(z)
 const u=ease(x-i),v=ease(y-j),w=ease(z-k)
 return lerp(lerp(lerp(cell(i,j,k),cell(i+1,j,k),u),lerp(cell(i,j+1,k),cell(i+1,j+1,k),u),v),
  lerp(lerp(cell(i,j,k+1),cell(i+1,j,k+1),u),lerp(cell(i,j+1,k+1),cell(i+1,j+1,k+1),u),v),w)
}
const size=128,states=[]
for(const plume of [false,true]){
 const name=plume?'powder':'cloud',count=plume?16:36,cols=Math.sqrt(count),width=cols*size,stride=width*4+1
 const img=Buffer.alloc(width*stride)
 for(let frame=0;frame<count;frame++){
  const t=frame/count,phase=t*Math.PI*2,dx=Math.cos(phase),dy=Math.sin(phase)
  const r=plume?.18+t*.53:1
  for(let j=0;j<size;j++)for(let i=0;i<size;i++){
   let x=((i-64)/64-(plume?.19+.27*t:0))/r,y=((j-64)/64+(plume?.18*t:0))/r
   if(plume){x*=1.36;y*=1.9}
   if(x*x+y*y>1)continue
   let trans=1,lit=0
   for(let q=0;q<16;q++){
    const h=1-q*.125,d=x*x+y*y+h*h
    if(d>=1)continue
    const a=2.5*x+dx*.52,b=2.5*y+dy*.56,c=2.5*h+dx*.4
    const f=noise(a,b,c)*.53+noise(2*a,2*b,2*c)*.28+noise(4*a,4*b,4*c)*.13+noise(8*a,8*b,8*c)*.06
    const rho=Math.max(0,Math.min(1,(.48-d+1.65*(f-.5))*2))
    const absorb=1-Math.exp(-rho*.59)
    const diffuse=Math.max(.15,Math.min(1,.47+h*.37-.15*x-.18*y+.45*(f-.5)))
    lit+=trans*absorb*diffuse
    trans*=1-absorb
   }
   const alpha=(1-trans)*(plume?.57*(1-t)**1.4:1)
   if(alpha<.004)continue
   const col=75+lit/(1-trans)*160
   const off=1+(Math.floor(frame/cols)*size+j)*stride+(frame%cols*size+i)*4
   img[off]=col*.95;img[off+1]=col*.98;img[off+2]=col;img[off+3]=alpha*255
  }
 }
 png(dest+name+'.png',width,width,img)
 states.push({name,delays:[Array(count).fill(plume?.055:.105)]})
}
fs.writeFileSync(dest+'meta.json',JSON.stringify({version:1,license:'CC-BY-SA-4.0',copyright:'TDH original volume render, Tools/_DarkestHour/hd/plume.cjs',size:{x:size,y:size},pixelsPerMeter:64,states},null,2)+'\n')
