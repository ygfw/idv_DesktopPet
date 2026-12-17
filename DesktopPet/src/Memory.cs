using System;
using System.Collections.Generic;
using System.IO;
using System.Xml.Serialization;
using System.Linq;

public class ResultEntry {
    public DateTime At;
    public string Text,Target;
}

public class FollowUp {
    public string Person,Work;
    public int Minutes;
    public DateTime Started,Next;
    public DateTime? Paused,Finished;
    public bool Notified;
    public List<ResultEntry> Log=new List<ResultEntry>();
    public bool DueAt(DateTime now){return !Finished.HasValue&&!Paused.HasValue&&Next<=now;}
    public void Resume(DateTime now) {
        if(!Paused.HasValue)return;
        var gap=now-Paused.Value;
        Started+=gap;Next+=gap;Paused=null;
    }
    public void Follow(DateTime now) {
        Log.Add(new ResultEntry{At=now,Text="已跟进"});
        Next=now.AddMinutes(Minutes);Notified=false;
    }
}

public class Reminder {
    public List<ResultEntry> Log=new List<ResultEntry>();
    public DateTime? OriginalDue;
    public bool Carry(DateTime today) {
        return !Idea&&!Completed.HasValue&&Due.ToLocalTime().Date<today;
    }
    public bool OnDay(DateTime day,DateTime today) {
        return !Idea&&(day==today&&Carry(today)||Due.ToLocalTime().Date==day&&(!Completed.HasValue||day<today));
    }
    public string Text;
    public DateTime Due;
    public string Step;
    public bool Idea;
    public DateTime? FocusUntil;
    public DateTime? Snooze;
    public DateTime Alert { get { return FocusUntil ?? Snooze ?? Due; } }
    public DateTime? Completed;
}

public class Memory {
    public int Schema=1;
    public DateTime LastDigest;
    public List<FollowUp> Tracking=new List<FollowUp>();
    public bool Wiggle;
    public bool AIThought,AITouch;
    public string AINote;
    public bool Autonomous=true;
    public PetState State=new PetState();
    public int Interactions;
    public string Display;
    public double? OffsetX,OffsetY;
    public bool Chat=true;
    public string ChatText;
    public int MinMinutes=12,MaxMinutes=20,Seconds=8;
    public int Height=264;
    public double? Left, Top;
    public bool OnTop=true;
    public List<Reminder> Tasks=new List<Reminder>();
    [XmlAnyElement] public System.Xml.XmlElement[] Future;
    public Reminder Next(Reminder excluded=null) {
        return Tasks.Where(r=>!r.Completed.HasValue && !r.Idea && r!=excluded && (!r.Carry(DateTime.Today)||r.FocusUntil.HasValue||r.Snooze.HasValue))
            .OrderByDescending(r=>r.FocusUntil.HasValue).ThenBy(r=>r.Alert).FirstOrDefault();
    }
}

class Store {
    readonly string file;
    readonly XmlSerializer xml=new XmlSerializer(typeof(Memory));
    public Store(string directory) {
        Directory.CreateDirectory(directory);
        file=Path.Combine(directory,"memory.xml");
    }
    Memory Read(string path) {
        using(var stream=File.OpenRead(path)) return (Memory)xml.Deserialize(stream);
    }
    public Memory Load() {
        Memory data;
        if(!File.Exists(file) && !File.Exists(file+".bak")) return new Memory();
        try { data=Read(file); }
        catch(Exception ex) {
            if(!(ex is InvalidOperationException || ex is FileNotFoundException)) throw;
            data=Read(file+".bak");
            if(File.Exists(file)) File.Move(file,file+"."+DateTime.UtcNow.Ticks+".damaged");
        }
        if(data.Schema>2) throw new InvalidDataException("请安装较新的版本，以读取已有记忆。");
        if(data.Schema<2&&!File.Exists(file+".pre18"))
            File.Copy(File.Exists(file)?file:file+".bak",file+".pre18");
        return data;
    }
    public void Save(Memory data) {
        data.Schema=2;
        var temp=file+".tmp";
        using(var stream=File.Create(temp)) {
            xml.Serialize(stream,data);
            stream.Flush(true);
        }
        if(File.Exists(file)) File.Replace(temp,file,file+".bak");
        else File.Move(temp,file);
    }
}

