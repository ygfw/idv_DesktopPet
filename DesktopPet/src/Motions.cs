using System;
using System.Windows.Media.Media3D;

enum Motion { Idle, Cheer, Sit, Dance, Bounce, Sway, Cry, Angry }

partial class Actor {
    public static double Duration(Motion action) {
        switch(action) {
            case Motion.Cheer:return 4.4;
            case Motion.Sit:return 6.6;
            case Motion.Dance:return 5.6;
            case Motion.Bounce:return 4.6;
            case Motion.Sway:return 3.6;
            case Motion.Cry:return 5.4;
            case Motion.Angry:return 4.4;
            default:return 0;
        }
    }
    static double Smooth(double t) {
        t=Math.Max(0,Math.Min(1,t));
        return t*t*(3-2*t);
    }
    static double Hold(double t,double start,double end,double ramp) {
        return Smooth((t-start)/ramp)*Smooth((end-t)/ramp);
    }
    void Aim(int index,Point3D end,Vector3D target,double amount) {
        var pivot=joints[index];
        var matrix=transforms[index];
        var axis=matrix.Transform(end-pivot);
        var cross=Vector3D.CrossProduct(axis,target);
        if(cross.LengthSquared<1e-9)return;
        matrix.RotateAt(new Quaternion(cross,amount*Vector3D.AngleBetween(axis,target)),matrix.Transform(pivot));
        transforms[index]=matrix;
    }
    void Arm(int side,Vector3D upper,Vector3D lower,double amount) {
        int index=side<0?19:46;
        var old=transforms[index];
        old.Invert();
        Aim(index,joints[index+1],upper,amount);
        var elbow=transforms[index+1]*old;
        elbow.Append(transforms[index]);
        transforms[index+1]=elbow;
        Aim(index+1,joints[index+2],lower,amount);
        for(int i=index+2;i<index+24;i++)transforms[i]=transforms[index+1];
    }
    void Leg(int side,double sit,double step,double bend) {
        int thigh=side<0?76:81;
        int foot=side<0?6:9;
        var knee=joints[thigh+1];
        var ankle=new Point3D(side*1.04,1.45,.93);
        if(sit>0) {
            Aim(thigh,knee,new Vector3D(side*3.1,.4,-3.2),sit);
        } else {
            Turn(thigh,step*34+bend*30,0,side*5*step);
        }
        var shin=Matrix3D.Identity;
        shin.Translate(transforms[thigh].Transform(knee)-knee);
        transforms[thigh+1]=shin;
        if(sit>0) {
            Aim(thigh+1,ankle,new Vector3D(-side*4,-1.2+side*.38,-1.2+side*.9),sit);
        } else {
            Turn(thigh+1,-Math.Abs(step)*36-bend*30,0,0);
            var delta=transforms[thigh].Transform(knee)-transforms[thigh+1].Transform(knee);
            transforms[thigh+1].Translate(delta);
        }
        var boot=Matrix3D.Identity;
        boot.RotateAt(new Quaternion(new Vector3D(0,1,0),side*84*sit),ankle);
        boot.Translate(transforms[thigh+1].Transform(ankle)-ankle);
        transforms[foot]=boot;
    }
    double Animate(Motion action,double t,double dragSwing) {
        double amount=Hold(t,0,Duration(action),.52);
        double sit=0,left=0,right=0,bend=0,lift=0;
        if(action==Motion.Sit) {
            sit=Hold(t,0,6.6,.94);
            yaw.Angle+=sit*(9+6*Math.Sin(t*1.8));
            double think=Hold(t,1.15,5.5,.65);
            Arm(-1,new Vector3D(-.55,-1.8,-1.45),new Vector3D(1,1.95,-.4),think);
            Arm(1,new Vector3D(.75,-1.8,-1.4),new Vector3D(-1.4,-1,-1.4),sit);
        }
        if(action==Motion.Cheer) {
            double up=Hold(t,.25,2.25,.39)+Hold(t,2.26,3.99,.39);
            double pulse=Math.Sin(7*t);
            left=up*Math.Max(0,pulse);
            right=up*Math.Max(0,-pulse);
            bend=Hold(t,0,.53,.22)+Hold(t,2,2.55,.22);
            foreach(int side in new[]{-1,1})
                Arm(side,new Vector3D(side*(1.45+.5*pulse),1.8,-.42),new Vector3D(side*(.45+.8*pulse),2,-.38),up);
            lift=.42*up*Math.Abs(pulse);
        }
        if(action==Motion.Dance) {
            double beat=Math.Sin(t*5.1);
            yaw.Angle+=360*Smooth((t-1.1)/3.3)+30*beat*amount;
            left=amount*Math.Max(0,beat);
            right=amount*Math.Max(0,-beat);
            double open=Hold(t,3.8,5.45,.55);
            Arm(-1,new Vector3D(-1.5,-1.4+open*2,-1.2),new Vector3D(1.3-open*3,1.4,-1),amount);
            Arm(1,new Vector3D(1.8,-1+open*2,-.75),new Vector3D(-1.7+open*3.4,.5,-.6),amount);
        }
        if(action==Motion.Bounce) {
            double jump=Math.Max(0,1-Math.Pow((t-2.45)/.62,2));
            bend=Hold(t,1.28,1.94,.29)+Hold(t,3,3.62,.29);
            lift=jump*2.55;
            left=jump*.75;right=jump*.32;
            foreach(int side in new[]{-1,1})
                Arm(side,new Vector3D(side*1.25,-1.18,-1.8),new Vector3D(-side*1.28,2,.15),Hold(t,side<0?.76:.05,3.72,.52));
        }
        if(action==Motion.Sway) {
            double beat=Math.Sin(4*t);
            foreach(int side in new[]{-1,1}) {
                double high=(1+side*beat)*.5;
                Arm(side,new Vector3D(side*1.5,-1.5+high*3.8,-.84),new Vector3D(-side*1.4,high*1.8+.35,-1),amount);
            }
            right=amount*Math.Max(0,beat)*.72;
            left=amount*Math.Max(0,-beat)*.72;
        }
        if(action==Motion.Cry){
            double wipe=.5+.5*Math.Cos(6*t);
            foreach(int side in new[]{-1,1})
                Arm(side,new Vector3D(side*.55,-.36,-2),new Vector3D(-side*(.4+.56*wipe),2,-1.25),amount);
        }
        if(action==Motion.Angry){
            double stomp=Math.Sin(t*8);
            left=amount*.73*Math.Max(0,stomp);
            right=amount*.73*Math.Max(0,-stomp);
            lift=.26*amount*Math.Abs(stomp);
            foreach(int side in new[]{-1,1})
                Arm(side,new Vector3D(side*2,-1.45,-.1),new Vector3D(-side*1.7,-1.18,-.65),amount);
        }
        Leg(-1,sit,right+dragSwing*.65,bend);
        Leg(1,sit,left-dragSwing*.65,bend);
        return lift;
    }
}
