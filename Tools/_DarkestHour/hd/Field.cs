using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

static class Field
{
    static int L(Rgba32 c) => (c.R*3+c.G*6+c.B)/10;
    static byte Clamp(int i) => (byte)Math.Clamp(i,0,255);
    static Rgba32 Shade(Rgba32 c,int d) => new(Clamp(c.R+d),Clamp(c.G+d),Clamp(c.B+d),c.A);

    // Every pass works in frame space, including on strips with padding and animated overlays.
    public static void Render(Image<Rgba32> src,Image<Rgba32> dst,int ox,int oy,int w,int h,
        int dir,string kind,string path,string state)
    {
        bool kit = kind=="kit", plate=kind=="plate", gun=kind=="weapon";
        bool uniform = kit && path.Contains("/uniform");
        bool light = state.Contains("unshaded");
        bool damaged = state.Contains("damaged") || state.Contains("broken");
        bool onBody = state.StartsWith("equipped") || state.StartsWith("inhand") || state.StartsWith("wielded");
        bool front = dir < 2;
        bool onk = path.Contains("/onk") || path.Contains("/guard");
        Rgba32 Sample(int x,int y) => x<0 || y<0 || x>=w || y>=h ? default : src[ox+x,oy+y];
        for (int j=0;j<h;j++)
        for (int i=0;i<w;i++)
        {
            var c=Sample(i,j);
            if(c.A==0) continue;
            var l=Sample(i-1,j); var r=Sample(i+1,j);
            var u=Sample(i,j-1); var b=Sample(i,j+1);
            var v=L(c);
            for (int sy=0;sy<2;sy++)
            for (int sx=0;sx<2;sx++)
            {
                int x=2*i+sx, y=2*j+sy;
                var side=sx==0?l:r; var vert=sy==0?u:b;
                var paint=c;
                int edge = kit?13:plate?26:21;
                int t=0;
                // Break diagonal staircases inside painted areas; preserve the alpha mask.
                if (side.A==255 && side.Equals(vert) && !l.Equals(r) && !u.Equals(b) && !light)
                    paint=side;
                else if (light)
                {
                    if (y%4==0 || (x+y)%11==0) t=44;
                    if ((x+y)%13==0) paint=new(255,253,226,c.A);
                }
                else
                {
                    if (L(vert)<v-12) t+=sy==0?edge:-edge/2;
                    if (L(side)<v-18) t+=sx==0?edge/2:-edge/2;
                    if (L(vert)>v+26 && sy==0) t-=10;
                    if (v>42 && v<241)
                    {
                        if (kit)
                        {
                            // Cloth topstitch, rolled seams, pocket flaps, webbing.
                            if (uniform && onBody)
                            {
                                if (front && x is 29 or 32 && y is >=24 and <=36) t-=18;
                                if (front && x==30 && y%4==1 && y is >=25 and <=36) t+=42;
                                if (front && (x is 23 or 38) && y>42 && y%3!=0) t+=17;
                                if (front && x is >=24 and <=37 && y is 26 or 27) t+=y==26?12:-16;
                                if (y is 34 or 35 && (x<22 || x>=40)) t+=y==34?19:-22;
                                if (y>44 && (y+x/3)%9==2) t-=15;
                            }
                            else
                            {
                                if (sy==0 && !u.Equals(c) && sx==0) t+=21;
                                if (sx==1 && x%8==5 && l.Equals(c) && y%3!=0) t-=16;
                                if (y%8==6 && x%4==0) t+=15;
                            }
                        }
                        if (plate)
                        {
                            if (state.StartsWith("torso") && front)
                            {
                                if (y is >=24 and <=26 && (x is >=24 and <=27 or >=34 and <=37) &&
                                    (onk?y%2==0:x%2==0)) t-=59;
                                if (x is >=29 and <=32 && y is 28 or 29 or 34 or 35) t+=y%2==0?43:-37;
                                if (x is 23 or 38 && y==28) t-=68;
                            }
                            if (state.StartsWith("arm") && y is 25 or 36) t+=sx==0?21:-10;
                            if (state.StartsWith("leg") && y is 48 or 49) t+=y==48?18:-21;
                            if (damaged && ((x+2*y)%17<2 || (x-y+63)%19==0)) t-=38;
                            if (!front && y%11==0 && x%5==1) t-=24;
                        }
                        if (gun || kind=="ordnance")
                        {
                            // Rail teeth, receiver pins, vents, magazine pressing and bevels.
                            if (gun && !onBody && y<32 && u.A==0 && x%4<2) t-=32;
                            if (gun && i<w/2 && l.A!=0 && r.A!=0 && y%6<4 && x%4==1) t-=27;
                            if ((gun && y>34 || !gun) && x%6==2 && y%10<7) t-=22;
                            if ((gun && y>34 || !gun) && x%6==3 && y%10<7) t+=11;
                            if (y%6==3 && x%10==4 && !u.Equals(c)) t+=45;
                            if (sx==0 && sy==0 && (x+2*y)%18==0) t+=20;
                        }
                    }
                    else if (v is >19 and <43 && plate && y%4==0 && x%2==0) t+=13;
                }
                dst[2*ox+x,2*oy+y]=Shade(paint,t);
            }
        }
    }
}
