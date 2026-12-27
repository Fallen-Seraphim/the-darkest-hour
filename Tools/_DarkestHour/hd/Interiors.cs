using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

static partial class Carrier
{
    static readonly (string Key,string Prefix,int Shell,int Trim,int Fabric,int Signal)[] Fleets = [
        ("Imperial","ИМП",0xd3d7d4,Gold,0x3d4655,0xffcb58),
        ("ONK","ОНК",0x91a3ba,0xe3edf6,0x394e68,0x66dbff),
        ("Republic","РЕП",0x858b5f,0xe2d6ac,0x435039,0x5ff5c9)];
    static readonly (string Key,string Name,string Parent,int Accent)[] Stations = [
        ("Helm","маневрирование","DHComputerCarrierManeuver",0x5ed7ff),
        ("Orbit","орбитальный курс","DHComputerCarrierCruise",0x91afff),
        ("Hull","контроль повреждений","DHComputerCarrierDamage",0xff8653),
        ("Medical","мониторинг экипажа","ComputerCrewMonitoring",0x57efba),
        ("Power","энергосеть","ComputerPowerMonitoring",0xffd24f),
        ("Atmos","атмосферная сеть","ComputerAtmosMonitoring",0x6ed9e4)];
    static void ClearCell() { a.Dispose();a=new(64,64); }

    static void InteriorsFor(int f)
    {
        var (key,prefix,shell,trim,fabric,signal)=Fleets[f];
        string path=$"Resources/Textures/_TDH/{key}/Interior.rsi";
        Directory.CreateDirectory(path);
        var states=new List<object>();
        void Sheet(string name,Action paint,bool directional=true,int mask=-1)
        {
            int side=directional?128:64;
            using var sheet=new Image<Rgba32>(side,side);
            for(int d=0;d<(directional?4:1);d++)
            {
                ClearCell();paint();
                if(mask<0)
                {
                    for(int i=0;i<new[]{0,2,3,1}[d];i++)Rotate();
                    Paste(sheet,d%2*64,d/2*64);
                }
                else
                {
                    bool east=d is 0 or 2,south=d is 0 or 3;
                    bool h=(mask&(east==south?4:1))!=0,v=(mask&(east==south?1:4))!=0;
                    for(int y=south?32:0;y<(south?64:32);y++)
                    for(int x=east?32:0;x<(east?64:32);x++)
                    {
                        int sx=h&&(x<12||x>51)?16:x,sy=v&&(y<12||y>51)?16:y;
                        sheet[d%2*64+x,d/2*64+y]=a[sx,sy];
                    }
                }
            }
            sheet.SaveAsPng(path+"/"+name+".png");
            states.Add(new{name,directions=directional?4:1});
        }
        void Item(string id,string label,string parent,string extra)
        {
            var proto="DH"+key+"Interior"+id;
            Yml.Append($"\n- type: entity\n  parent: {parent}\n  id: {proto}\n  name: {key} {id}\n  components:\n  - type: Sprite\n    sprite: _TDH/{key}/Interior.rsi\n{extra}");
            Ftl.Append($"ent-{proto} = {prefix} • {label}\n");
        }
        void Desk()
        {
            Plate(0,2,64,62,Rim,Steel);
            Plate(0,0,64,59,shell);
            Box(3,4,58,50,0x566373);
            Box(4,5,56,48,fabric);
            Box(6,7,52,1,Steel);
            Box(3,54,58,2,trim);
            for(int x=20;x<45;x+=4) Box(x,59,2,3,Ink);
            foreach(int x in new[]{5,56})foreach(int y in new[]{6,48})Stud(x,y);
        }
        Sheet("full",Desk,false);
        for(int i=0;i<8;i++)Sheet("state_"+i,Desk,true,i);
        Item("Desk","бронированный стол","TableReinforced",$"  - type: Icon\n    sprite: _TDH/{key}/Interior.rsi\n    state: full\n");
        void Chair(bool command)
        {
            foreach(int x in new[]{16,43})foreach(int y in new[]{17,46})Plate(x,y,6,9,Ink,Steel);
            Plate(13,15,38,38,shell);
            Plate(16,16,32,34,fabric,Steel);
            for(int y=26;y<46;y+=6){Box(19,y,26,1,Ink);Box(20,y+1,24,1,Rim);}
            foreach(int x in new[]{10,46})
            {
                Plate(x,20,8,24,shell,Steel); Box(x+2,23,4,15,Ink);
                Box(x+2,36,4,4,command?signal:trim);
            }
            Plate(13,10,38,15,fabric,shell);
            Box(16,13,32,2,trim);
            if(command)
            {
                Plate(20,5,24,13,Ink,shell);Box(23,9,18,4,fabric);
                for(int i=0;i<3;i++)Box(28+3*i,19,2,3,trim);
            }
        }
        Sheet("seat",()=>Chair(false));Sheet("captain",()=>Chair(true));
        Item("Seat","вахтенное кресло","ChairOfficeDark","    state: seat\n");
        Item("Captain","командирское кресло","ComfyChair","    state: captain\n");
        void Bunk()
        {
            Plate(9,1,46,62,Rim,Steel); Plate(11,2,42,58,shell);
            Plate(14,4,36,52,0xc0c7ca,White);
            Plate(18,6,28,13,White);Box(21,15,22,2,0xbac4cc);
            Box(14,23,36,32,fabric);Box(14,23,36,3,trim);
            Box(16,27,2,26,Rim);Box(46,27,2,26,Ink);
            for(int i=0;i<4;i++)Box(19+i*2,30+i,17-i*3,1,Rim);
            Plate(10,54,44,7,shell,Steel);
            foreach(int x in new[]{9,50})Plate(x,20,5,21,Rim,Steel);
        }
        Sheet("bunk",Bunk);
        Item("Bunk","корабельная койка","Bed","    state: bunk\n");
        void ScreenFrame()
        {
            Plate(21,27,22,12,Rim,Steel);
            Plate(6,5,52,29,shell,White);
            Plate(9,8,46,22,Ink,Rim);
            Box(11,10,42,18,0x081422);
            Box(14,31,16,2,trim);
            for(int i=38;i<51;i+=3)Box(i,31,2,2,Ink);
            foreach(int x in new[]{4,56}){Box(x,11,4,17,Ink);Box(x+1,13,2,9,Steel);}
            if(f==1)
            {
                Plate(15,1,34,6,fabric,Steel);
                for(int i=18;i<46;i+=4) Box(i,3,2,2,Ink);
                foreach(int x in new[]{3,55})Plate(x,7,6,25,fabric,shell);
            }
            if(f==2)
            {
                Plate(4,3,56,6,fabric,shell);
                foreach(int x in new[]{5,52})
                {
                    Plate(x,27,7,9,Rim,Steel);
                    Stud(x+2,29);
                }
                for(int i=0;i<5;i++)Box(38+i*3,5,1,2,trim);
            }
        }
        void Keys()
        {
            Plate(9,37,46,16,shell,Steel);Box(12,39,40,12,Ink);
            for(int y=40;y<=48;y+=4)for(int x=13;x<40;x+=4) Box(x,y,3,2,Steel);
            Box(43,40,7,9,Rim);Box(20,49,12,1,White);
        }
        void KeyLight()
        {
            Box(44,41,5,2,signal);Box(44,45,2,3,signal);Box(14,40,2,2,signal);
        }
        void Screen(int n)
        {
            int c=Stations[n].Accent;
            Box(11,10,42,18,0x102335);
            for(int x=12;x<52;x+=5)Box(x,11,1,16,0x1b3444);
            for(int y=11;y<28;y+=4)Box(12,y,40,1,0x1b3444);
            Box(12,11,9,1,c);
            for(int j=0;j<3;j++)Box(44,12+3*j,7-j,1,c);
            if(n<2)
            {
                for(int i=0;i<80;i++)
                {
                    double t=i*Math.PI/40;
                    int x=(int)Math.Round(11*Math.Cos(t));
                    Box(29+x,19+(int)Math.Round((n==0?7:4)*Math.Sin(t))-(n==0?0:x/4),1,1,c);
                }
                Box(27,17,5,5,c);Box(29,13,1,12,White);
                Box(n==0?36:20,15,3,3,White);
            }
            if(n==2)
            {
                Box(14,18,27,4,c); Box(18,16,13,8,c);
                for(int x=21;x<34;x+=5)Box(x,16,1,8,Ink);
                Box(23,16,3,3,0xff293a);Box(32,19,4,2,White);
            }
            if(n==3)
            {
                int[] y=[20,20,20,18,22,12,25,18,20,20,20,20,19,20];
                for(int i=1;i<y.Length;i++)Box(12+2*i,Math.Min(y[i],y[i-1]),2,1+Math.Abs(y[i]-y[i-1]),c);
                Box(46,21,2,6,c);Box(44,23,6,2,c);
            }
            if(n==4)for(int i=0;i<9;i++)
            {
                int h=3+(i*7)%12;Box(13+i*3,26-h,2,h,c);
            }
            if(n==5)for(int i=0;i<3;i++)
            {
                Box(14,14+5*i,24,3,Rim);Box(14,14+5*i,20-i*5,3,c);
            }
        }
        Sheet("frame",ScreenFrame);Sheet("keyboard",Keys);Sheet("keys",KeyLight);
        Sheet("panel",()=>{Plate(34,30,17,11,Ink,Steel);Box(37,34,10,1,Gold);Box(37,36,7,1,0xe34941);});
        for(int i=0;i<Stations.Length;i++)
        {
            var (id,label,parent,color)=Stations[i];
            Sheet("screen"+id,()=>Screen(i));
            Item(id,"терминал • "+label,parent,
                $"  - type: ComputerVisuals\n    stateFrame: frame\n    stateKeyboard: keyboard\n    stateKeys: keys\n    stateScreen: screen{id}\n    statePanel: panel\n  - type: PointLight\n    color: \"#{color:x6}\"\n");
        }
        void Lamp(string state)
        {
            if(state=="glow")
            {
                Box(12,50,40,5,0xc0eaff);Box(13,51,38,3,0xffffff);
                return;
            }
            Plate(5,43,54,18,shell,Steel);Box(9,47,46,11,Ink);
            foreach(int x in new[]{6,54}) {Box(x,46,4,12,trim);Stud(x,51);}
            if(state!="empty")Box(12,50,40,5,state=="burned"?0x4a4b52:Steel);
            if(state=="broken")
            {
                for(int i=0;i<5;i++)Box(26+i,50+i,12,1,Ink);
                Box(33,50,2,2,White);
            }
            Box(23,44,18,1,Rim);
        }
        foreach(string state in new[]{"base","glow","burned","broken","empty"})Sheet(state,()=>Lamp(state));
        Item("Tube","палубный светильник","Poweredlight","");
        Item("LED","светильник дневного света","PoweredlightLED","");
        Item("Sodium","натриевый светильник","PoweredlightSodium","");
        Meta(path,states,key);

        // Contact sheet at 2x, using the same transparent layers as the game.
        using var sample=new Image<Rgba32>(1280,448,new Rgba32(22,30,43));
        void At(int col,int row,Action paint)
        {
            ClearCell();paint();Paste(sample,col*128,16+row*144,2);
        }
        using var backdrop=f==0?null:Image.Load<Rgba32>("Resources/Textures/_RMC14/Structures/Walls/"+
            (f==1?"almayer_black.rsi/wall.png":"hybrisa_wall.rsi/strata_bare_outpost_.png"));
        for(int i=0;i<10;i++)
        {
            At(i,0,()=>Floor(7));
            At(i,1,()=>Floor(8));
            At(i,2,()=>
            {
                if(backdrop==null)Wall(0,false,true,true,false,false);
                else for(int y=0;y<64;y++)for(int x=0;x<64;x++)a[x,y]=backdrop[x/2,y/2];
            });
        }
        for(int i=0;i<6;i++)
        {
            At(i,0,Desk);At(i,0,ScreenFrame);At(i,0,Keys);At(i,0,KeyLight);At(i,0,()=>Screen(i));
            At(i,1,()=>Chair(i==0));
        }
        At(6,0,Desk);At(7,0,Desk);At(7,0,ScreenFrame);At(7,0,Keys);
        At(6,1,()=>Chair(true));At(7,1,()=>Chair(false));
        foreach(int i in new[]{8,9}){At(i,0,Bunk);At(i,1,()=>{Bunk();Rotate();});}
        for(int i=0;i<10;i+=2)
        {
            At(i,2,()=>Lamp(i switch {4=>"burned",6=>"broken",8=>"empty",_=>"base"}));
            if(i==0)At(i,2,()=>Lamp("glow"));
        }
        sample.SaveAsPng($"bin/Interior{key}.png");
    }

    public static void Interiors()
    {
        Yml.Clear().Append("# Generated by FieldArt --interiors\n"); Ftl.Clear();
        for(int f=0;f<Fleets.Length;f++)InteriorsFor(f);
        File.WriteAllText("Resources/Prototypes/_DarkestHour/Carrier/interiors64.yml",Yml.ToString());
        File.WriteAllText("Resources/Locale/ru-RU/_DarkestHour/interiors64.ftl",Ftl.ToString());
    }
}
