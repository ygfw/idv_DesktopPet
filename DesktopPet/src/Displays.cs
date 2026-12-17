using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Screen=System.Windows.Forms.Screen;

partial class Pet {
    // Both WinForms screen coordinates and cursor coordinates use device pixels.
    static double Units {
        get { return SystemParameters.PrimaryScreenWidth/Screen.PrimaryScreen.Bounds.Width; }
    }
    static Rect Area(Screen screen) {
        var bounds=screen.WorkingArea;
        double scale=Units;
        return new Rect(bounds.X*scale,bounds.Y*scale,bounds.Width*scale,bounds.Height*scale);
    }
    static Screen At(double x,double y) {
        double scale=Units;
        return Screen.FromPoint(new System.Drawing.Point((int)Math.Floor(x/scale),(int)Math.Floor(y/scale)));
    }
    Screen CurrentScreen() { return At(Left+Width/2,Top+Height/2); }
    void RestorePosition() {
        var screen=Screen.AllScreens.FirstOrDefault(s=>s.DeviceName==memory.Display);
        if(screen!=null && memory.OffsetX.HasValue && memory.OffsetY.HasValue) {
            var area=Area(screen);
            Land(screen,area.Left+memory.OffsetX.Value,area.Top+memory.OffsetY.Value);
        } else if(String.IsNullOrEmpty(memory.Display)&&memory.Left.HasValue&&memory.Top.HasValue) {
            Move(memory.Left.Value,memory.Top.Value);
        } else SendTo(Screen.PrimaryScreen,false);
    }
    void DisplayChanged(object sender,EventArgs args) {
        Dispatcher.BeginInvoke(new Action(()=>{
            if(IsLoaded&&!held)RestorePosition();
        }));
    }
    void SendTo(Screen screen,bool save) {
        var area=Area(screen);
        Land(screen,area.Right-Width-25,area.Bottom-Height);
        if(save) RememberPosition();
    }
    void AddDisplays() {
        var menuItem=new MenuItem {Header="移动到显示器",Icon="\uE7F4"};
        var screens=Screen.AllScreens.OrderByDescending(s=>s.Primary).ThenBy(s=>s.Bounds.Left).ToArray();
        for(int i=0;i<screens.Length;i++) {
            var screen=screens[i];
            var entry=new MenuItem {Header=(screen.Primary?"主屏":"副屏 "+i)+"    "+screen.Bounds.Width+" × "+screen.Bounds.Height,
                IsChecked=screen.DeviceName==CurrentScreen().DeviceName};
            entry.Click+=(s,e)=>SendTo(screen,true);
            menuItem.Items.Add(entry);
        }
        menu.Items.Add(menuItem);
    }
    void DragTo(Point pointer,bool release) {
        var delta=pointer-down;
        double x=origin.X+delta.X,y=origin.Y+delta.Y;
        if(release) {
            Land(At(pointer.X,pointer.Y),x,y);
            RememberPosition();
        } else {
            Left=x;Top=y;
            PositionNotice();PlaceChat();
        }
    }
    void Move(double x,double y) {
        Land(At(x+Width/2,y+Height/2),x,y);
    }
    void Land(Screen screen,double x,double y) {
        var area=Area(screen);
        Left=Math.Max(area.Left,Math.Min(x,area.Right-Width));
        Top=Math.Max(area.Top,Math.Min(y,area.Bottom-Height));
        PositionNotice();PlaceChat();
    }
    void PlaceBubble(Window bubble,bool above) {
        if(bubble==null)return;
        var area=Area(CurrentScreen());
        double x=Left-bubble.Width,y=Top+20;
        if(above&&Top-bubble.ActualHeight>=area.Top) {
            x=Left+(Width-bubble.Width)/2;
            y=Top-bubble.ActualHeight;
        } else if(x<area.Left)x=Left+Width;
        bubble.Left=Math.Max(area.Left,Math.Min(x,area.Right-bubble.Width));
        bubble.Top=Math.Max(area.Top,Math.Min(y,area.Bottom-bubble.ActualHeight));
    }
}
