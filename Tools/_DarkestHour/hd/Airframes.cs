using System.Text.Json;
using System.Text.Json.Nodes;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

static class Airframes
{
    const int Ink=0x101924,Dark=0x293443,Edge=0x546476,Silver=0xb3c3cf;
    static readonly string[] Paths=["fighter_aircraft","attack_aircraft","heavy_fighter_aircraft",
        "ONC/onc_fighter","ONC/onc_attack","ONC/onc_heavy_fighter"];
    static readonly int[][] Pylons=[[28,68],[48,96],[44,72,100],[32,64],[52,80],[16,48,76]];
    static readonly int[] Tips=[226,192,240,248,232,256];
    static Image<Rgba32> img=new(320,320);
    static int sign;
    static void Dot(int x,int y,int c,int alpha=255)
    {
        x=sign<0?159-x:160+x;
        if((uint)x<320&&(uint)y<320)img[x,y]=new Rgba32((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)alpha);
    }
    static void Rect(int x,int y,int w,int h,int c)
    {
        for(int i=x;i<x+w;i++)for(int j=y;j<y+h;j++)Dot(i,j,c);
    }
    static void Line(int x,int y,int u,int v,int c)
    {
        int count=Math.Max(1,Math.Max(Math.Abs(u-x),Math.Abs(v-y)));
        for(int i=0;i<=count;i++)Dot(x+(u-x)*i/count,y+(v-y)*i/count,c);
    }
    static void Poly(int c,params int[] p)
    {
        var intersections=new List<int>();
        for(int y=0;y<320;y++)
        {
            intersections.Clear();
            for(int i=0;i<p.Length;i+=2)
            {
                int k=(i+2)%p.Length;
                if((p[i+1]>y)==(p[k+1]>y))continue;
                intersections.Add(p[i]+(y-p[i+1])*(p[k]-p[i])/(p[k+1]-p[i+1]));
            }
            intersections.Sort();
            for(int i=1;i<intersections.Count;i+=2)
                Line(intersections[i-1],y,intersections[i],y,c);
        }
    }
    static void Fan(int x,int y,int w,int h)
    {
        Rect(x,y,w,h,Edge);Rect(x+1,y+1,w-2,h-2,Ink);
        for(int j=y+2;j<y+h-1;j+=3)Line(x+2,j,x+w-3,j,Edge);
    }
    static void Jet(int x,int y,int r)
    {
        Rect(x-r,y-18,2*r,18,Ink);
        Rect(x-r+2,y-14,2*r-4,12,Edge);
        for(int i=x-r+2;i<x+r-1;i+=4)Rect(i,y-13,2,10,Dark);
        Rect(x-r+4,y-4,r*2-8,3,Ink);Rect(x-r+6,y-3,2*r-12,1,0x679aaf);
    }
    static void Roundel(int x,int y,bool onc)
    {
        for(int i=-12;i<=12;i++)for(int j=-12;j<=12;j++)
        {
            int r=i*i+j*j;
            if(onc)
            {
                if(r<=144)Dot(x+i,y+j,0x38485a);
            }
            else
            {
                int d=Math.Abs(i)+Math.Abs(j);
                if(d<=12)Dot(x+i,y+j,d>=10?Ink:d>=8?0xffbe29:Dark);
            }
        }
        if(onc)
            for(int j=0;j<23;j++)
            {
                double t=j*Math.Tau/23;
                Rect(x-1+(int)Math.Round(9*Math.Sin(t)),y-1+(int)Math.Round(9*Math.Cos(t)),2,2,0xeaf0f6);
            }
        else
        {
            Poly(0xffc42b,x-7,y-3,x,y,x+7,y-3,x,y+5);
            Rect(x-1,y-4,2,9,0xffc42b);
        }
    }
    static void Hull(int n)
    {
        bool onc=n>=3;
        int accent=onc?0xa9d2ec:0xffbd30;
        int skin=onc?0x798ca1:0xbfc6c9,hi=onc?0xb5c8da:0xeff1e8;
        int mid=onc?0x586c83:0x8c99a4;
        int span=new[]{108,141,137,102,120,112}[n];
        int root=new[]{119,123,104,101,135,102}[n],tip=new[]{183,142,209,211,172,212}[n];
        int aft=new[]{206,180,232,237,204,245}[n],tail=new[]{210,185,237,239,208,248}[n];
        int engine=new[]{12,0,0,12,34,15}[n];
        foreach(int s in new[]{-1,1})
        {
            sign=s;
            if(n!=3)
            {
                int w=n switch{0=>53,1=>68,2=>89,4=>51,_=>76};
                int y=n==1?259:281;
                Poly(Dark,0,y-48,w,y-8,w,y+13,0,y+7);
                Poly(mid,0,y-45,w-2,y-7,w-2,y+9,0,y+4);
                Poly(skin,5,y-40,w-3,y-7,w-3,y-2,9,y-12);
                Line(8,y-7,w-3,y+1,Edge);
                Rect(w-7,y-8,5,16,accent);
            }
            foreach(int x in Pylons[n])
            {
                int y=Tips[n];
                Rect(x-6,y-50,12,50,Ink);Rect(x-4,y-48,8,45,Edge);Rect(x-2,y-15,4,10,Dark);
            }
            Poly(Ink,11,root-4,span+2,tip,span+2,aft,15,tail+3);
            Poly(mid,12,root,span,tip+1,span,aft-2,15,tail);
            Poly(skin,13,root+2,span-2,tip+2,span-2,aft-12,12,tail-22);
            Line(14,root+2,span,tip+2,hi);
            Line(19,root+15,span-2,tip+6,Edge);
            Line(19,root+16,span-2,tip+7,hi);
            Line(15,tail-18,span-1,aft-10,Dark);
            for(int x=40;x<span-4;x+=24)
            {
                int y=root+16+(tip-root-9)*(x-19)/(span-19);
                int z=tail-4+(aft-tail)*(x-15)/(span-15);
                Line(x,y,x,z,Edge);Line(x+1,y,x+1,z,hi);
                for(int j=y+4;j<z;j+=6)Dot(x-2,j,Dark);
            }
            Poly(accent,span-13,tip,span-7,tip+2,span-7,aft-3,span-13,aft-3);
            if(n==1||n==0)
            {
                int w=n==1?10:4;
                Poly(Ink,span-w,tip-12,span,tip-32,span+w,tip-12,span+w,aft+20,span-w,aft+20);
                Poly(mid,span-w+1,tip-10,span,tip-29,span+w-1,tip-10,span+w-1,aft+13,span-w+1,aft+13);
                Rect(span-w+2,tip-5,w, aft-tip+15,skin);
                Rect(span-w+1,tip+12,w*2-2,5,accent);
            }
            Rect(span-2,tip+5,3,4,s<0?0xff5047:0x63ffe1);
            int badge=n switch{0=>55,1=>74,2=>83,3=>59,4=>74,_=>68};
            int badgeY=new[]{176,157,200,199,177,200}[n];
            for(int x=38;x<span-15;x++)
            {
                int y=tail-16+(aft-tail+8)*(x-15)/(span-15);
                Dot(x,y,hi);Dot(x,y+6,Edge);
                if(x%24==4)Rect(x,y+1,6,4,Dark);
            }
            Roundel(badge,badgeY,onc);
            if(n is 3 or 5 or 2)
            {
                int w=n==5?45:33;
                Poly(Dark,10,72,w,104,w,121,12,112);
                Poly(skin,11,76,w-2,104,w-2,117,13,109);
                Line(14,83,w-3,108,hi);
                Rect(w-5,106,3,9,accent);
            }
            if(engine!=0)Jet(engine,n==4?244:306,n==4?13:11);
            else if(s==1)Jet(0,304,16);
            int w2=n==2?43:n==1?36:30;
            Poly(Dark,0,69,w2,108,w2,tail-6,21,266,16,292,0,294);
            Poly(mid,0,72,w2-2,109,w2-2,tail-8,19,264,14,290,0,291);
            Poly(skin,13,99,w2-4,113,w2-5,tail-10,14,235);
            if(n==4)
            {
                Rect(23,142,23,88,Dark);Rect(24,147,21,81,mid);
                Rect(26,149,10,77,skin);Rect(24,150,21,5,accent);
                Fan(29,203,12,17);
            }
            else
            {
                Poly(Ink,17,110,w2-2,119,w2-5,148,19,159);
                Poly(Edge,19,115,w2-4,121,w2-6,132,19,139);
                Line(18,111,w2-2,120,hi);
                Fan(18,172,10,20);
            }
            Poly(Edge,0,7,5,23,16,60,20,127,16,240,9,289,0,295);
            Poly(skin,0,10,4,24,14,60,18,127,14,235,7,288,0,291);
            Poly(s<0?hi:mid,0,13,3,25,11,60,12,133,6,238,0,277);
            Poly(Edge,0,7,6,28,8,40,0,39);
            Poly(Dark,0,9,4,29,6,39,0,39);
            Line(0,9,0,31,s<0?Silver:Edge);
            Rect(0,40,8,5,accent);
            Line(0,50,9,50,Edge);
            Rect(13,86,3,21,accent);
            for(int i=0;i<4;i++) Rect(6,130+i*3,5,1,Dark);
            if(n is 1 or 4)
            {
                Rect(11,54,4,20,Dark);Rect(12,55,1,17,Silver);
                Rect(12,47,2,9,Edge);
            }
            if(n==3)Rect(0,1,1,11,Silver);
            if(n is 2 or 5)
            {
                for(int i=0;i<3;i++)Line(18,148+i*5,25,145+i*5,Edge);
                Line(19,204,26,214,Edge);
            }
            for(int y=137;y<=218;y+=26)
            {
                Line(0,y,14,y+3,Edge);Line(0,y+1,14,y+4,hi);
                Rect(9,y+6,3,2,Edge);
            }
            Fan(2,197,8,16);
            if(n!=1&&n!=4)
            {
                int x=n==2?20:11;
                Poly(Ink,x-5,215,x+5,236,x+12,289,x-2,283);
                Poly(mid,x-4,220,x+4,237,x+10,286,x,281);
                Line(x-3,223,x+1,279,hi);Rect(x+1,264,6,6,accent);
            }
            else {Rect(0,222,4,66,Dark);Rect(0,242,2,33,accent);}
        }
    }
    static void Glass(int n,int offset,bool seat=false)
    {
        bool gold=n==2;
        for(int y=-34;y<=34;y++)
        for(int x=-17;x<=17;x++)
        {
            double q=x*x/289.0+y*y/1156.0;
            if(q>1)continue;
            int c=q>.86?Ink:q>.70?Edge:seat?Dark:gold?0x986127:0x25516b;
            if(q<.7&&!seat)
            {
                if(x<0)c=gold?0xd39b44:0x4384a1;
                if(y>9)c=gold?0x76461c:0x17384f;
                if(y>=7&&y<=9)c=Ink;
                if(x<0&&q>.38&&q<.51&&y<0)c=gold?0xffe6a1:0x9be2fc;
            }
            Dot(x,y+93+offset,c);
        }
        if(!seat)return;
        Rect(-9,79,18,37,Ink);Rect(-7,90,14,17,Edge);
        Rect(-6,107,12,8,Dark);Rect(-6,78,12,3,0x88ccde);
        for(int j=0;j<4;j++)Rect(-5+j*3,84,2,2,0xf5b443);
    }

    public static void Build()
    {
        using var preview=new Image<Rgba32>(1024,688,new Rgba32(31,40,52));
        for(int n=0;n<6;n++)
        {
            var dir="Resources/Textures/_DarkestHour/Vehicles/Aircraft/"+Paths[n]+".rsi/";
            var meta=JsonNode.Parse(File.ReadAllText(dir+"meta.json"))!;
            int size=(int)meta["size"]!["x"]!;
            if(size!=160&&size!=320)throw new InvalidDataException(dir);
            foreach(var file in Directory.GetFiles(dir,"hp*.png"))
            {
                var info=Image.Identify(file);
                if(info.Width==160&&info.Height==160)Legacy.Expand(file,file);
                else if(info.Width!=320||info.Height!=320)throw new InvalidDataException(file);
            }
            img.Dispose();img=new(320,320);Hull(n);sign=1;Glass(n,0,true);
            img.SaveAsPng(dir+"base.png");
            using var shadow=new Image<Rgba32>(320,320);
            using var body=img;
            for(int y=0;y<320;y++)for(int x=0;x<320;x++)
                if(body[x,y].A!=0)shadow[x,y]=new Rgba32(0,0,0,90);
            shadow.SaveAsPng(dir+"shadow.png");
            img=new(320,320);Glass(n,56);img.SaveAsPng(dir+"canopy_open.png");
            img.Dispose();img=new(320,320);Glass(n,0);
            img.SaveAsPng(dir+"canopy_closed.png");
            if(n==1)img.SaveAsPng(dir+"canopy.png");
            int dx=12+340*(n%3),dy=10+344*(n/3);
            for(int y=0;y<320;y++)for(int x=0;x<320;x++)
            {
                var p=img[x,y].A==0?body[x,y]:img[x,y];
                if(p.A!=0)preview[dx+x,dy+y]=p;
            }
            meta["size"]!["x"]=320;meta["size"]!["y"]=320;meta["pixelsPerMeter"]=64;
            const string note=" HD hull, canopy and silhouette by TDH (Tools/_DarkestHour/hd/Airframes.cs).";
            var credit=meta["copyright"]!.GetValue<string>().Replace("24-star","23-star");
            if(!credit.Contains(note))meta["copyright"]=credit+note;
            File.WriteAllText(dir+"meta.json",meta.ToJsonString(new JsonSerializerOptions{WriteIndented=true})+"\n");
        }
        preview.SaveAsPng("bin/TDH-Airframes.png");
    }
}
