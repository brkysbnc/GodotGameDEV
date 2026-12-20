using Godot;
using System;

/// <summary>Kasaba (3D sahne): binalar, ışıklar, demirci ve yürüyen şövalye.</summary>
public partial class Village : Node3D
{
    public readonly Camera3D Camera=new() { Projection=Camera3D.ProjectionType.Orthogonal, Size=8.4f, RotationDegrees=new(-13,0,0) };
    public readonly Sprite3D Knight=new() { PixelSize=.061f, RegionEnabled=true, Offset=new(0,31), Billboard=BaseMaterial3D.BillboardModeEnum.Enabled, TextureFilter=BaseMaterial3D.TextureFilterEnum.Nearest };
    readonly Sprite3D smith=new() { PixelSize=.036f, RegionEnabled=true, Offset=new(0,39), Position=new(-4.1f,0,-1.4f), Billboard=BaseMaterial3D.BillboardModeEnum.Enabled, TextureFilter=BaseMaterial3D.TextureFilterEnum.Nearest };
    public float X;
    /// <summary>Kasaba sahnesini kurar.</summary>
    public void Build(Sprite3D hero)
    {
        AddChild(Camera);
        AddChild(new DirectionalLight3D { RotationDegrees=new(-36,-42,0),LightColor=new("aebeff"),LightEnergy=.85f,ShadowEnabled=true });
        Knight.Texture=hero.Texture;
        Knight.MaterialOverride=hero.MaterialOverride;
        smith.Texture=GD.Load<Texture2D>("res://art/smith/BLACKSMITH.png");
        AddChild(Knight);
        AddChild(smith);
        var rng=new Random(42);
        for(int i=-8;i<=8;i++)
        {
            Prop("pine",i*2,-12,7+rng.Next(7),0,true);
            for(int j=-4;j<=2;j++) Prop("Floor_Brick",i*2,2*j-1,.999f,0,false,-.02f);
        }
        foreach(int x in new[]{-12,-4,4,12})
        {
            float front=x==-4 || x==4?-2.7f:-4;
            int floors=x==4?2:1;
            for(int level=0;level<floors;level++)
            for(int col=-1;col<=1;col++)
            {
                int at=x+2*col;
                if(level==0 && col==0)
                {
                    Prop("Wall_UnevenBrick_Door_Round",at,front);
                    Prop("Door_2_Round",at-.53f,front-.07f);
                }
                else
                {
                    Prop("Wall_Plaster_Window_Wide_Round",at,front,1,0,false,level*3);
                    Prop("Window_Wide_Round1",at,front,1,0,false,level*3);
                    Prop("WindowShutters_Wide_Round_Open",at,front,1,0,false,level*3);
                    AddChild(new MeshInstance3D { Mesh=new BoxMesh { Size=new(1.6f,2.2f,.09f) },
                        MaterialOverride=new StandardMaterial3D { AlbedoColor=new("ffae55"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded },
                        Position=new(at,1.75f+level*3,front-.36f) });
                    Light(at,1.7f+level*3,front+.5f,1.3f,2);
                }
            }
            for(int side=-1;side<=1;side+=2)
            for(int z=1;z<5;z+=2)
            for(int level=0;level<floors;level++)
                Prop("Wall_UnevenBrick_Straight",x+side*3,front-z,1,side*90,false,level*3);
            Prop("Roof_Front_Brick6",x,front,1,0,false,3*floors);
            Prop("Roof_RoundTiles_6x4",x,front-4,1,0,false,3*floors);
            Prop("Prop_Chimney",x+1.9f,front-2,1,0,false,3*floors+1);
            Prop("Prop_Vine4",x-1.5f,front+.4f,1,0,false,3);
            Prop("Prop_Crate",x+2.6f,front+.8f,.8f,15);
        }
        for(int i=-8;i<=8;i++)
            Prop("Wall_UnevenBrick_Straight",i*2,-9);
        Prop("pine-crooked",.6f,-7.4f,3.7f,0,true);
        Prop("Prop_Crate",-.8f,-6,.7f,-17);
        Prop("Prop_Wagon",7.6f,-1.6f,.83f,68);
        foreach(int x in new[]{-9,-1,1,9})
        {
            Prop("lightpost-single",x,-2,1.9f,0,true);
            Light(x,2,-1.6f,2.8f,3);
        }
        foreach(int x in new[]{-8,-6,6,8}) Prop("Prop_WoodenFence_Single",x,3.8f);
        foreach(int side in new[]{-1,1})
        {
            Prop("pine-crooked",side*8.4f,3.6f,3.4f,0,true);
            Prop("rocks",side*5.2f,3.4f,1.6f,0,true);
        }
        Light(-4.7f,.8f,-.8f,4,3.1f);
    }

    /// <summary>Kasabaya bir 3D dekor nesnesi ekler.</summary>
    void Prop(string name,float x,float z,float scale=1,float rotation=0,bool forest=false,float y=0)
    {
        string path=forest?name+".glb":"village/"+name+".gltf";
        var prop=GD.Load<PackedScene>("res://art/"+path).Instantiate<Node3D>();
        prop.Position=new(x,y,z);
        prop.Scale=Vector3.One*scale;
        prop.RotationDegrees=new(0,rotation,0);
        AddChild(prop);
    }

    /// <summary>Kasabaya bir fener ışığı ekler.</summary>
    void Light(float x,float y,float z,float energy,float range) =>
        AddChild(new OmniLight3D {Position=new(x,y,z),LightColor=new("ff913c"),LightEnergy=energy,OmniRange=range});

    /// <summary>Şövalyeyi kasabada sağa sola yürütür ve kamerayı takip ettirir.</summary>
    public void Walk(float axis,float dt,float clock)
    {
        X=Math.Clamp(X+axis*dt*4.8f,-7,7);
        if(axis!=0) Knight.FlipH=axis<0;
        int frame=axis==0?32+(int)(clock*8)%6:160+(int)(clock*20)%12;
        Knight.RegionRect=new(frame%18*144+1,frame/18*64+1,142,62);
        Knight.Position=new(X,0,.5f);
        smith.RegionRect=new((int)(clock*8)%7*96,0,96,80);
        Camera.Position=new(X*.6f,4.4f,11);
    }
}
