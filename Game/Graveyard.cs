using Godot;
using System;

/// <summary>Savaş arenası (3D sahne). Mezarlık, mahzen, kule ve orman odalarını kurar. Sadece görüntüden sorumludur.</summary>
public partial class Graveyard : Node3D
{
    public ShaderMaterial Armor {get;private set;}
    public Camera3D Camera = new() { Projection = Camera3D.ProjectionType.Orthogonal, Size = 8, Position = new(0,3.4f,11), RotationDegrees = new(-11,0,0) };
    public Sprite3D Hero = Fighter(.069f,false);
    public readonly Sprite3D[] Rivals={Fighter(.025f,true),Fighter(.025f,true),Fighter(.025f,true)};
    public Sprite3D Foe {get;private set;}
    /// <summary>Kameranın ve animasyonların takip edeceği düşman sprite'ını seçer.</summary>
    public void FocusFoe(int index) => Foe=Rivals[index];
    readonly Node3D cemetery=new(), vault=new(), tower=new(), forest=new();
    public readonly Sprite3D Mage=Fighter(.0405f,false);
    public readonly Sprite3D Hunter=Fighter(.072f,false);
    public readonly Sprite3D Warrior=Fighter(.052f,false);
    /// <summary>Avcı Kapanı'nda Sylvaine'i tutan ağ. Sadece kurtarma savaşında görünür.</summary>
    public readonly Node3D Net=new() { Visible=false };
    public static readonly Vector3 CaptiveSpot=new(-.55f,.18f,-1.7f);
    readonly Random random = new(14);
    static Sprite3D Fighter(float size,bool flip) => new() { PixelSize=size, FlipH=flip, RegionEnabled=true, TextureFilter=BaseMaterial3D.TextureFilterEnum.Nearest, Billboard=BaseMaterial3D.BillboardModeEnum.Enabled, Offset=flip?new(-38,52):new(0,31), RenderPriority=5 };
    /// <summary>Kamerayı, ışıkları, karakter sprite'larını ve odaları oluşturur.</summary>
    public override void _Ready()
    {
        AddChild(Camera);
        AddChild(new WorldEnvironment { Environment = new Godot.Environment {
            BackgroundMode=Godot.Environment.BGMode.Color, BackgroundColor=new("1e293d"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color, AmbientLightColor=new("8993be"), AmbientLightEnergy=.22f,
            FogEnabled=true, FogLightColor=new("455476"), FogDensity=.016f, FogSkyAffect=0
        }});
        AddChild(new DirectionalLight3D { RotationDegrees=new(-37,-144,0),LightColor=new("87c4ff"),LightEnergy=.58f,ShadowEnabled=true });
        AddChild(new MeshInstance3D { Mesh=new BoxMesh {Size=new(60,.2f,60)}, Position=new(0,-.11f,0), MaterialOverride=new StandardMaterial3D { AlbedoColor=new("263044") }});
        for(int row=-3;row<=5;row++)
        for(int col=-6;col<=6;col++)
        {
            var stone=new BoxMesh {Size=new(1.09f,.04f,.58f)};
            AddChild(new MeshInstance3D { Mesh=stone, Position=new(col*1.11f+row%2*.5f,-.022f,row*.6f),
                MaterialOverride=new StandardMaterial3D { AlbedoColor=new Color("617498")*(.62f+random.Next(38)*.01f) } });
        }
        AddChild(cemetery);
        AddChild(tower);
        tower.Hide();
        AddChild(vault);
        vault.Hide();
        AddChild(forest);
        forest.Hide();
        Prop("crypt",0,-6,4);
        for(int i=-12;i<=12;i++)
        {
            Prop(i%2==0?"pine":"pine-crooked",i*1.3f,-10-random.Next(5),2+random.Next(3));
            Prop("iron-fence",i*1.5f,-4,1.5f);
            if(i!=0) Prop(i%3==0?"gravestone-cross-large":"gravestone-round",i*1.25f,-2.4f-(float)random.NextDouble(),1.2f+(float)random.NextDouble());
        }
        foreach(int side in new[]{-1,1})
        {
            Prop("pillar-obelisk",side*6.4f,-1,3.7f);
            Prop("gravestone-broken",side*5.6f,-.2f,2);
            Prop("rocks",side*5,2,1.5f);
            Prop("gravestone-cross-large",side*6.3f,2.7f,2.5f);
            Prop("lightpost-single",side*2.2f,-3.7f,2);
            cemetery.AddChild(new OmniLight3D { Position=new(side*2.2f,2.2f,-2.95f),LightColor=new("ffc277"),LightEnergy=2.3f,OmniRange=2.7f });
            foreach(float x in new[]{1.85f,4.75f})
            {
                var p=new Vector3(side*x,.42f,x>3?.7f:-1.7f);
                Prop("candle-multiple",p.X,p.Z,1.7f);
                cemetery.AddChild(new OmniLight3D { Position=p,LightColor=new("ff8935"),LightEnergy=1.65f,OmniRange=2.1f });
            }
        }
        AddChild(Hero);
        FocusFoe(0);
        foreach(var rival in Rivals)
        {
            AddChild(rival);
            rival.Visible=rival==Foe;
        }
        Mage.Offset=new(0,42);
        Mage.Visible=false;
        AddChild(Mage);
        Hunter.Offset=new(-2,22);
        Hunter.Visible=false;
        AddChild(Hunter);
        Warrior.Offset=new(0,20);
        Warrior.Visible=false;
        AddChild(Warrior);
        Hero.Texture=GD.Load<Texture2D>("res://art/Knight.png");
        Hero.MaterialOverride = new ShaderMaterial { Shader = new Shader { Code = @"
shader_type spatial;
render_mode unshaded, fog_disabled, cull_disabled;
uniform sampler2D sheet : source_color, filter_nearest;
uniform vec3 edge_tint : source_color = vec3(1.,.61,.12);
void vertex() { MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], MODEL_MATRIX[3]); }
void fragment() {
    vec4 c=texture(sheet,UV);
    vec2 step_uv=1.0/vec2(textureSize(sheet,0));
    vec2 local=mod(UV/step_uv,vec2(144.,64.));
    float rim=min(texture(sheet,UV-vec2(0.,step_uv.y)).a,texture(sheet,UV+vec2(step_uv.x,0.)).a);
    if(local.y<2. || local.x>142.) rim=0.;
    vec3 metal=max(vec3(.04),c.rgb-vec3(.073))*vec3(2.,2.2,2.65);
    ALBEDO=c.r>.55 ? edge_tint : metal+vec3(.33,.38,.46)*(1.-rim);
    ALPHA=c.a;
}" } };
        Armor=(ShaderMaterial)Hero.MaterialOverride;
        Armor.SetShaderParameter("sheet", Hero.Texture);
        foreach(var fighter in new[]{Hero,Foe,Rivals[1],Rivals[2],Mage,Hunter,Warrior})
            fighter.AddChild(new MeshInstance3D { Position=new(0,.008f,0), Scale=new(1,1,.51f),
                Mesh=new CylinderMesh {TopRadius=.89f,BottomRadius=.89f,Height=.009f},
                MaterialOverride=new StandardMaterial3D { AlbedoColor=new("080912"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded } });
    }
    /// <summary>Karşılaşmaya göre doğru odayı (mezarlık, mahzen, kule) gösterir.</summary>
    public void SetRoom(Encounter location)
    {
        cemetery.Visible=location is Encounter.Cemetery or Encounter.Patrol or Encounter.Raid or Encounter.Gate;
        // Zindan ve taht salonu da mahzen odasını kullanır (taş duvar ve sütunlar).
        vault.Visible=location is Encounter.Vault or Encounter.Cells or Encounter.Keep or Encounter.Throne;
        tower.Visible=location==Encounter.Tower;
        forest.Visible=location is Encounter.Trail or Encounter.Grove or Encounter.Snare;
        if(tower.Visible && tower.GetChildCount()==0) BuildTower();
        if(forest.Visible && forest.GetChildCount()==0) BuildForest();
        if(!vault.Visible || vault.GetChildCount()>0) return;
        for(int i=-4;i<=4;i++)
        {
            for(int j=0;j<3;j++)
            {
                var wall=GD.Load<PackedScene>("res://art/village/Wall_UnevenBrick_Straight.gltf").Instantiate<Node3D>();
                wall.Position=new(2*i,3*j,-5.2f);
                vault.AddChild(wall);
            }
            var pillar=GD.Load<PackedScene>("res://art/pillar-obelisk.glb").Instantiate<Node3D>();
            pillar.Position=new(i*3,0,-4);
            pillar.Scale=new(3,6,3);
            foreach(var part in pillar.FindChildren("*","MeshInstance3D",true,false))
                ((MeshInstance3D)part).MaterialOverride=new StandardMaterial3D {AlbedoColor=new("402e41")};
            vault.AddChild(pillar);
        }
        foreach(float x in new[]{-5.5f,-1.5f,1.5f,5.5f})
        {
            var candles=GD.Load<PackedScene>("res://art/candle-multiple.glb").Instantiate<Node3D>();
            candles.Position=new(x,0,-2.5f);
            candles.Scale=Vector3.One*3;
            vault.AddChild(candles);
            vault.AddChild(new OmniLight3D { Position=new(x,1,-2.7f),LightColor=new("ff741e"),OmniRange=4.3f,LightEnergy=2.65f });
            vault.AddChild(new OmniLight3D { Position=new(x,3,-4.4f),LightColor=new("ff4613"),OmniRange=3,LightEnergy=.85f });
        }
    }

    /// <summary>Kule odasının dekorunu kurar.</summary>
    void BuildTower()
    {
        for(int i=-4;i<=4;i++)
        {
            void Place(string part,float y,float z)
            {
                var piece=GD.Load<PackedScene>("res://art/village/"+part+".gltf").Instantiate<Node3D>();
                piece.Position=new(i*2,y,z);
                tower.AddChild(piece);
            }
            Place("Wall_UnevenBrick_Straight",-2,-5);
            if(i==0) continue;
            for(int row=0;row<=1;row++)
            {
                Place("Wall_Plaster_Window_Wide_Round",1+row*3,-5);
                Place("Window_Wide_Round1",1+row*3,-5);
            }
            if(Math.Abs(i)!=2) continue;
            var column=GD.Load<PackedScene>("res://art/pillar-obelisk.glb").Instantiate<Node3D>();
            column.Scale=new(2.2f,6,2.2f);
            column.Position=new(i*2+Math.Sign(i),0,-4.4f);
            tower.AddChild(column);
        }
        foreach(float x in new[]{-5f,0f,5f})
        {
            tower.AddChild(new OmniLight3D {Position=new(x,2,-3.2f),LightColor=new("8b62ff"),LightEnergy=3,OmniRange=5});
            tower.AddChild(new OmniLight3D {Position=new(x,3,-5.9f),LightColor=new("50bfff"),LightEnergy=6,OmniRange=4});
        }
        var moon=new StandardMaterial3D {AlbedoColor=new("cdeeff"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        tower.AddChild(new MeshInstance3D { Mesh=new SphereMesh {Radius=.62f,Height=1.24f},Position=new(0,1.6f,-7.5f),MaterialOverride=moon });
        var glow=new StandardMaterial3D {AlbedoColor=new("9b66ff"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded};
        for(int i=0;i<3;i++)
            tower.AddChild(new MeshInstance3D {Mesh=new TorusMesh {InnerRadius=1.18f+i*.24f,OuterRadius=1.22f+i*.24f},
                Position=new(0,.04f,-2.45f),MaterialOverride=glow});
    }

    /// <summary>Sisli Orman odasını kurar: sık çamlar, kayalar, yeşil sis ışıkları ve Sylvaine'in ağı.</summary>
    void BuildForest()
    {
        var rng=new Random(7);
        for(int row=0;row<3;row++)
        for(int i=-11;i<=11;i++)
            Prop((i+row)%2==0?"pine":"pine-crooked",i*1.2f+row*.5f,-4.5f-row*2.6f-(float)rng.NextDouble(),2.4f+row+rng.Next(2),forest,"35583f");
        foreach(int side in new[]{-1,1})
        {
            Prop("rocks",side*5.4f,1.8f,1.9f,forest,"6f7a66");
            Prop("rocks",side*6.6f,-1.6f,1.3f,forest,"6f7a66");
            Prop("pine",side*7.2f,.6f,3.4f,forest,"2f4d39");
            forest.AddChild(new OmniLight3D { Position=new(side*3.2f,2.4f,-2.4f),LightColor=new("9cf0a6"),LightEnergy=1.9f,OmniRange=4.2f });
        }
        forest.AddChild(new OmniLight3D { Position=new(0,3,-5),LightColor=new("b8ffd2"),LightEnergy=2.4f,OmniRange=6 });
        var rope=new StandardMaterial3D { AlbedoColor=new("c9b48a"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded };
        forest.AddChild(Net);
        for(int i=0;i<3;i++)
            Net.AddChild(new MeshInstance3D { Mesh=new TorusMesh {InnerRadius=.62f+i*.1f,OuterRadius=.65f+i*.1f},
                Position=CaptiveSpot+new Vector3(0,.95f+i*.32f,.15f),RotationDegrees=new(90,0,0),MaterialOverride=rope });
    }

    /// <summary>Bir odaya 3D dekor nesnesi ekler. Renk verilmezse mezarlık tonlarını kullanır.</summary>
    void Prop(string name,float x,float z,float scale,Node3D room=null,string tint=null)
    {
        var node=GD.Load<PackedScene>("res://art/"+name+".glb").Instantiate<Node3D>();
        node.Position=new(x,0,z); node.Scale=Vector3.One*scale; (room??cemetery).AddChild(node);
        foreach(var child in node.FindChildren("*","MeshInstance3D",true,false))
        {
            var mesh=(MeshInstance3D)child;
            if(mesh.GetActiveMaterial(0) is StandardMaterial3D mat)
            {
                var shaded=(StandardMaterial3D)mat.Duplicate();
                shaded.AlbedoColor=tint!=null?new(tint):name.StartsWith("pine")?new("444169"):new("9993a0");
                mesh.MaterialOverride=shaded;
            }
        }
    }
}
