using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Automation;

namespace Almox
{
    internal static class V
    {
        internal const string Ink="#18342D", Muted="#596E65", Line="#DCE4DD", Accent="#167357", Pale="#E5F2EA", Page="#F3F5F1", Dark="#173E35";
        private static readonly Dictionary<string,Brush> brushes = new Dictionary<string,Brush>();
        internal static Brush B(string color)
        {
            Brush value;
            if (!brushes.TryGetValue(color,out value))
            {
                value=(Brush)new BrushConverter().ConvertFromString(color);
                value.Freeze(); brushes.Add(color,value);
            }
            return value;
        }
        internal static TextBlock T(string content,double size,string color=Ink,bool bold=false)
        {
            return new TextBlock { Text=content, FontSize=size, Foreground=B(color), FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
                VerticalAlignment=VerticalAlignment.Center, TextTrimming=TextTrimming.CharacterEllipsis };
        }
        internal static StackPanel Stack(bool horizontal=false)
        { return new StackPanel { Orientation=horizontal?Orientation.Horizontal:Orientation.Vertical }; }
        internal static Border Box(UIElement child,string color,string border="Transparent",double radius=10,double pad=0)
        { return new Border { Child=child, Background=B(color), BorderBrush=B(border), BorderThickness=new Thickness(border=="Transparent"?0:1), CornerRadius=new CornerRadius(radius), Padding=new Thickness(pad) }; }
        internal static Grid Cols(params string[] widths)
        {
            var g=new Grid(); var converter=new GridLengthConverter();
            foreach(var s in widths) g.ColumnDefinitions.Add(new ColumnDefinition{Width=(GridLength)converter.ConvertFromInvariantString(s)});
            return g;
        }
        internal static void Add(Grid g, UIElement child,int col)
        { Grid.SetColumn(child,col); g.Children.Add(child); }
        internal static void Gap(StackPanel p,double size)
        { p.Children.Add(new Border{Height=size, Width=size}); }
        internal static readonly Dictionary<string,string> Shapes=new Dictionary<string,string>{
            {"cube","M12,2 L21,7 21,17 12,22 3,17 3,7Z M3,7 L12,12 21,7 M12,12 V22 M7.5,4.5 L16.5,9.5"},
            {"grid","M3,3 H10 V10 H3Z M14,3 H21 V10 H14Z M3,14 H10 V21 H3Z M14,14 H21 V21 H14Z"},
            {"swap","M3,7 H19 M15,3 L19,7 15,11 M21,17 H5 M9,13 L5,17 9,21"},
            {"plus","M12,5 V19 M5,12 H19"}, {"down","M12,3 V18 M6,12 L12,18 18,12"}, {"up","M12,21 V6 M6,12 L12,6 18,12"},
            {"search","M16,16 L21,21 M18,10.5 A7.5,7.5 0 1 1 3,10.5 A7.5,7.5 0 1 1 18,10.5"},
            {"clock","M21,12 A9,9 0 1 1 3,12 A9,9 0 1 1 21,12 M12,6 V12 L16,14"},
            {"chev","M9,5 L16,12 9,19"}, {"menu","M4,6 H20 M4,12 H20 M4,18 H20"},
            {"edit","M4,16 L15,5 19,9 8,20 3,21Z M13,7 L17,11"}, {"list","M4,5 H20 M4,12 H20 M4,19 H20"},
            {"trash","M3,6 H21 M9,6 V3 H15 V6 M6,6 L7,21 H17 L18,6 M10,10 V17 M14,10 V17"},
            {"mouse","M6,10 A6,6 0 0 1 18,10 V15 A6,6 0 0 1 6,15Z M12,4 V11"},
            {"keyboard","M2,6 H22 V18 H2Z M5,10 H7 M9,10 H11 M13,10 H15 M17,10 H19 M7,14 H17"},
            {"cable","M3,3 L7,7 M6,2 L10,6 M4,9 L9,4 12,7 7,12Z M10,10 L14,14 Q17,17 19,14 Q21,11 23,14"},
            {"monitor","M2,3 H22 V16 H2Z M12,16 V20 M7,21 H17"},
            {"headset","M3,14 V11 A9,9 0 0 1 21,11 V16 M3,12 H7 V20 H3Z M17,12 H21 V20 H17Z"},
            {"usb","M8,4 H16 V9 H8Z M6,9 H18 V17 H6Z M12,17 V22"},
            {"laptop","M4,4 H20 V16 H4Z M4,16 L2,20 H22 L20,16"},
            {"storage","M3,5 H21 V18 H3Z M8,21 H16 M12,18 V21"},
            {"arrow","M4,12 H19 M13,6 L19,12 13,18"}
        };
        internal static FrameworkElement Icon(string name,double size,string color)
        {
            var canvas=new Canvas{Width=24,Height=24};
            var path=new Path { Data=Geometry.Parse(Shapes[name]), Stroke=B(color),StrokeThickness=1.65,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round };
            canvas.Children.Add(path);
            return new Viewbox{Child=canvas,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center};
        }
        internal static Button Button(string label,string icon,Action action,bool primary=false)
        {
            var panel=Stack(true); string ink=primary?"White":Ink;
            if(icon!=null) panel.Children.Add(Icon(icon,15,ink));
            if(icon!=null && label.Length>0) Gap(panel,7);
            if(label.Length>0) panel.Children.Add(T(label,12,ink,true));
            var b=new Button{Content=panel,Background=B(primary?Accent:"White"),BorderBrush=B(primary?Accent:Line)};
            AutomationProperties.SetName(b,label); b.Click+=delegate{action();}; return b;
        }
        internal static Border Dot(string color,int size=7)
        { return new Border{Width=size,Height=size,CornerRadius=new CornerRadius(size),Background=B(color),VerticalAlignment=VerticalAlignment.Center}; }
        internal static string Glyph(Item i)
        {
            string s=i.Name.ToLowerInvariant();
            if(s.Contains("mouse"))return "mouse"; if(s.Contains("teclado"))return "keyboard";
            if(s.Contains("cabo"))return "cable"; if(s.Contains("monitor"))return "monitor";
            if(s.Contains("headset")||s.Contains("fone"))return "headset"; if(s.Contains("adaptador"))return "usb";
            if(s.Contains("notebook"))return "laptop"; return "cube";
        }
        internal static Border Badge(string status)
        {
            bool ok=status=="Em dia", low=status=="Estoque baixo";
            string ink=ok?"#27664C":low?"#875D1A":"#A1463E";
            var p=Stack(true);p.Children.Add(Dot(ink,5));Gap(p,5);p.Children.Add(T(status,10.5,ink,true));
            var b=Box(p,ok?"#E8F3E9":low?"#FCF1D9":"#FBE8E3","Transparent",10);
            b.Padding=new Thickness(7,3,7,3);b.HorizontalAlignment=HorizontalAlignment.Left;b.VerticalAlignment=VerticalAlignment.Center;return b;
        }
        internal static TextBox Field(string name,string value="")
        { var f=new TextBox{Text=value,FontSize=13,Height=34};AutomationProperties.SetName(f,name);return f; }
        internal static int Number(TextBox field,string label)
        { int n;if(!Int32.TryParse(field.Text.Trim(),System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out n))throw new ArgumentException(label+" deve ser um número inteiro entre 0 e "+Int32.MaxValue.ToString("N0")+".");return n; }
    }
}
