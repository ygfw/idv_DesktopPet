using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

partial class Pet {
    const string PopupXml=@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
        xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='";
    const string MenuSurface=@"<Border Background='White' BorderBrush='#DDD9EB' BorderThickness='1'
        CornerRadius='12' Padding='6'><ScrollViewer VerticalScrollBarVisibility='Auto'
        HorizontalScrollBarVisibility='Disabled'><ItemsPresenter/></ScrollViewer></Border>";
    static readonly ControlTemplate MenuFrame=(ControlTemplate)XamlReader.Parse(
        PopupXml+"ContextMenu'>"+MenuSurface+"</ControlTemplate>");
    static readonly ControlTemplate Divider=(ControlTemplate)XamlReader.Parse(
        PopupXml+"Separator'><Border Height='1' Background='#EAE8F2' Margin='10,5'/></ControlTemplate>");
    static readonly ControlTemplate Entry=(ControlTemplate)XamlReader.Parse(PopupXml+@"MenuItem'>
        <Border x:Name='row' CornerRadius='7' Background='Transparent' Padding='10,7'>
          <DockPanel>
            <TextBlock x:Name='icon' Width='29' FontFamily='Segoe MDL2 Assets' Foreground='#6852B8'
              VerticalAlignment='Center' Text='{TemplateBinding Icon}'/>
            <TextBlock DockPanel.Dock='Right' x:Name='arrow' Text='&#xE76C;' FontFamily='Segoe MDL2 Assets'
              FontSize='11' VerticalAlignment='Center' Visibility='Collapsed'/>
            <TextBlock DockPanel.Dock='Right' Foreground='#756E89' FontSize='12' VerticalAlignment='Center'
              Text='{TemplateBinding Tag}'/>
            <Popup x:Name='PART_Popup' Placement='Right' AllowsTransparency='True' Focusable='False'
              IsOpen='{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}'
              MinWidth='158' MaxHeight='{x:Static SystemParameters.MaximizedPrimaryScreenHeight}'>"+MenuSurface+@"</Popup>
            <ContentPresenter ContentSource='Header' VerticalAlignment='Center' Margin='0,0,12,0'/>
          </DockPanel>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property='HasItems' Value='True'><Setter TargetName='arrow' Property='Visibility' Value='Visible'/></Trigger>
          <Trigger Property='IsChecked' Value='True'><Setter TargetName='icon' Property='Text' Value='&#xE73E;'/></Trigger>
          <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='row' Property='Background' Value='#EEEAFE'/></Trigger>
          <Trigger Property='IsSubmenuOpen' Value='True'><Setter TargetName='row' Property='Background' Value='#EEEAFE'/></Trigger>
        </ControlTemplate.Triggers>
        </ControlTemplate>");
    static void StylePopup(ItemsControl parent) {
        var root=parent as ContextMenu;
        if(root!=null) {
            root.Template=MenuFrame;
            root.MinWidth=234;
            root.MaxHeight=SystemParameters.WorkArea.Height-20;
        }
        foreach(var entry in parent.Items) {
            var option=entry as MenuItem;
            if(option!=null) {
                option.Template=Entry;
                option.Foreground=Ink;
                option.FontSize=14;
                StylePopup(option);
            } else if(entry is Separator)((Separator)entry).Template=Divider;
        }
    }
}
