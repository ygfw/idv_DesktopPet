using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.IO;

static class Palm {
    public static readonly Cursor Hand=Create();
    public static byte[] Picture(){
        var v=new DrawingVisual();
        using(var g=v.RenderOpen()){
            var edge=new Pen(new SolidColorBrush(Color.FromRgb(69,49,43)),2.1){LineJoin=PenLineJoin.Round};
            var outline=Geometry.Parse("M14,37 C12,34 8,30 4,24 C1,19 5,16 9,19 L15,24 L10,10 C9,6 15,4 17,9 L21,19 L19,6 C19,1 25,1 26,6 L28,18 L29,7 C30,3 36,4 36,9 L35,20 L38,13 C40,9 45,11 44,16 L41,29 Q40,35 35,39 L14,37 Z");
            g.DrawGeometry(Brushes.White,edge,outline);
            g.DrawRoundedRectangle(Brushes.FloralWhite,edge,new Rect(12,36,25,9),4,4);
            g.DrawGeometry(null,new Pen(Brushes.Tan,1.6),Geometry.Parse("M15,24 Q23,23 23,31"));
        }
        var b=new RenderTargetBitmap(48,48,96,96,PixelFormats.Pbgra32);b.Render(v);
        var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(b));
        using(var s=new MemoryStream()){e.Save(s);return s.ToArray();}
    }
    static Cursor Create(){
        var png=Picture();
        using(var s=new MemoryStream())using(var w=new BinaryWriter(s)){
            w.Write(new byte[]{0,0,2,0,1,0,48,48,0,0,24,0,23,0});
            w.Write(png.Length);w.Write(22);w.Write(png);s.Position=0;
            return new Cursor(s,true);
        }
    }
}

partial class Actor {
    public bool OnCrown(double y) {
        // The neck joint differs between the full-height and chibi rigs.
        return y>=0 && y<(1-joints[15].Y/22)*.68;
    }
}

sealed class HeadPats {
    public double Last=-10,Lean,Side=1,Nuzzle,Look;
    double entered=-1,seen=-10,moved=-10,travel,phase,hop=-10,start;
    double px,py;
    bool resting;
    public bool Active {get;private set;}
    public double Hop(double now){return now-hop;}
    public double Joy(double now){
        if(Active)return Math.Min(1,(now-start)/.18);
        return Math.Max(0,1-Hop(now)/.21);
    }
    public bool Update(double now,bool over,double x,double y,bool allowed) {
        if(!allowed){
            Active=resting=false;Last=hop=-10;entered=-1;return false;
        }
        if(Hop(now)<1.05){px=x;py=y;seen=now;return false;}
        if(over){
            if(entered<0){
                entered=now;travel=phase=0;px=x;py=y;resting=false;
            }
            seen=now;
            double distance=Math.Sqrt((x-px)*(x-px)+(y-py)*(y-py));
            if(distance>=.003){
                travel+=Math.Min(.12,distance);phase+=Math.Min(.75,distance*13);
                moved=now;px=x;py=y;
            }
            Lean+=.32*(Math.Max(-.92,Math.Min(.92,-x*5.8))-Lean);
            Look+=.26*(Math.Tanh(x*5)*.48-Look);
            Nuzzle+=.34*(.22+.17*Math.Sin(phase)+Math.Max(-.18,Math.Min(.18,y*2.4))-Nuzzle);
            if(!Active && now-entered>=.14 && (travel>=.095 || (!resting && now-entered>=.48))){
                Active=true;start=moved=Last=now;Side=x>0?-1:1;
                return true;
            }
            if(Active && now-Last>1.16 && now-moved<.28){Last=now;Side=-Side;}
        }
        // Briefly tolerate the pointer crossing a gap between moving locks.
        if(Active && (now-moved>=.72 || now-seen>=.42)){
            Active=false;resting=true;travel=0;hop=now;Last=now;Side=-Side;
        }
        if(!Active && !over && now-seen>.42)entered=-1;
        return false;
    }
}

sealed class Affection : FrameworkElement {
    static readonly Geometry heart=Geometry.Parse("M0,9 C-2,7 -11,1 -10,-5 C-9,-11 -3,-11 0,-7 C3,-11 9,-11 10,-5 C11,1 2,7 0,9 Z");
    static readonly Geometry star=Geometry.Parse("M0,-7 Q1,-1 6,0 Q1,1 0,7 Q-1,1 -6,0 Q-1,-1 0,-7 Z");
    static readonly Brush rose=new SolidColorBrush(Color.FromRgb(245,97,132));
    double age=10,side;
    public Affection(){IsHitTestVisible=false;}
    public void Frame(double elapsed,double direction){
        if(elapsed>=1.5 && age>=1.5)return;
        age=elapsed;side=direction;InvalidateVisual();
    }
    Motion mood;
    double time;
    static readonly Geometry tear=Geometry.Parse("M0,-9 C-3,-4 -7,0 -6,4 C-4,11 5,11 6,4 Q7,0 0,-9 Z");
    static readonly Geometry anger=Geometry.Parse("M-13,-4 Q-4,-4 -4,-13 M4,-13 Q4,-4 13,-4 M13,4 Q4,4 4,13 M-4,13 Q-4,4 -13,4");
    public void Mood(Motion m,double t){
        if(m!=Motion.Cry && m!=Motion.Angry && mood==Motion.Idle)return;
        mood=(m==Motion.Cry||m==Motion.Angry)?m:Motion.Idle;
        time=t;InvalidateVisual();
    }
    void Effects(DrawingContext dc){
        double k=ActualHeight/264;
        double fade=Math.Max(0,Math.Min(1,Math.Min(time,Actor.Duration(mood)-time)*3));
        dc.PushOpacity(fade);
        if(mood==Motion.Cry){
            for(int j=0;j<4;j++){
                int sign=j%2==0?1:-1;
                double p=(time*1.32+j*.25)%1;
                double x=ActualWidth/2+sign*k*(11+5*p);
                double y=ActualHeight*.203+k*(24*p*p);
                double r=k*.42;
                dc.PushOpacity(Math.Min(1,4*(1-p)));
                dc.PushTransform(new TranslateTransform(x,y));
                dc.PushTransform(new ScaleTransform(r,r));
                dc.DrawGeometry(Brushes.DeepSkyBlue,new Pen(Brushes.White,1.3),tear);
                dc.DrawEllipse(Brushes.White,null,new Point(-2,2),1.4,2);
                dc.Pop();dc.Pop();dc.Pop();
            }
        }else{
            double r=k*(1+.12*Math.Sin(time*16));
            dc.PushTransform(new TranslateTransform(ActualWidth*.68,ActualHeight*.14));
            dc.PushTransform(new ScaleTransform(r,r));
            dc.PushTransform(new RotateTransform(15+8*Math.Sin(time*9)));
            foreach(var pen in new[]{new Pen(Brushes.White,6),new Pen(Brushes.Crimson,3.5)}){
                pen.StartLineCap=pen.EndLineCap=PenLineCap.Round;dc.DrawGeometry(null,pen,anger);
            }
            dc.Pop();dc.Pop();dc.Pop();
        }
        dc.Pop();
    }
    protected override void OnRender(DrawingContext dc){
        if(mood!=Motion.Idle)Effects(dc);
        if(age<0||age>=1.5)return;
        for(int i=0;i<4;i++){
            double t=(age-i*.126)/1.1;
            if(t<0||t>=1)continue;
            double scale=ActualHeight/264*(i==0?1.1:.73)*Math.Min(1,t*7)*(.96+.15*Math.Sin(t*7));
            double x=ActualWidth*(.5+side*(.331+.045*Math.Sin(t*5+i*2)));
            double y=ActualHeight*(.235-.17*t+.027*Math.Sin(i*5));
            dc.PushOpacity(Math.Min(1,(1-t)*3.4));
            dc.PushTransform(new TranslateTransform(x,y));
            dc.PushTransform(new ScaleTransform(scale,scale));
            dc.PushTransform(new RotateTransform(side*(12*Math.Sin(5*t+i))));
            dc.DrawGeometry(i%2==0?rose:Brushes.Gold,new Pen(Brushes.White,1.6),i%2==0?heart:star);
            dc.Pop();dc.Pop();dc.Pop();dc.Pop();
        }
    }
}

partial class Pet {
    HeadPats pats;
    Affection hearts;
    void Mount(Actor next){
        actor=next;pats=new HeadPats();hearts=new Affection();
        var stage=new Grid();
        stage.Children.Add(actor);stage.Children.Add(hearts);
        Content=stage;
    }
}
