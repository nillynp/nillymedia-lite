using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Interop;
using Forms=System.Windows.Forms;

namespace NillyMediaLite {
    internal sealed partial class MainWindow {
        private bool _dark=true;
        private Button _hero,_account,_themeButton,_openHero;
        private Border _videoHost;
        private const string Person="M8,8 A3.5,3.5 0 1 1 8.01,8 M1,17 C1,9 15,9 15,17";
        private const string Sun="M8,12 A4,4 0 1 1 8.01,12 M8,0 V2 M8,14 V16 M0,8 H2 M14,8 H16 M2,2 L3.5,3.5 M12.5,12.5 L14,14 M2,14 L3.5,12.5 M12.5,3.5 L14,2";
        private const string Moon="M7,1 A7,7 0 1 0 15,10 A7,7 0 0 1 7,1Z";
        private void SetPalette(bool dark){
            _dark=dark;
            var brushes=new[]{BgWindow,BgBar,BgCard,BgBtn,FgText,FgMuted,BorderSub,AccentGreen,AccentDanger,AccentDangerBg,AccentDangerBd};
            var colors=dark? new[]{"141519","1E2027","1E2027","252831","F2F4F7","A6B1C4","373C48","B2DB65","FF7888","372029","833B51"}:
                new[]{"F7F9FC","FFFFFF","FFFFFF","F0F3F8","1C2028","53617A","D9DFE9","34781E","B92D4A","FFF1F2","F5ADBC"};
            for(int i=0;i<brushes.Length;i++)brushes[i].Color=(Color)ColorConverter.ConvertFromString("#"+colors[i]);
            foreach(var list in new[]{_lstPlaylist,_lstRecordings}){
                list.Resources[SystemColors.HighlightBrushKey]=AccentAmber;
                list.Resources[SystemColors.HighlightTextBrushKey]=BgDarkInk;
                list.Resources[SystemColors.InactiveSelectionHighlightBrushKey]=BgBtn.Clone();
                list.Resources[SystemColors.InactiveSelectionHighlightTextBrushKey]=FgText.Clone();
            }
            _themeButton.Content=MakeIcon(dark?Sun:Moon,FgText,false);
            SetHint(_themeButton,dark?"Φωτεινό θέμα":"Σκούρο θέμα",null);
            Native.SetDarkTitleBar(this,dark);
        }
        private void AddBrand(StackPanel row){
            try {
                using(var stream=typeof(MainWindow).Assembly.GetManifestResourceStream("NillyMediaLite.ico")){
                    if(stream!=null){
                        var frames=new IconBitmapDecoder(stream,BitmapCreateOptions.None,BitmapCacheOption.OnLoad).Frames;
                        BitmapFrame best=frames[0];
                        foreach(var frame in frames)if(Math.Abs(frame.PixelWidth-32)<Math.Abs(best.PixelWidth-32))best=frame;
                        Icon=best;
                    }
                }
            }catch(System.IO.IOException){}
            row.Children.Add(new Image{Source=Icon,Width=24,Height=24,Margin=new Thickness(10,0,10,0)});
            var logo=new TextBlock{Text="NillyMedia Lite",Foreground=FgText,FontWeight=FontWeights.Bold,FontSize=16,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,24,0)};
            row.Children.Add(logo);
            SizeChanged+=delegate{logo.Visibility=ActualWidth<910?Visibility.Collapsed:Visibility.Visible;};
        }
        private void AddAccount(StackPanel row,Button open){
            _themeButton=MakePillBtn(MakeIcon(Sun,FgText,false),36,false);
            _themeButton.Click+=delegate{ChangeTheme();};
            row.Children.Add(_themeButton);
            var symbols=new StackPanel{Orientation=Orientation.Horizontal};
            var disk=new Border{Width=34,Height=34,CornerRadius=new CornerRadius(17),BorderThickness=new Thickness(1),
                BorderBrush=_owner==""?FgMuted:AccentAmber,Background=BgBtn};
            var glyph=(FrameworkElement)MakeIcon(Person,_owner==""?FgText:AccentAmber,false);
            glyph.Width=glyph.Height=18;disk.Child=glyph;
            symbols.Children.Add(disk);
            var arrow=(FrameworkElement)MakeIcon("M1,1 L5,5 L9,1",FgMuted,false);
            arrow.Width=10;arrow.Height=8;arrow.Margin=new Thickness(5,0,0,0);symbols.Children.Add(arrow);
            _account=MakePillBtn(symbols,58,false);
            _account.Margin=new Thickness(8,0,2,0);_account.Height=44;
            _account.Background=_account.BorderBrush=Brushes.Transparent;
            SetHint(_account,"Λογαριασμός",Member?"Ο λογαριασμός μου":"Επισκέπτης · Σύνδεση ή εγγραφή");
            _account.Click+=delegate{ShowAccountMenu();};row.Children.Add(_account);
            SizeChanged+=delegate{
                bool compact=ActualWidth<960;
                open.Content=compact?MakeIcon(ICO_PLUS,FgText,false):MakeIconLabel(ICO_PLUS,"Άνοιγμα",FgText,false);
                _btnPlaylistToggle.Content=compact?MakeIcon(ICO_LIST,FgText,false):MakeIconLabel(ICO_LIST,"Λίστα",FgText,false);
            };
        }
        private void ShowAccountMenu(){
            var menu=NillyHub.HubMenuColors.CreateMenu(_dark,new System.Drawing.Font("Segoe UI",10f));
            var header=menu.Items.Add(Member?"Nilly Graphics   ·   Συνδεδεμένος":"Nilly Graphics   ·   Επισκέπτης");
            header.ForeColor=System.Drawing.Color.FromArgb(252,150,31);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(Member?"Ο λογαριασμός μου":"Σύνδεση / Εγγραφή",null,delegate {Dispatcher.BeginInvoke(new Action(ManageAccount));});
            menu.Items.Add(_dark?"Φωτεινό θέμα":"Σκούρο θέμα",null,delegate{ChangeTheme();});
            foreach(Forms.ToolStripItem item in menu.Items)if(!(item is Forms.ToolStripSeparator))item.Padding=new Forms.Padding(10,9,10,9);
            menu.Closed+=delegate {Dispatcher.BeginInvoke(new Action(menu.Dispose));};
            var point=_account.PointToScreen(new Point(_account.ActualWidth,_account.ActualHeight+4));
            menu.Show(new System.Drawing.Point((int)point.X-menu.PreferredSize.Width,(int)point.Y));
        }
        private FrameworkElement Waveform(Button badge){
            var box=new Viewbox{Height=116,MaxWidth=440,StretchDirection=StretchDirection.DownOnly};
            var row=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            int[] heights={6,10,18,14,24,42,30,17,34,58,86,54,30,42,68,106,82,44,68,28,14};
            for(int i=-heights.Length;i<=heights.Length;i++){
                if(i==0){badge.Margin=new Thickness(15,0,15,0);row.Children.Add(badge);continue;}
                int n=heights.Length-Math.Abs(i);
                row.Children.Add(new Rectangle{Fill=AccentAmber,Opacity=.20+.8*n/heights.Length,RadiusX=2.5,RadiusY=2.5,Width=4,
                    Height=heights[n],Margin=new Thickness(2,0,2,0),VerticalAlignment=VerticalAlignment.Center});
            }
            box.Child=row;return box;
        }
        private Grid ListSurface(ListBox list,string title,string hint){
            var grid=new Grid();
            var empty=new StackPanel{Margin=new Thickness(16),VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};
            empty.Children.Add(new TextBlock{Text=title,FontWeight=FontWeights.SemiBold,Foreground=FgText,TextAlignment=TextAlignment.Center,FontSize=14});
            empty.Children.Add(new TextBlock{Text=hint,Foreground=FgMuted,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,0)});
            empty.Visibility=Visibility.Visible;
            list.ItemContainerGenerator.ItemsChanged+=delegate {empty.Visibility=list.HasItems?Visibility.Collapsed:Visibility.Visible;};
            ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
            grid.Children.Add(list);grid.Children.Add(empty);return grid;
        }
        private static readonly ControlTemplate MediaTrack=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(@"
<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Slider'>
 <ControlTemplate.Resources>
  <ControlTemplate x:Key='rail' TargetType='RepeatButton'>
   <Border Background='Transparent'><Border CornerRadius='2' Background='{TemplateBinding Background}' Height='4' VerticalAlignment='Center'/></Border>
  </ControlTemplate>
 </ControlTemplate.Resources>
 <Track x:Name='PART_Track'>
  <Track.DecreaseRepeatButton><RepeatButton Background='#FC961F' Template='{StaticResource rail}' Command='Slider.DecreaseLarge' Focusable='False'/></Track.DecreaseRepeatButton>
  <Track.Thumb><Thumb Width='12'><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Width='12' Height='12' Fill='#FC961F'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
  <Track.IncreaseRepeatButton><RepeatButton Background='#6E858DA1' Template='{StaticResource rail}' Command='Slider.IncreaseLarge' Focusable='False'/></Track.IncreaseRepeatButton>
 </Track>
</ControlTemplate>");
        private static void StyleSlider(Slider slider){
            slider.Height=22;
            slider.Template=MediaTrack;
        }
    }
}
