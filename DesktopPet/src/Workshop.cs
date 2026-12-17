using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;

partial class Pet {
    static readonly Brush Navy=new SolidColorBrush(Color.FromRgb(44,40,72));
    static readonly Brush Brass=new SolidColorBrush(Color.FromRgb(246,202,119));
    static readonly Brush LineBrush=new SolidColorBrush(Color.FromRgb(219,217,231));
    static readonly ControlTemplate SoftButton=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
 <Border x:Name='box' Background='{TemplateBinding Background}' CornerRadius='8'
 BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'
 Padding='{TemplateBinding Padding}'>
 <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='True'/>
 </Border>
 <ControlTemplate.Triggers>
 <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='#9684E6'/></Trigger>
 <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='#9684E6'/></Trigger>
 <Trigger Property='IsPressed' Value='True'><Setter TargetName='box' Property='Opacity' Value='0.72'/></Trigger>
 <Trigger Property='IsEnabled' Value='False'><Setter TargetName='box' Property='Opacity' Value='0.52'/></Trigger>
 </ControlTemplate.Triggers>
</ControlTemplate>");
    static readonly ControlTemplate SwitchTemplate=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='CheckBox'>
 <DockPanel>
 <Border x:Name='track' VerticalAlignment='Center' Width='34' Height='19' Margin='0,0,9,0' CornerRadius='10' Background='#9693A8'>
 <Ellipse x:Name='thumb' Fill='White' Width='13' Height='13' Margin='3' HorizontalAlignment='Left'/>
 </Border>
 <TextBlock Text='{TemplateBinding Content}' Foreground='#2A273E' TextWrapping='Wrap' VerticalAlignment='Center'/>
 </DockPanel>
 <ControlTemplate.Triggers>
 <Trigger Property='IsChecked' Value='True'><Setter TargetName='track' Property='Background' Value='#6550B7'/><Setter TargetName='thumb' Property='HorizontalAlignment' Value='Right'/></Trigger>
 <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='track' Property='Opacity' Value='0.8'/></Trigger>
 <Trigger Property='IsEnabled' Value='False'><Setter TargetName='track' Property='Opacity' Value='0.5'/></Trigger>
 </ControlTemplate.Triggers>
</ControlTemplate>");
    static readonly ControlTemplate FieldTemplate=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Control'>
 <Border x:Name='frame' CornerRadius='8' Background='{TemplateBinding Background}' BorderThickness='{TemplateBinding BorderThickness}' BorderBrush='{TemplateBinding BorderBrush}'>
 <ScrollViewer x:Name='PART_ContentHost' Focusable='False'/>
 </Border>
 <ControlTemplate.Triggers>
 <Trigger Property='IsKeyboardFocusWithin' Value='True'><Setter TargetName='frame' Property='BorderBrush' Value='#7961CD'/></Trigger>
 <Trigger Property='IsEnabled' Value='False'><Setter TargetName='frame' Property='Opacity' Value='0.6'/></Trigger>
 </ControlTemplate.Triggers>
</ControlTemplate>");
    static Button Glyph(string glyph,string help,Action run) {
        var b=ButtonFor(glyph,run,false);
        b.FontFamily=new FontFamily("Segoe MDL2 Assets");b.FontSize=14;
        b.Foreground=Brushes.White;b.Background=Brushes.Transparent;b.BorderBrush=Brushes.Transparent;
        b.ToolTip=help;b.Padding=new Thickness(7);b.Margin=new Thickness(1);b.VerticalAlignment=VerticalAlignment.Center;
        System.Windows.Automation.AutomationProperties.SetName(b,help);
        return b;
    }
    static Border WorkshopTitle(string title,string subtitle,Window win=null,UIElement body=null) {
        var dock=new DockPanel();
        var mark=new System.Windows.Shapes.Path {
            Fill=Brass,Data=Geometry.Parse("M 18,0 L 2,20 13,20 8,35 28,12 17,12 22,0 Z M 31,0 L 32,4 36,5 32,6 31,10 30,6 26,5 30,4 Z"),
            Margin=new Thickness(0,0,12,0),VerticalAlignment=VerticalAlignment.Center};
        DockChild(dock,mark,Dock.Left);
        if(win!=null) {
            DockChild(dock,Glyph("\uE8BB","关闭",win.Close),Dock.Right);
            if(title=="工作跟踪") {
                Button fold=null,pin=null;
                fold=Glyph("\uE70E","折叠或展开",()=>{
                    bool open=body.Visibility==Visibility.Visible;
                    body.Visibility=open?Visibility.Collapsed:Visibility.Visible;
                    fold.Content=open?"\uE70D":"\uE70E";
                });
                pin=Glyph("\uE718","切换置顶",()=>{win.Topmost=!win.Topmost;pin.Foreground=win.Topmost?Brass:Brushes.White;});
                pin.Foreground=Brass;
                DockChild(dock,fold,Dock.Right);DockChild(dock,pin,Dock.Right);
            }
        }
        var stack=new StackPanel();
        var head=Label(title,19);head.Foreground=Brushes.White;head.FontWeight=FontWeights.Bold;head.Margin=new Thickness(0);
        var sub=Label(subtitle,12);sub.Foreground=new SolidColorBrush(Color.FromRgb(222,217,248));sub.Margin=new Thickness(0,4,0,0);
        if(title=="工作跟踪"&&win!=null)sub.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding("Title"){Source=win});
        stack.Children.Add(head);if(subtitle!=""||title=="工作跟踪")stack.Children.Add(sub);dock.Children.Add(stack);
        var top=new Border{Child=dock,Background=new LinearGradientBrush(Color.FromRgb(43,39,69),Color.FromRgb(82,68,136),12),
            CornerRadius=new CornerRadius(win==null?0:14,win==null?0:14,0,0),Padding=new Thickness(19,14,12,14)};
        if(win!=null)top.MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed)win.DragMove();};
        return top;
    }
    static void Frame(Window win,StackPanel panel,string title,string sub) {
        win.WindowStyle=WindowStyle.None;win.AllowsTransparency=true;win.Background=Brushes.Transparent;
        var layout=new DockPanel();
        var scroll=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(20,14,20,18)};
        var header=WorkshopTitle(title,sub,win,scroll);
        DockChild(layout,header,Dock.Top);
        layout.Children.Add(scroll);
        var surface=new Border{Child=layout,Background=Paper,CornerRadius=new CornerRadius(14),Margin=new Thickness(9),
            Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=14,ShadowDepth=2,Opacity=.22}};
        win.Content=new Grid{Children={surface}};
    }
    static void ShowMessage(StackPanel stream,string body,bool mine) {
        var text=Input(0);text.Text=body;text.IsReadOnly=true;text.IsReadOnlyCaretVisible=false;
        text.Background=Brushes.Transparent;text.BorderThickness=new Thickness(0);
        text.TextWrapping=TextWrapping.Wrap;text.Padding=text.Margin=new Thickness(0);
        text.Foreground=mine?Brushes.White:Ink;
        stream.Children.Add(new Border{Child=text,Background=mine?Teal:Brushes.White,
            HorizontalAlignment=mine?HorizontalAlignment.Right:HorizontalAlignment.Left,
            MaxWidth=345,Padding=new Thickness(13,10,13,10),Margin=new Thickness(0,5,0,5),
            CornerRadius=mine?new CornerRadius(12,12,2,12):new CornerRadius(12,12,12,2)});
    }
}
