using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Shapes;
using System.Windows.Input;
using System.Collections.Generic;
using System.Windows.Media.Imaging;
using System.IO;
using Trazo=System.Windows.Shapes.Path;

namespace Arsenal {
public sealed partial class Painel {
    const int L=1060,H=830;
    const string Fundo="#0D141A",Pain="#162128",Linha="#2B3941",Ink="#EFF6F6",Cinza="#A3B5BE",Verde="#6DE6C3",
        Leve="#1A3E39",Escuro="#0D2924",Bot="#213039",Dourado="#FFBE7D";
    static readonly FontFamily FonteUI=new FontFamily("Segoe UI");
    static readonly Dictionary<string,Brush> Cores=new();
    static Brush Cor(string s){
        if(!Cores.TryGetValue(s,out var b)){
            b=(Brush)new BrushConverter().ConvertFromString(s);
            b.Freeze();Cores.Add(s,b);
        }
        return b;
    }
    static T Por<T>(Canvas c,T elem,double x,double y,double w=double.NaN,double h=double.NaN) where T:FrameworkElement {
        if(!double.IsNaN(w))elem.Width=w;
        if(!double.IsNaN(h))elem.Height=h;
        Canvas.SetLeft(elem,x);Canvas.SetTop(elem,y);c.Children.Add(elem);
        return elem;
    }
    static Border Caixa(Canvas c,double x,double y,double w,double h,string cor,double raio=10,string borda=null){
        return Por(c,new Border{CornerRadius=new CornerRadius(raio),Background=Cor(cor),BorderBrush=Cor(borda??"Transparent"),BorderThickness=new Thickness(borda==null?0:1)},x,y,w,h);
    }
    static TextBlock Rotulo(string text,double font=14,string color=Ink,int peso=400){
        return new TextBlock{Text=text,FontFamily=FonteUI,FontSize=font,Foreground=Cor(color),FontWeight=FontWeight.FromOpenTypeWeight(peso),
            TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
    }
    static TextBlock T(Canvas c,string text,double x,double y,double font=14,string color=Ink,int peso=400,double w=double.NaN){
        return Por(c,Rotulo(text,font,color,peso),x,y,w);
    }
    static TextBlock Texto(Canvas c,string s,int x,int y,int w,double size=15,string cor=Cinza){
        var t=T(c,s,x,y,size,cor,400,w);t.TextWrapping=TextWrapping.Wrap;t.LineHeight=Math.Ceiling(size*1.5);return t;
    }
    static Trazo Desenho(Canvas c,string d,double x,double y,string cor,double esp=1.7,string fill=null){
        return Por(c,new Trazo{Data=Geometry.Parse(d),Stroke=Cor(cor),Fill=Cor(fill??"Transparent"),
            StrokeThickness=esp,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,
            StrokeEndLineCap=PenLineCap.Round,IsHitTestVisible=false},x,y);
    }
    static readonly Dictionary<int,ControlTemplate> Moldes=new();
    static ControlTemplate Molde(int r){
        if(Moldes.TryGetValue(r,out var t))return t;
        string xaml=@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='Button'>
          <Grid>
            <Border Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='RADIUS' />
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center' />
            <Border x:Name='hover' Background='Transparent' IsHitTestVisible='False' CornerRadius='RADIUS' />
            <Border x:Name='outline' BorderThickness='2' IsHitTestVisible='False' CornerRadius='RADIUS' />
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='hover' Property='Background' Value='#18FFFFFF'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='hover' Property='Background' Value='#2A000000'/></Trigger>
            <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='outline' Property='BorderBrush' Value='#B9F5E5'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.46'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>";
        t=(ControlTemplate)XamlReader.Parse(xaml.Replace("RADIUS",r.ToString()));
        Moldes.Add(r,t);return t;
    }
    static Button Acao(Canvas c,string label,double x,double y,double w,double h,Action agir,string cor=Bot,string tinta=Ink,
        double tam=14,int raio=8,string borda=null,object conteudo=null,string dica=null){
        var b=new Button{Template=Molde(raio),Content=conteudo??Rotulo(label,tam,tinta,600),Background=Cor(cor),
            FocusVisualStyle=null,BorderBrush=Cor(borda??"Transparent"),BorderThickness=new Thickness(borda==null?0:1),
            Cursor=Cursors.Hand,ToolTip=dica};
        AutomationProperties.SetName(b,label);
        b.Click+=(o,a)=>{
            a.Handled=true;
            if(Window.GetWindow(b) is Painel janela&&!janela.previa&&Arquivos.JogoAberto()){
                janela.EstadoJogo();return;
            }
            agir();
        };
        return Por(c,b,x,y,w,h);
    }
    static Canvas Icone(string path,string color=Cinza){
        var c=new Canvas{Width=24,Height=24};
        Desenho(c,path,0,0,color);return c;
    }
    static void Marca(Canvas c,double x,double y){
        Desenho(c,"M 0,34 L 17,4 24,16 31,4 48,34 37,34 31,23 24,35 17,23 11,34 Z",x,y,Verde,0,Verde);
        Desenho(c,"M 17,33 L 24,45 31,33 24,39 Z",x,y,Verde,0,Verde);
    }
    static void Serra(Canvas c){
        var m=Por(c,new Canvas{ClipToBounds=true},251,0,475,92);
        m.RenderTransform=new ScaleTransform(.44,.70);
        Canvas.SetTop(m,14);
        m.OpacityMask=new LinearGradientBrush(new GradientStopCollection{
            new GradientStop(Colors.Transparent,0),new GradientStop(Colors.White,.35),
            new GradientStop(Colors.White,.68),new GradientStop(Colors.Transparent,1)},0);
        Por(m,new Ellipse{Fill=Cor("#11282B")},202,-29,146,146);
        Por(m,new Ellipse{Stroke=Cor("#275153"),StrokeThickness=1},215,-16,120,120);
        Por(m,new Ellipse{Stroke=Cor("#254448"),StrokeThickness=1,StrokeDashArray=new DoubleCollection{1,4}},195,-36,160,160);
        Desenho(m,"M0,73 L71,39 106,55 167,20 178,29 187,28 231,57 247,48 260,52 288,35 305,46 319,37 334,41 371,20 426,58 475,33 475,92 0,92 Z",0,0,"#244249",1,"#14262D");
        Desenho(m,"M0,92 L109,49 162,70 195,54 214,57 268,15 303,42 309,41 338,63 381,52 396,58 416,55 475,83 475,93 Z",0,0,"#30514F",1,"#193638");
        Desenho(m,"M267,16 L247,49 253,44 247,61 281,83 309,73 279,42 278,33 302,43Z M191,58 L208,58 198,66Z",0,0,"#14252C",0,"#14252C");
        Desenho(m,"M241,36 L268,15 303,42 276,26 279,34 268,22 261,34 258,30Z",0,0,"#406D68",0,"#406D68");
        Desenho(m,"M0,88 L113,65 155,76 193,66 223,76 251,71 274,76 316,59 340,48 365,60 388,57 421,72 475,49 475,94 0,94Z",0,0,"#1C333A",1,"#111F26");
        Desenho(m,"M0,92 L132,77 180,80 238,71 302,84 354,73 398,76 475,57 475,95 0,95Z",0,0,Fundo,1,Fundo);
        m.IsHitTestVisible=false;
    }
    static readonly string[] Simbolos={
        "M4,28 L28,4 M20,4 L28,4 28,12 M4,20 L4,28 12,28 M4,4 Q25,7 28,28 L4,4 M1,7 L7,1 M25,31 L31,25",
        "M2,7 L29,7 29,14 20,14 17,20 11,20 9,26 2,26 6,14 2,14Z M7,10 L6,13 M11,10 L10,13 M11,20 L13,14 20,14",
        "M1,21 L10,16 10,12 22,12 22,16 17,17 19,23 15,24 13,18 10,19 5,25 Z M22,14 L31,14 M12,12 L12,8 19,8 19,12 M29,14 L29,11",
        "M1,20 L10,15 11,12 17,12 17,17 12,17 4,25Z M17,12 L31,12 M17,15 L29,15 M21,15 L21,18 27,18 27,15 M10,19 L15,21 17,17",
        "M7,14 A9,9 0 1,1 25,14 L25,28 M12,14 A4,4 0 1,0 20,14 A4,4 0 1,0 12,14 M7,14 L7,26 M4,23 L7,20 10,23 M12,21 L12,25 Q16,31 20,25 L20,21 M15,3 L15,1 M17,3 L17,1"
    };
    static void Figura(Canvas c,int k,bool ativa){
        var tom=ativa?Verde:Dourado;
        Caixa(c,20,17,46,46,ativa?"#1A3936":"#3B3027",12);
        Desenho(c,Simbolos[k],27,24,tom,1.55);
    }
    static readonly string Check="M5,12 L10,17 19,7";
    static readonly string Baixo="M6,9 L12,15 18,9";
    static readonly string Mais="M5,8 L19,8 M5,16 L19,16 M10,5 L10,11 M15,13 L15,19";
    static readonly string Escudo="M12,2 L20,5 20,11 Q20,18 12,22 Q4,18 4,11 L4,5 Z M8,11 L11,14 16,9";
    static readonly string Atualizar="M4,11 A8,8 0 0,1 18,7 L20,9 M20,4 L20,9 15,9 M20,13 A8,8 0 0,1 6,17 L4,15 M4,20 L4,15 9,15";
}
}
