using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using Microsoft.Win32;
namespace TrueDiscord {
  static class Ice {
    const string Xaml = @"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
<Style TargetType='Button'><Setter Property='Foreground' Value='{DynamicResource Ink}'/><Setter Property='Margin' Value='3'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
 <Border x:Name='b' CornerRadius='10' Padding='14,7' Background='{DynamicResource Card}' BorderBrush='{DynamicResource Line}' BorderThickness='1'><ContentPresenter HorizontalAlignment='Center'/></Border>
 <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger>
 <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderThickness' Value='2'/><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='CheckBox'><Setter Property='Foreground' Value='{DynamicResource Ink}'/><Setter Property='Margin' Value='3'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
 <Border x:Name='b' CornerRadius='10' Padding='12,8' Background='{DynamicResource Card}' BorderThickness='1' BorderBrush='{DynamicResource Line}'><DockPanel>
 <Border x:Name='p' DockPanel.Dock='Right' Width='40' Height='22' Margin='12,0,0,0' CornerRadius='11' Background='#8899AA'><Ellipse x:Name='k' Width='16' Height='16' Margin='3' Fill='White' HorizontalAlignment='Left'/></Border>
 <ContentPresenter VerticalAlignment='Center'/></DockPanel></Border>
 <ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='p' Property='Background' Value='{DynamicResource Accent}'/><Setter TargetName='k' Property='HorizontalAlignment' Value='Right'/></Trigger>
 <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>
<Style TargetType='TextBox'><Setter Property='Foreground' Value='{DynamicResource Ink}'/><Setter Property='Background' Value='{DynamicResource Card}'/><Setter Property='Padding' Value='8'/></Style>
</ResourceDictionary>";
    static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    public static void Apply(Settings s) {
      var app = Application.Current;
      if (app.Resources.MergedDictionaries.Count == 0) app.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Xaml));
      bool dark = s.Theme == 1;
      if (s.Theme == 2) using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) dark = (k?.GetValue("AppsUseLightTheme") as int?) == 0;
      app.Resources["Bg"] = new LinearGradientBrush(C(dark ? "#0B2A52" : "#F4FAFF"), C(dark ? "#071A36" : "#CFE6F8"), 60);
      app.Resources["Card"] = new SolidColorBrush(C(dark ? "#163B68" : "#E8FFFFFF"));
      app.Resources["Line"] = new SolidColorBrush(C(dark ? "#2C5A8F" : "#A9CDE8"));
      app.Resources["Ink"] = new SolidColorBrush(C(dark ? "#EAF6FF" : "#0C2547"));
      app.Resources["Accent"] = new SolidColorBrush(C(new[] { "#1E88D2", "#0F9C94", "#6C6FE0" }[s.Accent]));
    }
  }
}
