using System.Text.Json;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

static class OnkFlag
{
    public static void Build()
    {
        const string dir="Resources/Textures/_TDH/ONK/flag.rsi/";
        Directory.CreateDirectory(dir);
        var states=new List<object>();
        foreach(var name in new[]{"icon","deploy","inhand-left","inhand-right","flag_onk"})
        {
            bool pole=name=="flag_onk",hand=name.StartsWith("inhand");
            int width=pole?32:64,frames=name=="icon"?1:4,dirs=hand?4:1;
            using var sheet=new Image<Rgba32>(width*frames,64*dirs);
            for(int d=0;d<dirs;d++)
            for(int frame=0;frame<frames;frame++)
            {
                int x0=width*frame+(pole?10:hand?(name=="inhand-left"?21:40):22);
                int y0=64*d+(hand?9:4);
                int w=pole?21:hand?19:31,h=pole||hand?14:20;
                if(!pole)
                    for(int j=0;j<(hand?31:46);j++)sheet[x0,y0+j]=new Rgba32(156,163,167);
                for(int i=0;i<w;i++)
                {
                    int dy=(int)Math.Round(Math.Sin(i*.28+frame*Math.PI*.5)*i/w*1.6);
                    for(int j=0;j<h;j++)
                    {
                        byte v=(byte)(87+13*Math.Sin(i*.33+frame*1.57));
                        if(j==0||j==h-1)v=52;
                        sheet[x0+i+1,y0+2+j+dy]=new Rgba32(v,(byte)(v+5),(byte)(v+12));
                    }
                }
                for(int i=0;i<23;i++)
                {
                    double t=i*Math.Tau/23;
                    int x=(int)Math.Round(w*.5+(h*.5-2)*Math.Sin(t));
                    int y=(int)Math.Round(h*.5+(h*.5-2)*Math.Cos(t));
                    sheet[x0+x,y0+2+y]=new Rgba32(255,255,255);
                }
            }
            sheet.SaveAsPng((pole?"Resources/Textures/_DarkestHour/Structures/control_point.rsi/":dir)+name+".png");
            if(pole)continue;
            if(frames==1)states.Add(new{name});
            else states.Add(new{name,directions=dirs,delays=Enumerable.Repeat(new[]{.5,.5,.5,.5},dirs)});
        }
        File.WriteAllText(dir+"meta.json",JsonSerializer.Serialize(new{version=1,license="CC-BY-SA-4.0",
            copyright="Original TDH ONK flag, Tools/_DarkestHour/hd/OnkFlag.cs",size=new{x=64,y=64},states},
            new JsonSerializerOptions{WriteIndented=true})+"\n");
    }
}
