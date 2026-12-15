using Godot;
using System;

public partial class RelicPreview
{
    // Same joint chain drives the visible gauntlet and the grip, including slow playback.
    readonly record struct Arm(Vector2 Shoulder,Vector2 Elbow,Vector2 Wrist,float Lean)
    {
        public float Angle => (Wrist-Elbow).Angle()-Mathf.DegToRad(61);
    }
    Arm arm;

    static Arm Downstroke(float phase)
    {
        float u=Math.Clamp(phase,0,1);
        float lean=u*u*(3-2*u);
        float turn=u*u*(2-u);
        Vector2 Forearm(float v) => Vector2.FromAngle(Mathf.DegToRad(-99+164*v))*7;
        Vector2 Upper(float v) => Vector2.FromAngle(Mathf.DegToRad(-21+66*v))*8;
        var start=new Vector2(Heavy[8].X,Heavy[8].Y)-Upper(0)-Forearm(0);
        var end=new Vector2(Heavy[9].X,Heavy[9].Y)-Upper(1)-Forearm(1);
        Vector2 shoulder=start.Lerp(end,lean);
        Vector2 elbow=shoulder+Upper(lean);
        return new(shoulder,elbow,elbow+Forearm(turn),lean);
    }

    static float Lunge(float t) => Mathf.SmoothStep(SwingStart,Contact,t)*.46f;

    const float FireLife=.29f;
    static readonly Color[] Fire={Colors.Transparent,new("bd2317"),new("f04613"),new("ff8116"),new("ffb52a"),new("ffdf46"),new("fff5a0")};
    readonly int[,] heatMap=new int[80,144];

    void DrawWake()
    {
        // Keep the fire on the knight's pixel grid, fixed to the ground during the step.
        Array.Clear(heatMap);
        float px=ScalePx;
        var origin=Cell(new(0,-16))+Vector2.Right*((Lunge(Contact)-Lunge(time))/actor.PixelSize*px);
        void Ember(Vector2 point,float radius,int heat)
        {
            if(radius<=0 || point.Y<4) return;
            int cx=Mathf.RoundToInt(point.X), cy=Mathf.RoundToInt(point.Y)+16;
            int r=(int)radius;
            for(int y=-r;y<=r;y++)
            for(int x=-r;x<=r;x++)
            {
                float d=MathF.Sqrt(x*x+y*y);
                if(d>radius || cx+x<0 || cx+x>=144 || cy+y<0 || cy+y>=80) continue;
                ref int cell=ref heatMap[cy+y,cx+x];
                cell=Math.Max(cell,heat-(int)(d*heat/(radius+.6f)));
            }
        }

        // Sample the same path at both playback speeds. Older sections tear off and rise.
        for(int i=0;i<=96;i++)
        {
            float u=i/96f, t=Mathf.Lerp(SwingStart,Contact,u);
            if(t>time) break;
            float age=(time-t)/FireLife;
            if(age>=1) continue;
            var pose=Downstroke(u);
            var dir=Vector2.FromAngle(pose.Angle);
            var grip=pose.Wrist+Vector2.Right*((Lunge(t)-Lunge(Contact))/actor.PixelSize);
            float curl=MathF.Sin(i*.71f+age*9)+.6f*MathF.Sin(i*1.39f-age*15);
            float width=Mathf.SmoothStep(.02f,.32f,u)*(4.1f+1.55f*curl)-age*age*10;
            var p=grip+dir*(21+curl)+new Vector2(age*curl*2,-age*age*6);
            Ember(p-dir*2,width+.6f,3);
            Ember(p+dir*1.5f,width*.8f,age<.38f?6:5);
            if(i%3!=0 || u<.14f) continue;
            float reach=(6+i*17%9)*Mathf.SmoothStep(0,.36f,age);
            for(int j=1;j<=6;j++)
            {
                float v=j/6f;
                var offset=new Vector2(v*(i%11-5)+MathF.Sin(v*6+i+age*9)*v*2,-v*reach);
                Ember(p+offset,width*.58f-1.7f*v,4);
            }
            if(age>.12f && age<.72f+i%5*.04f)
            {
                var spark=p+dir*(4+i%4)+Vector2.Up*(age*8);
                Ember(spark,.8f,age<.48f?5:3);
                Ember(spark+new Vector2(i%5-2,1),.55f-age,3);
            }
        }
        float hit=(time-Contact)/FireLife;
        if(hit>=0 && hit<1)
        {
            for(int i=0;i<18;i++)
            {
                var pos=new Vector2(96+i%8+hit*(i*11%31-9),59-hit*(12+i*13%24)+hit*hit*11);
                Ember(pos,(2+i%3)*(1-hit)-.45f,hit<.45f?6:4);
            }
        }
        for(int y=0;y<79;y++)
        for(int x=0;x<144;x++)
        {
            int level=heatMap[y,x];
            if(level==0) continue;
            int start=x;
            while(x+1<144 && heatMap[y,x+1]==level) x++;
            var a=(origin+new Vector2(start-.5f,y-.5f)*px).Round();
            var b=(origin+new Vector2(x+.5f,y+.5f)*px).Round();
            DrawRect(new Rect2(a,b-a),Fire[level]);
        }
    }

    static void CheckSwing()
    {
        foreach(int i in new[]{8,9})
        {
            var pose=Downstroke(i-8);
            if(pose.Wrist.DistanceTo(new(Heavy[i].X,Heavy[i].Y))>.01f ||
               Math.Abs(Mathf.RadToDeg(pose.Angle)-Heavy[i].Z)>.01f)
                throw new InvalidOperationException("Wrist discontinuity at attack boundary");
        }
        for(int i=0;i<=100;i++)
        {
            var pose=Downstroke(i/100f);
            if(Math.Abs(pose.Shoulder.DistanceTo(pose.Elbow)-8)>.001f ||
               Math.Abs(pose.Wrist.DistanceTo(pose.Elbow)-7)>.001f ||
               Math.Abs((pose.Wrist-pose.Elbow).AngleTo(Vector2.FromAngle(pose.Angle))+Mathf.DegToRad(61))>.001f)
                throw new InvalidOperationException("Invalid swing pose");
        }
        GD.Print("101 swing poses and both transitions passed");
    }

    // Intermediate silhouettes between the sheet's raised and kneeling poses.
    void DrawSwingBody()
    {
        Color cloth=new("101217"), shade=new("211e2a"), steel=new("403c48"), rim=new("8a8da5");
        void Span(int x,int y,int width,Color color)
        {
            var pos=(Cell(new(x,y))-Vector2.One*ScalePx*.5f).Round();
            DrawRect(new Rect2(pos,new Vector2(width*ScalePx+1,ScalePx+1)),color);
        }
        var s=arm.Shoulder.Round();
        int neck=(int)s.Y-3;
        int prevLeft=0;
        for(int y=neck;y<=62;y++)
        {
            float t=(float)(y-neck)/(62-neck);
            int left=(int)MathF.Round(Mathf.Lerp(s.X-5,55+2*arm.Lean,t*t*t));
            int right=(int)MathF.Round(Mathf.Lerp(s.X+6,70+11*arm.Lean,t));
            Span(left,y,right-left+1,cloth);
            if(left<prevLeft) Span(left,y,prevLeft-left,rim);
            if(y>=57 && y<=61)
            {
                int fold=(int)MathF.Round((y-56)*arm.Lean);
                if(fold>0) Span(left-fold,y,fold,y==57?rim:cloth);
            }
            prevLeft=left;
            if(y>=51 && y<58 && arm.Lean<.48f)
                Span(right+1+(y-51)/2,y,1,rim);
        }
        int hx=(int)s.X+(int)MathF.Round(1+3*arm.Lean), hy=neck-5;
        for(int y=0;y<12;y++)
        {
            int left=hx-Math.Min(y+1,5);
            int right=hx+Math.Min(y+1,6);
            Span(left,hy+y,right-left+1,cloth);
            if(y<7) Span(left,hy+y,2,steel);
            if(y<6) Span(left,hy+y,y==0?3:1,rim);
            if(y>0 && y<7) Span(right,hy+y,1,y<5?rim:shade);
        }
        Span(hx+2,hy+5,1,shade);
        // Stamp the overlapping plates onto the same pixel grid as the cloak.
        void Plate(Vector2 a,Vector2 b,float from,float to)
        {
            for(int i=0;i<=9;i++)
            {
                var p=a.Lerp(b,i/9f).Round();
                float radius=Mathf.Lerp(from,to,i/9f);
                for(int j=-(int)radius;j<=(int)radius;j++)
                {
                    int w=(int)MathF.Sqrt(radius*radius-j*j);
                    Span((int)p.X-w,(int)p.Y+j,2*w+1,Math.Abs(j)==(int)radius?shade:steel);
                    if(j==0) Span((int)p.X-w,(int)p.Y,1,new Color("625c6d"));
                }
            }
        }
        Plate(arm.Shoulder,arm.Elbow,3.5f,2.7f);
        Plate(arm.Elbow,arm.Wrist,2.7f,1.9f);
    }
}
