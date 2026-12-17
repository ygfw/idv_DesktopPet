using System;
using System.IO;

class WorkspaceTests {
    static void Assert(bool condition,string reason) {if(!condition)throw new Exception(reason);}
    static void Main() {
        var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")));
        var path=Path.Combine(dir.FullName,"memory.xml");
        var store=new Store(dir.FullName);
        var today=DateTime.Today;
        var yesterday=today.AddDays(-1);
        var old="<Memory><Schema>1</Schema><Tasks><Reminder><Text>Demo</Text><Due>"+yesterday.ToUniversalTime().ToString("o")+"</Due></Reminder></Tasks></Memory>";
        File.WriteAllText(path,old);
        var data=store.Load();
        var r=data.Tasks[0];
        Assert(r.OnDay(today,today)&&r.OnDay(yesterday,today)&&!r.OnDay(today.AddDays(1),today),"date");
        Assert(data.Next()==null,"no stale alerts");
        r.Idea=true;Assert(!r.Carry(today),"idea");r.Idea=false;
        var now=DateTime.UtcNow;
        r.Snooze=now.AddMinutes(10);
        Assert(data.Next()==r&&r.Alert>now&&r.Carry(today),"snooze");
        r.Completed=now;
        Assert(!r.OnDay(today,today)&&r.OnDay(yesterday,today),"complete");
        r.Completed=null;
        Assert(r.Carry(today),"undo");
        r.Log.Add(new ResultEntry{At=now,Text="A & B",Target="https://example.org"});
        var x=new FollowUp{Started=now,Minutes=60,Next=now.AddHours(1),Paused=now.AddMinutes(20)};
        data.Tracking.Add(x);
        Assert(!x.DueAt(now.AddHours(3)),"pause");
        x.Resume(now.AddMinutes(50));
        Assert(!x.DueAt(now.AddMinutes(89))&&x.DueAt(now.AddMinutes(90)),"resume");
        x.Follow(now.AddMinutes(90));
        Assert(!x.DueAt(now.AddMinutes(149))&&x.DueAt(now.AddMinutes(150)),"reset");
        store.Save(data);
        data=store.Load();
        Assert(File.ReadAllText(path+".pre18")==old&&data.Schema==2&&data.Tasks[0].Log[0].Text=="A & B"&&data.Tracking[0].Log.Count==1,"upgrade");
        data.Tasks.Clear();store.Save(data);
        Assert(store.Load().Tasks.Count==0,"delete");
        foreach(string ext in new[]{"",".pre18",".bak"})File.Delete(path+ext);
        dir.Delete();
        Console.WriteLine("Workspace PASS");
    }
}
