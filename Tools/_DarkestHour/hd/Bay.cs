using System.Text.Json;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

static class Bay
{
    const string Dir="Resources/Textures/_TDH/Deck07";
    const string Rsi=Dir+"/fixtures.rsi";
    const int Ink=0x0b121d, Dark=0x192331, Mid=0x48576a, Edge=0x8693a0, White=0xe0dcc8, Gold=0xe89a34, Ice=0x79eeff;
    public static void Build()
    {
        Directory.CreateDirectory(Rsi);
        using var a=new Image<Rgba32>(64,64);
        using var lit=new Image<Rgba32>(64,64);
        var names=new List<object>();
        void Box(int x,int y,int w,int h,int c, bool lamp=false)
        {
            for(int j=Math.Max(0,y);j<Math.Min(64,y+h);j++)
            for(int i=Math.Max(0,x);i<Math.Min(64,x+w);i++)
            {
                a[i,j]=new Rgba32((byte)(c>>16),(byte)(c>>8),(byte)c);
                lit[i,j]=lamp?a[i,j]:default;
            }
        }
        void Plate(int x,int y,int w,int h,int c,int hi=Edge)
        {
            Box(x,y,w,h,Ink);Box(x+1,y+1,w-2,h-2,Dark);
            Box(x+1,y+1,w-3,h-3,hi);Box(x+2,y+2,w-4,h-4,c);
        }
        void Bolt(int x,int y)
        {
            Box(x,y,3,3,Ink);Box(x,y+2,2,1,Edge);
        }
        void Hazard(int x,int y,int w)
        {
            Box(x,y,w,6,Ink);
            for(int i=0;i<w;i++)
            for(int j=0;j<6;j++)
                if((i+j)%12<6)Box(x+i,y+j,1,1,Gold);
        }
        void Reset()
        {
            for(int i=0;i<64;i++)
            for(int j=0;j<64;j++)a[i,j]=lit[i,j]=default;
        }
        void Save(string id,bool emissive=false)
        {
            a.SaveAsPng($"{Rsi}/{id}.png");names.Add(new{name=id});
            if(emissive){lit.SaveAsPng($"{Rsi}/{id}-lit.png");names.Add(new{name=id+"-lit"});}
            Reset();
        }
        foreach(var type in new[]{"deck","lane","left","right","drain"})
        {
            Plate(0,0,64,64,0x394659,0x667783);
            Plate(4,4,56,56,0x364355,0x526174);
            foreach(int x in new[]{7,54})
            foreach(int y in new[]{7,54}) Bolt(x,y);
            for(int k=0;k<4;k++) Box(25+4*k,54,2,3,Dark);
            if(type=="drain")
                for(int y=4;y<59;y+=5) Plate(5,y,54,5,Ink,Mid);
            if(type=="lane")
            {
                Box(7,1,2,62,0x92999b);Box(55,1,2,62,0x92999b);
                for(int x=0;x<18;x++)
                {
                    Box(14+x,29-x/2,1,5,0xbfb9a6);
                    Box(49-x,29-x/2,1,5,0xbfb9a6);
                }
            }
            if(type=="left" || type=="right")
            {
                int x=type=="left"?52:6;
                Box(x,1,6,62,0xba7926);Box(x+1,1,1,62,Gold);
                for(int y=4;y<60;y+=8) Box(x-2,y,1,4,White);
            }
            var random=new Random(731);
            for(int k=0;k<420;k++)
            {
                int x=random.Next(2,62), y=random.Next(2,62);
                var p=a[x,y];int delta=random.Next(-7,8);
                a[x,y]=new Rgba32((byte)(p.R+delta),(byte)(p.G+delta),(byte)(p.B+delta));
            }
            using var small=new Image<Rgba32>(32,32);
            using var mat=new Image<Rgba32>(64,64);
            int Height(int x,int y)=>a[(x+64)%64,(y+64)%64].B;
            for(int y=0;y<64;y++)
            for(int x=0;x<64;x++)
            {
                if((x|y)%2==0)small[x/2,y/2]=a[x,y];
                var dx=Height(x-1,y)-Height(x+1,y);
                var dy=Height(x,y+1)-Height(x,y-1);
                mat[x,y]=new Rgba32((byte)Math.Clamp(128+dx,35,221),(byte)Math.Clamp(128+dy,35,221),165,72);
            }
            a.SaveAsPng($"{Dir}/{type}.64.png");small.SaveAsPng($"{Dir}/{type}.png");
            mat.SaveAsPng($"{Dir}/{type}.material.png");Reset();
        }
        foreach(var id in new[]{"wall","rib","lamp","rack","gate0","gate1","gate2","gate3","sill"})
        {
            bool rib=id=="rib";
            Box(0,0,64,64,Ink);
            for(int y=3;y<62;y+=9) Plate(-2,y,68,8,Mid);
            Plate(0,0,64,11,Mid);
            Plate(2,10,60,44,0x576472);
            Plate(7,14,50,35,0x364252);
            for(int x=12;x<54;x+=5)Plate(x,18,4,26,Dark,Mid);
            foreach(int x in new[]{1,52})
            {
                Plate(x,1,11,59,0x65727c);
                Box(x+2,15,7,6,Gold);Bolt(x+4,6);Bolt(x+4,48);
            }
            if(rib)
            {
                Plate(13,0,38,64,Mid);Plate(18,1,28,58,0xaaa99e,White);
                Box(20,15,24,7,Gold);Box(20,22,24,2,Ink);
                Plate(24,28,16,19,Dark);for(int y=31;y<44;y+=4) Box(26,y,11,2,Edge);
            }
            if(id=="lamp")
            {
                Plate(8,19,48,18,Dark);
                Box(12,23,40,9,Gold,true);Box(14,24,36,6,0xffe6ac,true);
                Box(15,25,34,3,0xfff9df,true);
                foreach(int x in new[]{17,44})Box(x,20,2,15,Dark);
            }
            if(id=="rack")
            {
                Plate(3,5,58,54,Ink);
                for(int x=10;x<56;x+=11)
                {
                    Box(x,11,2,42,Mid);Box(x-1,15,5,13,Edge);Box(x-2,26,6,14,Mid);
                    Box(x-2,29,6,3,White);Box(x-5,24,3,6,Dark);Box(x+4,29,3,6,Dark);
                    Box(x-2,40,7,9,0x374051);Box(x-2,47,7,2,Edge);
                }
                Plate(5,37,54,6,Mid);Box(7,7,50,2,Gold,true);
            }
            if(id.StartsWith("gate"))
            {
                int k=id[4]-'0';
                Plate(0,0,64,64,Mid);
                Plate(2,7,60,53,0x647180);
                Box(4,32,56,9,0xb5782b);
                Hazard(1,56,62);
                if(k==0||k==3)
                {
                    int x=k==0?1:39;
                    Plate(x,0,24,64,0xaaa899,White);
                    Plate(x+5,9,14,39,Dark);
                    Box(x+9,14,6,27,Gold,true);Box(x+10,14,3,27,0xffe097,true);
                    for(int j=0;j<3;j++)Plate(k==0?28:4,9+j*14,32,12,Dark);
                }
                else
                {
                    Plate(4,4,56,49,Dark);
                    string[] glyph=k==1?["01110","11011","11011","11011","11011","11011","01110"]:
                        ["11111","00011","00110","00110","01100","01100","01100"];
                    for(int y=0;y<7;y++)for(int x=0;x<5;x++)
                        if(glyph[y][x]=='1')Box(17+x*6,7+y*6,6,6,White);
                    Box(k==1?60:1,10,3,36,Gold,true);
                }
            }
            if(id=="sill")
            {
                Plate(0,0,64,64,Dark);
                for(int x=2;x<63;x+=5) Plate(x,13,5,37,Ink,Mid);
                Plate(0,1,64,11,Mid);Box(13,5,38,2,Gold,true);Hazard(2,54,60);
            }
            Save(id,id is "sill" or "lamp" or "rack" || id.StartsWith("gate"));
        }
        foreach(var id in new[]{"console","case","crate","beacon"})
        {
            if(id=="console")
            {
                Plate(7,14,50,44,Mid);Plate(3,4,58,36,0x223b49);
                Plate(6,7,52,29,0x143040);
                for(int i=0;i<6;i++)Box(10,11+3*i,8+(i*7)%12,1,Ice,true);
                for(int i=0;i<14;i++)Box(34+i,25-i%6,1,5+i%6,0x32b5e3,true);
                Box(9,31,43,1,Ice,true);Plate(4,39,56,17,Dark);
                for(int y=42;y<52;y+=4)for(int x=9;x<40;x+=5)Box(x,y,4,2,Edge);
                Box(46,45,7,4,Gold,true);Box(14,56,34,2,0x48d4ef,true);
            }
            else if(id=="beacon")
            {
                Plate(20,32,24,23,Mid);Plate(24,12,16,31,Dark);
                Box(27,16,10,19,0xe64221,true);Box(29,17,5,16,0xffd564,true);
            }
            else
            {
                int c=id=="case"?0x9b947e:0x505d58;
                Plate(5,9,54,48,Dark);Plate(5,5,54,41,c,White);
                Plate(10,9,44,31,c);Box(7,19,50,6,Gold);
                foreach(int x in new[]{13,44})
                {
                    Plate(x,5,7,51,Mid);Plate(x-1,40,9,10,Edge);Bolt(x+2,42);
                }
                Plate(23,14,18,14,Dark);Box(26,17,11,3,White);Box(26,22,7,1,White);
                for(int i=0;i<4;i++)Box(24+i*4,48,2,5,Mid);
            }
            Save(id,id is "console" or "beacon");
        }
        File.WriteAllText(Rsi+"/meta.json",JsonSerializer.Serialize(new{version=1,license="CC-BY-SA-3.0",
            copyright="Original TDH Deck 07 art, Tools/_DarkestHour/hd/Bay.cs",size=new{x=64,y=64},pixelsPerMeter=64,states=names},
            new JsonSerializerOptions{WriteIndented=true})+"\n");
    }
}
