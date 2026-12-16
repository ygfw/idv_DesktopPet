using System;
using System.Threading;
using System.Threading.Tasks;

public sealed class PetState {
    public double Energy=80, Mood=65, Curiosity=60, Boredom=10, Inspiration=30, Attention=50;
    static double Limit(double value) {
        return Double.IsNaN(value)?50:Math.Max(0,Math.Min(100,value));
    }
    public void Advance(double minutes,bool rest,bool nearby) {
        Energy=Limit(Energy+minutes*(rest?2:-0.5));
        Mood=Limit(65+(Mood-65)*Math.Exp(-minutes/15));
        Curiosity=Limit(Curiosity+minutes*(nearby?-8:2));
        Boredom=Limit(Boredom+minutes*(rest||nearby?-3:2));
        Inspiration=Limit(Inspiration+minutes*(rest?0:1));
        Attention=Limit(Attention+minutes*(nearby?30:-2));
    }
    public void Interact(bool completed) {
        Mood=Limit(Mood+(completed?8:5));
        Attention=Limit(Attention+15);
        Boredom=Limit(Boredom-15);
    }
}

enum Activity { Idle, Rest, Stretch, Tilt, Think, Research, Dance, Bounce, Sway, Cheer }

// A future network provider receives a snapshot only. Never wait on it in the render loop.
interface IBehaviorProvider {
    Task<Activity> SuggestAsync(PetState snapshot,CancellationToken cancellation);
}

sealed class BehaviorBrain {
    readonly PetState state;
    readonly Random random;
    readonly double[] cooldown=new double[10];
    readonly double[] weights=new double[10];
    double lastUpdate,next=22,restUntil,celebrateAt;
    Activity previous;
    public BehaviorBrain(PetState state,Random random) {
        this.state=state;
        this.random=random;
        state.Advance(0,false,false);
    }
    public void Pause(double now) {
        next=Math.Max(next,now+8);
        restUntil=celebrateAt=0;
    }
    public Activity Tick(double now,bool blocked,bool nearby,bool night) {
        double minutes=Math.Max(0,Math.Min(5,now-lastUpdate))/60;
        lastUpdate=now;
        state.Advance(minutes,now<restUntil||blocked,nearby);
        if(blocked||nearby) {
            Pause(now);
            return Activity.Idle;
        }
        if(celebrateAt>0&&now>=celebrateAt) {
            bool timely=now-celebrateAt<3;
            celebrateAt=0;
            if(timely&&!night&&state.Energy>=30&&now>=cooldown[(int)Activity.Cheer]) {
                previous=Activity.Cheer;
                cooldown[(int)previous]=now+150;
                return previous;
            }
        }
        if(now<next)return Activity.Idle;
        var s=state;
        weights[(int)Activity.Idle]=24;
        weights[(int)Activity.Rest]=Math.Max(0,60-s.Energy)+(night?25:0);
        weights[(int)Activity.Stretch]=20;
        weights[(int)Activity.Tilt]=s.Curiosity*.25+s.Attention*.12;
        weights[(int)Activity.Think]=10+s.Curiosity*.3;
        weights[(int)Activity.Research]=s.Inspiration>=60?s.Inspiration*.85:0;
        double lively=s.Energy<30||night?0:(s.Mood+s.Boredom)*s.Energy/100;
        weights[(int)Activity.Dance]=lively*.2;
        weights[(int)Activity.Bounce]=lively*.15;
        weights[(int)Activity.Sway]=lively*.25;
        weights[(int)Activity.Cheer]=s.Mood>75?lively*.12:0;
        double total=0;
        for(int i=0;i<weights.Length;i++) {
            if(now<cooldown[i]||(i!=0&&i==(int)previous))weights[i]=0;
            total+=weights[i];
        }
        double roll=random.NextDouble()*total;
        Activity chosen=Activity.Idle;
        for(int i=0;i<weights.Length;i++) {
            roll-=weights[i];
            if(roll<0){chosen=(Activity)i;break;}
        }
        next=now+random.Next(45,111);
        if(chosen==Activity.Idle)return chosen;
        previous=chosen;
        cooldown[(int)chosen]=now+150;
        if(chosen==Activity.Rest)restUntil=next=now+180;
        return chosen;
    }
    public void Complete(Activity a,double now) {
        if(a==Activity.Idle||a==Activity.Rest)return;
        state.Boredom-=10;
        if(a==Activity.Think)state.Inspiration+=15;
        if(a==Activity.Tilt)state.Curiosity-=10;
        if(a==Activity.Research){state.Inspiration-=40;state.Mood+=8;celebrateAt=now+1.5;}
        state.Advance(0,false,false);
    }
}
