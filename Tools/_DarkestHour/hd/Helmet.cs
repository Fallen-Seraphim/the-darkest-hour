using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

static class Helmet
{
    // One helmet and one respirator per direction. The filter sits on the wearer's right.
    public static void Build(string dir)
    {
        var id=Path.GetFileName(dir).Split('_');
        var model=id[1];
        var faction=id[0];
        var colors=faction switch
        {
            "imp"=>"fff9e9 e7e1d1 b9b2a7 837d75 534d47 ffc027 ffad24 a4430d 4d210f",
            "rep"=>"c4c797 919665 6d724c 4d5639 303824 dbd4af 51efca 178e83 093d45",
            "onk"=>"dcecfb a2b6ce 778fae 50637c 324157 eef6ff 67d7ff 207eab 123152",
            "guard"=>"a8afbc 505865 343946 242831 171a23 d5af5d ffaa27 b74812 602317",
            _=>throw new ArgumentException(dir)
        };
        var pal="HWMSDAyvtKkgrbpX".Zip((colors+" 090d13 171d25 303b46 52606a 89959c c1d0d5 fffbe1")
            .Split(' ').Select(s=>Rgba32.ParseHex(s))).ToDictionary(t=>t.First,t=>t.Second);
        foreach (bool icon in new[]{true,false})
        foreach (bool glow in new[]{true,false})
        {
            int side=icon?64:128;
            using var image=new Image<Rgba32>(side,side);
            for (int d=0;d<(icon?1:4);d++)
            {
                bool profile=d>=2;
                void Dot(int x,int y,char key)
                {
                    if(key=='.')return;
                    bool luminous=key is 'X' or 'y' or 'v';
                    var p=pal[key];
                    if(glow && !luminous) p=default;
                    if(glow && key=='v') p.A=60;
                    if(glow && key=='y') p.A=165;
                    image[(d%2)*64+(d==3?63-x:x)+(icon?1:0),d/2*64+y+(icon?19:0)]=p;
                }
                void Bar(int x,int y,int length,char key)
                {
                    for (int i=0;i<length;i++) Dot(x+i,y,key);
                }
                void Stamp(int x,int y,params string[] rows)
                {
                    foreach(var line in rows)
                    {
                        for(int i=0;i<line.Length;i++)Dot(x+i,y,line[i]);
                        y++;
                    }
                }
                // Neck seal, flexible rubber facepiece and glass under the hard brim.
                if(d==0)
                {
                    Stamp(20,9,
                        ".KKKKKKKKKKKKKKKKKKKK.",
                        ".KggggrrrrrrrrrrggggK.",
                        ".KgKKvvvvvvvvvvvvKKgK.",
                        ".KkKvyyXyyyyyyvyvvKkK.",
                        ".KkKvXyvvvvvvvvyyvKkK.",
                        ".KgKyvvvttttttvvvtKgK.",
                        ".KgrKvvttgrrgttvvKrgK.",
                        ".KkgrKttgrbbbgttKrgkK.",
                        "..KkggrrKkkkkKrrggkK..",
                        "...KkggKbrgrrbKggkK...",
                        "....KkkKrgKKgrKkkK....",
                        ".....KkKbrgrrbKkK.....",
                        ".......KKrrrrKK.......",
                        ".........KKKK.........");
                    Stamp(18,15,"..KKKKK.",".KpbbbrK","KbrgkgrK","KbrgkgrK","KbrgkgrK",".KSSSSSK","..KKKKK.");
                    Stamp(36,16,".rrr.","rbkbr","rgKgr",".rrr.");
                    Stamp(28,18,".rbbbr.","bgkkkgb","rgKKKgr","bgkkkgb",".rrrrr.");
                }
                else if (d==1)
                {
                    Stamp(20,9,
                        "KMMMMMMMMMMMMMMMMMMSSK","KSSSSSSSSSSSSSSSSSSDDK",
                        "KDMMMMMMMMMMMMMMMMMDDK","KDDDgggggggggggggDDDDK",
                        ".KDgKKKKKKKKKKKKKKgDK.",".KKrrgKbbbbbbbbKgrrKK.",
                        "..KgggKgrrrrrrgKgggK..","...KKKKkkkkkkkkKKKK...",
                        "....KDDSSSSSSSSDDK....","....KKKDDDDDDDDKKK....",
                        "......KggggggggK......",".......KkkkkkkK.......","........KKKKKK........");
                    Stamp(39,16,"KrK","KbK","KrK","KKK");
                }
                else
                {
                    Stamp(21,9,
                        "KMMMMMMMMMSSSKKKKKKKK.",
                        "KSSSSSSSSSSDDKggggggK.",
                        "KDMMMMMDDggggKKvvvvvKK",
                        "KDDSSSDKrrrkgKvyXyyyvK",
                        ".KDDDDKrbbrgkKvyyvvyvK",
                        "..KKKKKrggrgkKtvvvvvtK",
                        "...KggKkrrgkkgKtvvvtK.",
                        "...KkkgKKKkggrrgKKKKK.",
                        "....KkggrrggkgggrrggK.",
                        ".....KkkggggkkggKrrrK.",
                        "......KkkggkkgggKbbgK.",
                        ".......KKkkkkkkgKrrrK.",
                        ".........KKKKKKKKKKK..");
                    Stamp(40,17,".KKK","Kgrb","Kggb","Kgrb",".KKK");
                    if (d==2) Stamp(32,15,"..KKKKK.",".KpbbbrK","KbrgkgrK","KbrgkgrK","KbrgkgrK",".KrgggrK","..KKKKK.");
                    else Stamp(34,16,".bbb.","bgkgb","rgKgr",".rrr.");
                }

                // Separate shell. Marks continue over the crown and stop above the rubber seal.
                int center=profile?32:31;
                int[] widths=model=="mb4l"?[8,14,16,18,20,20,22,22,22]:[10,14,18,20,22,22,22,24,24];
                for(int y=1;y<=widths.Length;y++)
                {
                    int w=widths[y-1], x=center-w/2;
                    Bar(x,y,w,'D');
                    Bar(x+1,y,w-2,y<6?'W':'M');
                    Bar(x+1,y,Math.Max(1,w/4),y<6?'H':'W');
                    Bar(x+w-4,y,3,'S');
                    if(y==1)Bar(x+1,y,w-3,'H');
                    if(faction=="onk")Bar(center-1,y,2,'A');
                    if(faction=="rep" && y>3 && y<8)Bar(x+4+(y/2)*2,y,4,'S');
                }
                Bar(center-12,9,24,'D');
                Bar(center-11,8,22,faction=="imp" || model=="mb4kp"?'A':'S');
                if(faction=="imp") Bar(center-10,7,20,'A');
                Bar(center-11,10,profile?25:22,'K');
                if(profile)
                {
                    Stamp(24,7,".SSSSSS.","DrKKkrSD","DgbbggSD","DgKKggSD","DgggggSD",".DDDDDD.");
                    Stamp(33,5,"KggggggK","Kbbbbbgr","KggggggK");
                    Bar(33,6,5,'A');
                    Stamp(41,8,"MMM.","SSSS","KKKK");
                }
                else
                {
                    foreach(int x in new[]{20,39})
                        Stamp(x,8,"SMD","DgD","DkD","DgD","DSD","DDD");
                    if(d==0 && faction=="rep")Stamp(28,2,".MMMM.","SkkkkS","SbbbbS","SkkkkS","SrrrrS",".DDDD.");
                    if(d==0 && faction=="imp")Stamp(28,3,"HWWWWW","WSWSWS","WSWSWS","MMMMMM");
                    if(d==0 && faction=="guard")Stamp(29,3,"A..A","AAAA",".AA.");
                }
                if(model=="mb4t")
                    foreach(int x in new[]{center-13,center+10})
                        Stamp(x,6,"HWM","WMS","MAD","MSD","MSD","SSD","DDK","KKK");
                if(model=="mb4kp")Stamp(center-11,0,".r.",".r.",".r.","Kyg","grg","gkg","gkg","KKK");
                if(model=="mb3r")Stamp(center-5,4,"KrrrrrrrrK","KkyyyyyykK","KKKKKKKKKK");
            }
            image.SaveAsPng(Path.Combine(dir,(icon?"icon":"equipped-head")+(glow?"-unshaded":"")+".png"));
        }
    }
}
