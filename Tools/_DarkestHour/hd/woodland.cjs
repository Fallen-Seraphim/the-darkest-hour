// Run from the repository root with Node 22+.
const fs=require('node:fs'),z=require('node:zlib')
const dir='Resources/Textures/_TDH/Woodland/',rsi=dir+'trees.rsi/'
fs.mkdirSync(rsi,{recursive:true})
let seed=1907
const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296), R=n=>Math.floor(rand()*n)
function buf(n){let b=Buffer.alloc(4);b.writeUInt32BE(n);return b}
function chunk(t,d){let x=Buffer.concat([Buffer.from(t),d]);return Buffer.concat([buf(d.length),x,buf(z.crc32(x))])}
function canvas(w,h){
 const a=Buffer.alloc((4*w+1)*h)
 function dot(x,y,c){x=Math.round(x);y=Math.round(y);if(x>=0&&y>=0&&x<w&&y<h)a.writeUInt32BE(c,(4*w+1)*y+x*4+1)}
 function oval(x,y,u,v,c){for(let j=-v;j<=v;j++)for(let i=-u;i<=u;i++)if(i*i/u/u+j*j/v/v<=1)dot(x+i,y+j,c)}
 function line(x,y,X,Y,r,c){let n=Math.ceil(Math.hypot(X-x,Y-y))||1;for(let i=0;i<=n;i++)oval(x+(X-x)*i/n,y+(Y-y)*i/n,r,r,c)}
 function save(p){fs.writeFileSync(p,Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',Buffer.concat([buf(w),buf(h),Buffer.from([8,6,0,0,0])])),chunk('IDAT',z.deflateSync(a)),chunk('IEND',Buffer.alloc(0))]))}
 function paste(b,x,y){for(let j=0;j<b.h;j++)for(let i=0;i<b.w;i++){let c=b.a.readUInt32BE((4*b.w+1)*j+i*4+1);if((c&255)>128)dot(x+i,y+j,c)}}
 return {a,w,h,dot,oval,line,save,paste}
}
const pal=s=>s.split(' ').map(v=>parseInt(v+'ff',16)),preview=canvas(768,320)
for(let [n,s] of ['354535 465d39 526a40 607b44 799148 9da954','272f29 373730 493c2d 574934 726045 998156','22382e 2d4432 39563a 48673c 627940 91924c'].entries()){
 let p=pal(s),b=canvas(384,64)
 for(let x=0;x<384;x++)for(let y=0;y<64;y++)b.dot(x,y,p[2+R(2)])
 for(let k=0;k<2300;k++){
 let x=R(384),y=R(64),i=R(4)
 for(let j=0;j<20;j++){
 let u=x+R(10)-5,v=y+R(8)-4
 for(let l=0;l<(n===1?2:4);l++)b.dot((u+384+Math.floor(l/2))%384,(v-l+64)%64,p[Math.min(5,i+(l>1?1:0)+R(2))])
 }}
 for(let j=0;j<100;j++){let x=R(384),y=R(64);b.oval(x,y,2,1,p[1]);b.dot(x-1,y-1,p[5]);if(n!==0)b.line(x,y,x+R(7),y-3,1,R(2)?0x89704aff:0x54432eff)}
 const path=dir+['meadow','soil','moss'][n]
 b.save(path+'.64.png')
 const low=canvas(192,32)
 for(let y=0;y<32;y++)for(let x=0;x<192;x++)low.dot(x,y,b.a.readUInt32BE((4*b.w+1)*y*2+8*x+1))
 low.save(path+'.png')
 for(let j=0;j<5;j++)for(let y=0;y<64;y++)for(let x=0;x<256;x++)
  preview.dot(256*n+x,j*64+y,b.a.readUInt32BE((4*b.w+1)*y+x*4+1))
}
let states=[]
for(let [t,name] of ['sakura','oak','fir'].entries()){
 let b=canvas(256,256),{line,oval,dot}=b
 let wood=pal('251e2b 45303a 674543 996754 bd9070')
 let p=pal(['592e51 873d64 ab4e77 ce6890 e680a2 f79db6 ffbfce ffdeea fff6f1','172e30 223f31 305039 406339 51783d 709448 92ad50 b4c864 d1d880','10242b 153136 1b403e 225048 2e6354 428064 619276 89a57e a7c392'][t])
 oval(128,221,47,10,0x10151c60)
 function limb(x,y,X,Y,w){
 for(let k=0;k<4;k++)line(x-k,y,X-k,Y,Math.max(1,w-k*2),wood[k])
 }
 for(let j=0;j<10;j++)limb(128,200,103+R(51),216+R(11),4)
 let crowns=[]
 function branch(x,y,X,Y,w,d){
 let u=(x+X)/2+R(22)-11,v=(y+Y)/2+R(18)-9
 limb(x,y,u,v,w);limb(u,v,X,Y,Math.max(1,w-2))
 if(d>0)for(let k of [-1,1])branch(X,Y,X+k*(9+R(13)),Y-11-R(14),Math.max(1,w-3),d-1)
 else crowns.push([X,Y])
 }
 if(t===2){
 limb(128,218,128,24,7)
 for(let j=0;j<18;j++){
 let y=17+j*9,w=6+j*4
 for(let x=-w;x<=w;x++){
 let v=y+Math.abs(x)*.55+R(5)
 for(let l=0;l<12;l++){let i=Math.max(0,Math.min(7,4+R(3)-Math.floor(l*.43+x/w*1.6)));line(128+x,v+l,128+x+Math.sign(x)*R(5),v+l+R(6),1,p[i])}
 }}
 }else{
 limb(128,217,120,176,10)
 for(let a of [[62,128],[190,115],[103,81],[154,89],[82,103],[175,135],[126,78]])branch(120,176,...a,8,2)
 crowns.sort((a,b)=>b[1]-a[1])
 for(let [x,y] of crowns){
 let i=R(3),w=16+R(11)
 for(let j=0;j<95;j++){
 let a=rand()*6.28,r=Math.sqrt(rand()),u=x+Math.cos(a)*r*w,v=y+Math.sin(a)*r*16
 let k=Math.min(6,Math.max(0,Math.floor(3+i+(y-v)*.18+(x-u)*.06+rand()*2-2)))
 oval(u,v,4+R(5),3+R(4),p[k])
 for(let l=0;l<10;l++){let X=u+R(13)-6,Y=v+R(7)-6;oval(X,Y,1+R(2),1,p[k+R(3)]);if(t===0&&R(10)===0)dot(X,Y,p[8])}
 }}
 for(let j=0;j<22;j++){let x=120+R(12),y=175+R(36);line(x,y,x+1,y+R(7),1,wood[R(4)])}
 for(let j=0;j<100;j++)oval(75+R(110),215+R(15),1,1,p[3+R(5)])
 }
 b.save(rsi+name+'.png');preview.paste(b,256*t,28);states.push({name})
 if(t===2)continue
 let frames=canvas(1536,1536)
 for(let j=0;j<22;j++){
 let x=27+R(177),y=62+R(70),phase=R(36)
 for(let f=0;f<36;f++){
 let q=((f+phase)%36)/36,a=q*11+j,X=(f%6)*256+x+q*19+Math.sin(a)*9,Y=Math.floor(f/6)*256+y+(224-y)*q
 let i=4+(j%3)
 frames.oval(X,Y,1+Math.round(Math.abs(Math.cos(a))),1,p[i]);frames.dot(X+1,Y-1,p[i+2])
 }}
 for(let y=0;y<256;y++)for(let x=0;x<256;x++){
   let c=frames.a.readUInt32BE((frames.w*4+1)*y+4*x+1)
   if(c&255)preview.dot(256*t+x,28+y,c)
 }
 frames.save(rsi+name+'fall.png');states.push({name:name+'fall',delays:[Array(36).fill(.115)]})
}
fs.writeFileSync(rsi+'meta.json',JSON.stringify({version:1,license:'CC-BY-SA-4.0',copyright:'Original TDH woodland sprites',size:{x:256,y:256},pixelsPerMeter:64,states},null,2))
preview.save('bin/woodland.png')