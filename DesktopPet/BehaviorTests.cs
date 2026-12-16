using System;
using System.IO;
using System.Xml.Serialization;

class BehaviorTests {
    static void Check(bool ok,string message) {
        if(!ok)throw new Exception(message);
    }
    static void Main() {
        var xml=new XmlSerializer(typeof(Memory));
        var m=(Memory)xml.Deserialize(new StringReader(
            "<Memory><Wiggle>true</Wiggle><Tasks><Reminder><Text>demo</Text></Reminder></Tasks></Memory>"));
        Check(m.Autonomous&&m.State.Energy==80&&m.Wiggle,"legacy defaults");
        m.State.Interact(true);
        m.Autonomous=false;
        var writer=new StringWriter();
        xml.Serialize(writer,m);
        m=(Memory)xml.Deserialize(new StringReader(writer.ToString()));
        Check(!m.Autonomous&&m.State.Mood==73&&m.Tasks[0].Text=="demo","round trip");

        var state=new PetState();
        var brain=new BehaviorBrain(state,new Random(17));
        for(int t=0;t<600;t++)
            Check(brain.Tick(t,t<300,t>=300,false)==Activity.Idle,"blocked or nearby");
        brain.Complete(Activity.Research,600);
        Check(brain.Tick(602,false,false,false)==Activity.Cheer,"research sequence");
        brain=new BehaviorBrain(new PetState(),new Random(7));
        brain.Complete(Activity.Research,0);
        brain.Pause(1);
        Check(brain.Tick(2,false,false,false)==Activity.Idle,"cancel follow-up");

        var counts=new int[10];
        var last=new int[10];
        state=new PetState();
        brain=new BehaviorBrain(state,new Random(123));
        for(int t=0;t<86400;t++) {
            bool night=t<7*3600||t>=23*3600;
            var a=brain.Tick(t,false,false,night);
            if(a==Activity.Idle)continue;
            int i=(int)a;
            Check(last[i]==0||t-last[i]>=150,"cooldown "+a);
            Check(!night||i<(int)Activity.Dance,"quiet hours");
            counts[i]++;
            last[i]=t;
            brain.Complete(a,t);
            foreach(double v in new[]{state.Energy,state.Mood,state.Inspiration,state.Curiosity,state.Boredom,state.Attention})
                Check(v>=0&&v<=100,"state bounds");
        }
        for(int i=1;i<counts.Length;i++){
            Console.WriteLine("{0}: {1}",(Activity)i,counts[i]);
            Check(counts[i]>0,"unreachable activity");
        }
        Console.WriteLine("PASS");
    }
}
