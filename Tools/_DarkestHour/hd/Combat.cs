using System.Text.Json;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

static class Combat
{
    const string Dir="Resources/Textures/_TDH/Combat/ballistics.rsi";
    const int Size=128;
    public static void Build()
    {
        Directory.CreateDirectory(Dir);
        var states=new List<object>();
        foreach(var id in new[]{"flash","smoke","metal","armor","concrete","wood","glass","scar"})
        {
            int frames=id switch {"flash"=>4,"scar"=>1,"smoke"=>16,_=>12};
            double interval=id=="flash"?.025:id=="smoke"?.05:.035;
            int cols=Math.Min(4,frames);
            using var image=new Image<Rgba32>(Size*cols,Size*(frames/cols));
            for(int frame=0;frame<frames;frame++)
            {
                float t=frame/(float)frames;
                // Rewind the same trajectories for each animation frame.
                var rng=new Random(7103);
                void Dot(float x,float y,int c,float alpha)
                {
                    if(MathF.Abs(x)>62 || MathF.Abs(y)>62 || alpha<=0)return;
                    int u=frame%cols*Size+64+(int)MathF.Round(x), v=frame/cols*Size+64+(int)MathF.Round(y);
                    var a=(byte)(255*Math.Clamp(alpha,0f,1f));
                    if(a>=image[u,v].A)image[u,v]=new Rgba32((byte)(c>>16),(byte)(c>>8),(byte)c,a);
                }
                void Haze(float cx,float cy,float radius,int color,float opacity)
                {
                    var r=(int)MathF.Ceiling(radius);
                    for(int i=-r;i<=r;i++)
                    for(int j=-r;j<=r;j++)
                    {
                        float falloff=Math.Max(0,1-(i*i+j*j)/(radius*radius));
                        Dot(cx+i,cy+j,color,falloff*falloff*opacity);
                    }
                }
                if(id=="flash")
                {
                    Haze(6,0,31-4*frame,0xff842b,0.65f*(1-t));
                    foreach(float angle in new[]{-1.08f,-.5f,0f,.44f,1.14f})
                    {
                        float length=(angle==0?43:17+rng.Next(10))*(1-t*.87f);
                        for(int i=0;i<length;i++)
                        {
                            float x=i*MathF.Cos(angle),y=i*MathF.Sin(angle);
                            int r=(int)((1-i/length)*(4+2*rng.NextSingle()));
                            for(int j=-r;j<=r;j++)
                                Dot(x,y+j,Math.Abs(j)==r?0xff9a22:i<length*.57f?0xffffe2:0xffd865,1-t);
                        }
                    }
                    Haze(5,0,11,0xffffff,1);
                }
                else if(id=="scar")
                {
                    Haze(0,0,10,0x15151b,.75f);
                    for(int i=0;i<20;i++)Dot(rng.Next(-4,5),rng.Next(-4,5),0x726760,.5f);
                    for(int j=-2;j<3;j++)
                    for(int i=-2;i<3;i++)
                        if(i*i+j*j<=5)Dot(i,j,j==2?0xa29886:0x0c1118,.96f);
                }
                else if(id=="smoke" || id=="concrete" || id=="wood")
                {
                    bool smoke=id=="smoke";
                    for(int i=0;i<18;i++)
                    {
                        float a=rng.NextSingle()*4-2;
                        float r=(5+35*rng.NextSingle())*MathF.Sqrt(t+.04f);
                        float x=smoke?r*.8f:-r*MathF.Cos(a);
                        float y=smoke?r*MathF.Sin(a)*.5f-19*t:r*MathF.Sin(a);
                        int color=id=="wood"?0xb89569:smoke?0xd4e1ef:0xb6aea7;
                        Haze(x,y,5+rng.Next(5)+12*t,color,(1-t)*(smoke?.44f:.72f));
                        if(!smoke)
                            for(int j=0;j<3;j++)Dot(1.3f*x+j,1.25f*y,id=="wood"?0x96673b:0x696977,1-t);
                    }
                }
                else
                {
                    bool glass=id=="glass";
                    Haze(0,0,18,glass?0xcffaff:0xffb450,Math.Max(0,.95f-4*t));
                    for(int i=0;i<(id=="armor"?10:21);i++)
                    {
                        float angle=rng.NextSingle()*4.6f-2.3f;
                        float travel=(14+49*rng.NextSingle())*(id=="armor"?.72f:1f);
                        float radius=travel*(1-MathF.Pow(1-t,2));
                        int length=(int)((glass?6:14)*(1-t)*rng.NextSingle())+1;
                        for(int j=0;j<length;j++)
                        {
                            float x=-(radius-j)*MathF.Cos(angle),y=(radius-j)*MathF.Sin(angle);
                            Dot(x,y,glass?0xd7faff:j<2?0xfff9ba:0xff912e,(1-t*t)*(1-j/(float)length));
                            if(glass || j<2)Dot(x+1,y+1,glass?0x70c5ec:0xff7623,.75f*(1-t));
                        }
                    }
                }
            }
            image.SaveAsPng($"{Dir}/{id}.png");
            if(frames==1)states.Add(new{name=id});
            else states.Add(new{name=id,delays=new[]{Enumerable.Repeat(interval,frames).ToArray()}});
        }
        File.WriteAllText(Dir+"/meta.json",JsonSerializer.Serialize(new{version=1,license="CC-BY-SA-3.0",
            copyright="Original TDH ballistics, Tools/_DarkestHour/hd/Combat.cs",size=new{x=128,y=128},pixelsPerMeter=64,states},
            new JsonSerializerOptions{WriteIndented=true})+"\n");
    }
}
