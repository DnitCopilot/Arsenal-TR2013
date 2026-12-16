using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Markup;
using System.Windows.Media;
using System.Globalization;
using Path=System.IO.Path;

namespace Arsenal;
public sealed partial class Painel {
    static string PreferenciaPadrao=>Path.Combine(Locais.Base,"idioma.txt");
    string arquivoIdioma=PreferenciaPadrao;
    readonly Canvas pausa=new(){Width=L,Height=H,Background=Cor("#E00D141A"),Visibility=Visibility.Collapsed};
    Button escolherIdioma;
    readonly Button[] opcoesIdioma=new Button[3];
    const string Globo="M12,2 A10,10 0 1,1 11.99,2 M2,12 H22 M12,2 C6,6 6,18 12,22 C18,18 18,6 12,2";
    void BotaoIdioma(){
        Language=XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag);
        var face=new Canvas{Width=131,Height=28};
        Desenho(face,Globo,2,2,Verde,1.5);
        T(face,Codigo=="pt"?"Português":Idiomas[Numero],33,4,14,Ink,600);
        Desenho(face,Baixo,108,2,Cinza,1.7);
        escolherIdioma=Acao(tela,Tr("Idioma")+", "+Idiomas[Numero],disco==null?740:602,26,150,39,MostrarIdiomas,Bot,Ink,14,10,Linha,face,
            "English  ·  Español  ·  Português (Brasil)");
    }
    void MostrarIdiomas(){
        var p=Modal(Tr("Idioma"),470,356);
        T(p,Tr("Escolha o idioma da interface."),29,68,15,Cinza);
        for(int i=0;i<Codigos.Length;i++){
            int indice=i;bool atual=Numero==i;
            var linha=new Canvas{Width=410,Height=60};
            var sigla=T(linha,Codigos[i].ToUpperInvariant(),16,19,15,atual?Verde:Cinza,600,34);
            sigla.TextAlignment=TextAlignment.Center;
            Caixa(linha,64,16,1,28,atual?"#3D7369":"#394C56",0);
            T(linha,Idiomas[i],84,16,18,atual?Verde:Ink,600);
            if(atual)Desenho(linha,Check,366,18,Verde,2);
            opcoesIdioma[i]=Acao(p,Idiomas[i],28,108+i*74,414,62,()=>TrocarIdioma(indice),atual?Leve:Bot,Ink,15,10,atual?"#3D7369":Linha,linha);
            if(atual)AutomationProperties.SetHelpText(opcoesIdioma[i],Tr("Selecionada"));
        }
    }
    void TrocarIdioma(int indice){
        if(disco==null)Rascunho();
        Fechar();
        Usar(Codigos[indice]);
        bool salvo=SalvarIdioma(arquivoIdioma);
        alertaInicial="";
        if(disco!=null&&partida==null)Recarregar();
        else Construir();
        if(!salvo){
            var p=Modal(Tr("Idioma"),564,245);
            Texto(p,Tr("Não foi possível guardar o idioma. A seleção vale só para esta sessão."),28,78,503);
            Acoes(p,Tr("Entendi"),Fechar,null);
        }
    }
    void Pausar(bool ativo){
        if(!ativo&&pausa.Visibility==Visibility.Collapsed)return;
        pausa.Children.Clear();
        if(!ativo){
            pausa.Visibility=Visibility.Collapsed;
            bloqueio.IsEnabled=true;
            tela.IsEnabled=bloqueio.Visibility!=Visibility.Visible;
            return;
        }
        tela.IsEnabled=bloqueio.IsEnabled=false;
        pausa.Visibility=Visibility.Visible;
        Caixa(pausa,214,323,632,184,Pain,20,Linha);
        Desenho(pausa,Escudo,246,358,Dourado,1.9);
        T(pausa,Tr("Edição pausada"),286,351,24,Ink,650);
        Texto(pausa,Tr("Feche o Tomb Raider para continuar. Suas escolhas estão preservadas."),248,408,559,16);
    }
}
