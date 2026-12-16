using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;

partial class Pet {
    static readonly Brush Navy=new SolidColorBrush(Color.FromRgb(26,51,62));
    static readonly Brush Brass=new SolidColorBrush(Color.FromRgb(246,202,119));
    static readonly Brush LineBrush=new SolidColorBrush(Color.FromRgb(204,216,216));
    static readonly ControlTemplate SoftButton=(ControlTemplate)XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
 xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
 <Border x:Name='box' Background='{TemplateBinding Background}' CornerRadius='6'
 BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}'
 Padding='{TemplateBinding Padding}'>
 <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' RecognizesAccessKey='True'/>
 </Border>
 <ControlTemplate.Triggers>
 <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='#C18A39'/></Trigger>
 <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='box' Property='BorderBrush' Value='#C18A39'/></Trigger>
 <Trigger Property='IsPressed' Value='True'><Setter TargetName='box' Property='Opacity' Value='0.72'/></Trigger>
 <Trigger Property='IsEnabled' Value='False'><Setter TargetName='box' Property='Opacity' Value='0.52'/></Trigger>
 </ControlTemplate.Triggers>
</ControlTemplate>");
    static Border WorkshopTitle(string title,string subtitle) {
        var dock=new DockPanel();
        var mark=new System.Windows.Shapes.Path {
            Stroke=Brass,StrokeThickness=1.8,StrokeLineJoin=PenLineJoin.Round,
            Data=Geometry.Parse("M 2,23 L 11,23 17,10 22,33 29,2 34,23 44,23 M 37,9 L 41,5 M 39,15 L 46,13 M 9,31 L 5,36"),
            Margin=new Thickness(0,0,16,0),VerticalAlignment=VerticalAlignment.Center};
        DockChild(dock,mark,Dock.Left);
        var stack=new StackPanel();
        var head=Label(title,20);head.Foreground=Brushes.White;head.FontWeight=FontWeights.Bold;head.Margin=new Thickness(0);
        var sub=Label(subtitle,13);sub.Foreground=new SolidColorBrush(Color.FromRgb(196,220,221));sub.Margin=new Thickness(0,4,0,0);
        stack.Children.Add(head);stack.Children.Add(sub);dock.Children.Add(stack);
        return new Border{Child=dock,Background=Navy,Padding=new Thickness(20,15,20,15),Margin=new Thickness(-20,-20,-20,14)};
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
