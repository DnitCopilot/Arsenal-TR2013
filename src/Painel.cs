using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using System.Windows.Shapes;
using System.Diagnostics;

namespace Arsenal {
public sealed partial class Painel:Window {
    Arquivos disco;
    string config=Locais.Arquivo;
    string baseBackup=System.IO.Path.Combine(Locais.Base,"Backups");
    readonly Canvas raiz=new Canvas{Width=L,Height=H,Background=Cor(Fundo),ClipToBounds=true};
    readonly Canvas tela=new Canvas{Width=L,Height=H};
    readonly Canvas barra=new Canvas{Width=L,Height=90};
    readonly Canvas status=new Canvas{Width=146,Height=36};
    readonly Canvas bloqueio=new Canvas{Width=L,Height=H,Background=Cor("#C0080E14"),Visibility=Visibility.Collapsed};
    readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
    readonly Button[] ligar=new Button[4],personalizar=new Button[4];
    readonly int[] preset={-1,-1,-1,-1};
    readonly bool previa;
    List<Fonte> origens;
    List<int> vagas;
    Fonte fonte;
    Campanha partida;
    int alvo;
    bool aberto;
    string erro;
    Action cancelar;
    Button btnCriar,botaoConjunto,botaoTracionador;
    static string[] genero=>new[]{Tr("Ativo"),Tr("Ativa"),Tr("Ativo"),Tr("Ativa")};
    static string[] atalhos=>new[]{Tr("Nenhuma"),Tr("Do save"),Tr("Todas"),Tr("Ajustar")};
    public Painel(bool simulacao=false){
        previa=simulacao;
#if ENSAIO
        if(!previa)throw new InvalidOperationException("A compilação de ensaio exige o teste da interface.");
        string dados=System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory,"..","teste","origem"));
        string pastaTeste=System.IO.Path.Combine(AppContext.BaseDirectory,"sessao-"+Guid.NewGuid().ToString("N"));
        caso=Arquivos.Preparar(pastaTeste,dados);
        config=System.IO.Path.Combine(pastaTeste,"pastas.json");
        arquivoIdioma=System.IO.Path.Combine(pastaTeste,"idioma.txt");
        baseBackup=System.IO.Path.Combine(pastaTeste,"backups");
#endif
        Title="Arsenal 2.4    •    Tomb Raider 2013";
        Background=Cor(Fundo);FontFamily=FonteUI;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        double escala=Math.Min(1,Math.Min((SystemParameters.WorkArea.Width-26)/(L+16),(SystemParameters.WorkArea.Height-25)/(H+40)));
        Width=(L+16)*escala;Height=(H+40)*escala;
        MinWidth=Math.Min(Width,830);MinHeight=Math.Min(Height,610);
        Content=new Viewbox{Stretch=Stretch.Uniform,Child=raiz};
        Por(raiz,tela,0,0);Por(raiz,bloqueio,0,0);Por(raiz,pausa,0,0);
        KeyboardNavigation.SetTabNavigation(bloqueio,KeyboardNavigationMode.Cycle);
        PreviewKeyDown+=(o,e)=>{if(!aberto&&e.Key==Key.Escape&&cancelar!=null){e.Handled=true;cancelar();}};
        timer.Tick+=(o,e)=>{if(aberto!=Arquivos.JogoAberto())EstadoJogo();};
        Closed+=(o,e)=>timer.Stop();
        InicializarPastas();
        Recarregar();
        if(!previa)timer.Start();
    }
    void Recarregar(int preferir=-1){
        erro=null;partida=null;fonte=null;alvo=0;
        origens=new List<Fonte>();vagas=new List<int>();
        if(disco==null){Construir();return;}
        try{
            Locais.Validar(disco.Jogo,disco.Raiz,false);
            origens=disco.Fontes();vagas=disco.Livres();alvo=vagas.FirstOrDefault();
            fonte=origens.FirstOrDefault(f=>f.Numero==preferir)??origens.FirstOrDefault();
            if(fonte==null)erro=Tr("Salve o jogo pelo menos uma vez ou escolha outro perfil em Pastas.");
            else partida=new Campanha(fonte.Ler());
        }catch(Exception e){erro=Erro(e);}
        Array.Fill(preset,-1);Construir();
    }
    void Escolher(Fonte f){
        if(fonte==f&&partida!=null){Fechar();return;}
        void Ler(){
            Fechar();fonte=f;partida=null;erro=null;Array.Fill(preset,-1);
            try{partida=new Campanha(fonte.Ler());}catch(Exception e){erro=Erro(e);}
            Construir();
        }
        if(partida?.Editada==true)Perguntar(Tr("Trocar de origem?"),Tr("As escolhas que ainda não foram gravadas serão descartadas. A partida original será mantida."),Tr("Trocar origem"),Ler);
        else Ler();
    }
    void Construir(){
        tela.Children.Clear();
        Serra(tela);Marca(tela,31,21);
        T(tela,"Arsenal",92,13,31,Ink,700);
        T(tela,"TOMB RAIDER   /   2013",94,55,11.5,Cinza,600);
        Caixa(tela,218,27,43,21,"#192930",6,"#2D434B");T(tela,"v2.4",227,29,12,Verde,600);
        Por(tela,status,disco==null?590:454,28);
        BotaoIdioma();
        Acao(tela,Tr("Como usar"),902,26,128,39,Ajuda,Bot,Ink,14,10,Linha);
        if(disco==null){TelaInicial();EstadoJogo();return;}
        var locais=new Canvas{Width=101,Height=31};
        Desenho(locais,IconePasta,3,3,Verde,1.6);T(locais,Tr("Pastas"),36,5,14,Ink,600);
        Acao(tela,Tr("Pastas"),764,26,126,39,AbrirPastas,Bot,Ink,14,10,Linha,locais,
            Tr("Jogo  ·  ")+disco.Jogo+Environment.NewLine+Tr("Saves  ·  ")+disco.Raiz);
        Seletor(true,30,475);
        Desenho(tela,"M1,10 L23,10 M16,3 L23,10 16,17",524,119,"#8BA1AC",1.8);
        Seletor(false,566,378);
        Acao(tela,Tr("Atualizar partidas"),958,95,72,68,()=>{
            void Atual(){Fechar();Recarregar();}
            if(partida?.Editada==true)Perguntar(Tr("Recarregar partidas?"),Tr("As escolhas atuais serão descartadas e o slot mais recente será selecionado."),Tr("Recarregar"),Atual);
            else Atual();
        },Pain,Cinza,14,13,Linha,Icone(Atualizar,Ink),Tr("Atualizar partidas e vagas"));
        T(tela,Tr("Equipamentos da campanha"),30,183,20,Ink,600);
        if(partida!=null){
            int ativas=partida.Armas.Count(a=>a.Ativa)+(partida.Tracionador?1:0);
            var num=T(tela,ativas+Tr(" de 5 na cópia"),532,189,14,Cinza,500,202);num.TextAlignment=TextAlignment.Right;
            bool pronto=partida.CombinacaoAplicada;
            var texto=pronto?Tr("Arco do Jonah + Magnum   ·   10/10"):Tr("Aplicar arco do Jonah + Magnum");
            var conjunto=new Canvas{Width=263,Height=34};
            Desenho(conjunto,pronto?Check:"M5,12 L19,12 M12,5 L12,19",5,5,Verde,1.9);
            T(conjunto,texto,37,7,13.5,Verde,600,225);
            botaoConjunto=Acao(tela,texto,754,177,276,38,()=>{
                partida.CompostoEMagnum();preset[0]=2;preset[1]=2;Construir();
            },pronto?"#162F2B":Leve,Verde,14,10,"#326658",conjunto,
              Tr("Seleciona o arco composto e a Magnum com as dez melhorias de cada um. Os outros equipamentos ficam como estão."));
            for(int k=0;k<4;k++)Cartao(k);
            Equipamento();
        }else{
            Caixa(tela,30,226,1000,408,Pain,16,Linha);
            T(tela,Tr("Não foi possível ler a partida"),66,325,24,Ink,600);
            Texto(tela,erro??Tr("Selecione outra origem."),66,370,905);
            Acao(tela,Tr("Verificar pastas"),66,456,186,44,AbrirPastas,Leve,Verde);
            Acao(tela,Tr("Usar save externo"),266,456,192,44,Importar);
        }
        Por(tela,barra,0,H-90);
        EstadoJogo();
    }
    void Seletor(bool origem,int x,int w){
        string detalhe=origem?fonte?.Data:alvo>0?Tr("Livre"):"";
        var p=new Canvas{Width=w,Height=68};
        string nome=origem?(fonte?.Nome??Tr("Indisponível")):(alvo>0?Tr("Slot ")+alvo:Tr("Sem vagas"));
        string info=origem&&partida!=null?"    ·    "+partida.Progresso:"";
        T(p,origem?Tr("PARTIDA DE ORIGEM"):Tr("DESTINO DA CÓPIA"),19,10,11.5,Cinza,600);
        T(p,nome+info,18,28,18,Ink,600,w-185);
        var d=T(p,detalhe??"",w-193,29,14,origem?Cinza:Verde,500,137);d.TextAlignment=TextAlignment.Right;
        Desenho(p,Baixo,w-40,22,Cinza);
        Acao(tela,(origem?Tr("Origem, "):Tr("Destino, "))+nome+info,x,95,w,68,()=>Lista(origem,0),Pain,Ink,14,13,Linha,p)
            .IsEnabled=origem?origens.Count>0:vagas.Count>0;
    }
    void EstadoJogo()=>EstadoJogo(!previa&&Arquivos.JogoAberto());
    void EstadoJogo(bool rodando){
        aberto=rodando;
        Pausar(aberto);
        status.Children.Clear();
        string tinta=aberto?Dourado:Verde;
        Por(status,new Ellipse{Fill=Cor(tinta)},10,14,8,8);
        T(status,aberto?Tr("Jogo aberto"):Tr("Jogo fechado"),28,8,14,tinta,600);
        Rodape();
    }
    static int BotaoAtivo(Escolha e){
        if(e.Total==e.Itens.Length)return 2;
        if(e.Total==0)return 0;
        return e.Antes.SequenceEqual(e.Itens)?1:3;
    }
    void Cartao(int k){
        var e=partida.Armas[k];bool on=e.Ativa;
        var c=Por(tela,new Canvas(),30+(k%2)*508,225+(k/2)*213,492,197);
        Caixa(c,0,0,492,197,on?Pain:"#1D2023",16,!on&&e.Mudou?"#876248":e.Mudou?"#367568":Linha);
        Figura(c,k,on);
        T(c,e.Cat.Nome,80,15,19,Ink,600);
        var info=T(c,on?e.Estado():e.Mudou?Tr("Remover da cópia"):Tr("Fora da cópia"),80,41,13.5,on?Cinza:Dourado,400,279);
        info.ToolTip=info.Text;
        var sw=new Canvas{Width=119,Height=40};
        var st=T(sw,on?genero[k]:Tr("Ausente"),0,10,13.5,on?Verde:Dourado,600,62);st.TextAlignment=TextAlignment.Right;
        Caixa(sw,73,8,43,24,on?Verde:"#56636A",12);
        Caixa(sw,on?94:77,12,16,16,on?Escuro:Ink,9);
        ligar[k]=Acao(c,(on?Tr("Remover "):Tr("Incluir "))+e.Cat.Nome,354,19,119,40,()=>{
            e.Ativa=!e.Ativa;Construir();
        },"Transparent",Ink,14,8,null,sw,on?Tr("Retirar apenas esta arma da cópia"):Tr("Incluir esta arma na cópia"));
        Caixa(c,20,76,452,1,Linha,0);
        var op=Por(c,new Canvas(),0,0,492,197);
        op.Background=null;
        if(!on){op.IsEnabled=false;op.Opacity=.53;op.IsHitTestVisible=false;}
        T(op,Tr("Versão"),20,99,13.5,Cinza,500);
        T(op,Tr("Melhorias"),20,148,13.5,Cinza,500);
        void LinhaBotoes(bool versao,int y){
            var itens=versao?e.Cat.Niveis:atalhos;
            int ativo=versao?e.Modelo-1:(preset[k]<0?BotaoAtivo(e):preset[k]);
            Caixa(op,103,y,369,40,"#0F191F",9,"#25333B");
            double deslocamento=106;
            for(int i=0;i<itens.Length;i++){
                int opt=i;bool marcado=i==ativo&&on;
                bool ajuste=!versao&&opt==3;
                double larg=versao&&e.Arco?new double[]{63,82,105,113}[i]:363.0/itens.Length;
                string tinta=marcado?Verde:ajuste?Ink:"#BDD0D6";
                string dica=versao?e.Cat.Modelos[i]:new[]{Tr("Remover todas as melhorias desta arma"),Tr("Retomar as melhorias da origem"),
                    Tr("Incluir a versão final e todas as melhorias"),Tr("Escolher melhorias individuais")}[i];
                if(e.Arco&&!versao&&i==2)dica=e.Modelo==4?Tr("Manter o modelo de competição com dez melhorias"):Tr("Usar o arco composto do Jonah com dez melhorias");
                if(e.Arco&&versao&&i==2)dica=Tr("Arco composto do Jonah. Mantém as melhorias escolhidas.");
                if(k==1&&!versao&&i==2)dica=Tr("Selecionar a Magnum com as dez melhorias");
                Canvas extra=null;
                if(ajuste){
                    extra=new Canvas{Width=Codigo=="en"?55:73,Height=31};
                    Desenho(extra,Mais,-2,4,tinta,1.4);T(extra,Tr("Ajustar"),23,6,13.5,tinta,600);
                }
                var b=Acao(op,itens[i],deslocamento,y+3,larg,34,()=>{
                    if(ajuste){Melhorias(k);return;}
                    if(versao){if(e.Modelo!=opt+1){e.NivelManual(opt+1);preset[k]=-1;}}
                    else{e.Preset(opt);preset[k]=opt;}
                    Construir();
                },marcado?Leve:ajuste?"#25333D":"Transparent",tinta,13.5,6,marcado?"#31675B":null,extra,dica);
                AutomationProperties.SetName(b,e.Cat.Nome+", "+itens[i]+(marcado?Tr(", selecionado"):""));
                deslocamento+=larg;
                if(ajuste)personalizar[k]=b;
            }
        }
        LinhaBotoes(true,90);LinhaBotoes(false,139);
    }
    void Equipamento(){
        bool on=partida.Tracionador;
        bool editada=partida.MudouTracionador;
        var c=Por(tela,new Canvas(),30,650,1000,74);
        Caixa(c,0,0,1000,74,Pain,15,editada?(on?"#367568":"#876248"):Linha);
        Caixa(c,20,14,46,46,on?"#1A3936":"#21303B",12);
        Desenho(c,Simbolos[4],27,21,on?Verde:Cinza,1.6);
        T(c,Tr("Tracionador de corda"),80,11,18,Ink,600);
        string detalhe=on?Tr("Incluído na cópia"):Tr("Fora da cópia");
        if(!partida.CordaAtiva)detalhe+=Tr("   ·   Para puxar objetos, ative as flechas com corda no arco.");
        else detalhe+=Tr("   ·   Flechas com corda disponíveis");
        T(c,detalhe,80,39,13.5,on&&!partida.CordaAtiva?Dourado:Cinza,400,745);
        var sw=new Canvas{Width=145,Height=40};
        var st=T(sw,on?Tr("Ativo"):Tr("Desativado"),0,10,13.5,on?Verde:Cinza,600,88);st.TextAlignment=TextAlignment.Right;
        Caixa(sw,99,8,43,24,on?Verde:"#56636A",12);
        Caixa(sw,on?120:103,12,16,16,on?Escuro:Ink,9);
        botaoTracionador=Acao(c,(on?Tr("Retirar"):Tr("Incluir"))+Tr(" tracionador de corda"),836,17,145,40,()=>{
            partida.Tracionador=!partida.Tracionador;Construir();
        },"Transparent",Ink,14,8,null,sw,Tr("Alterar apenas o tracionador de corda"));
    }
    void Rodape(){
        barra.Children.Clear();Caixa(barra,0,0,L,90,"#121D24",0);Caixa(barra,0,0,L,1,Linha,0);
        int n=(partida?.Armas.Count(e=>e.Mudou)??0)+(partida?.MudouTracionador==true?1:0);
        string txt=n==0?Tr("Nenhuma alteração"):n+Tr(" itens alterados");
        if(n==1&&partida.MudouTracionador)txt=Tr("Tracionador   ·   ")+(partida.Tracionador?Tr("Incluir na cópia"):Tr("Retirar da cópia"));
        else if(n==1){
            var e=partida.Armas.First(x=>x.Mudou);
            txt=e.Cat.Nome+(e.Ativa?"   ·   "+e.Estado():Tr("   ·   Fora da cópia"));
        }
        Desenho(barra,Escudo,30,33,aberto?Dourado:Verde,1.8);
        T(barra,txt,67,20,16,Ink,600,505);
        T(barra,aberto?Tr("Feche o jogo antes de gravar a cópia."):Tr("Backup automático   ·   A partida original será mantida."),67,46,14,aberto?Dourado:Cinza,400,505);
        Acao(barra,Tr("Desfazer alterações"),590,21,178,48,()=>{
            partida.Restaurar();Array.Fill(preset,-1);Construir();
        },Bot,Ink,14,10,Linha).IsEnabled=n>0;
        btnCriar=Acao(barra,alvo>0?Tr("Criar cópia no slot ")+alvo:Tr("Sem slot livre"),783,21,247,48,Revisar,Verde,Escuro,16,10);
        btnCriar.IsEnabled=alvo>0&&!aberto&&n>0;
    }
    static bool PodeIniciar(bool rodando,Action<string> aviso){
        if(!rodando)return true;
        aviso(Tr("Feche o Tomb Raider e abra o Arsenal novamente antes de iniciar o jogo."));
        return false;
    }
    [STAThread] public static int Main(string[] args){
#if ENSAIO
        bool teste=args.Length>=1&&args[0]=="--previa";
#else
        bool teste=false;
#endif
        try{
#if ENSAIO
            Usar(args.Length>1?args[1]:"pt");
#else
            Usar(LerIdioma(PreferenciaPadrao));
            if(!PodeIniciar(Arquivos.JogoAberto(),texto=>MessageBox.Show(texto,"Arsenal 2.4",MessageBoxButton.OK,MessageBoxImage.Information)))return 0;
#endif
            var app=new Application();var w=new Painel(teste);
#if ENSAIO
            if(teste){w.VerInterface();return 0;}
#endif
            return app.Run(w);
        }catch(Exception e){
            if(teste)Console.Error.WriteLine(e);
            else MessageBox.Show(Erro(e),"Arsenal 2.4",MessageBoxButton.OK,MessageBoxImage.Warning);
            return 1;
        }
    }
}
}
