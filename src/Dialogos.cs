using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Diagnostics;
using System.Windows.Automation;
using System.Windows.Input;

namespace Arsenal {
public sealed partial class Painel {
    readonly Button[] opcionais=new Button[11];
    Button aceitar;
    void Fechar(){
        bloqueio.Children.Clear();bloqueio.Visibility=Visibility.Collapsed;tela.IsEnabled=true;
        cancelar=null;aceitar=null;
    }
    Canvas Modal(string titulo,int w,int h,Action voltar=null){
        Fechar();
        tela.IsEnabled=false;bloqueio.Visibility=Visibility.Visible;cancelar=voltar??Fechar;
        var p=Por(bloqueio,new Canvas(),(L-w)/2.0,(H-h)/2.0,w,h);
        Caixa(p,0,0,w,h,Pain,19,"#3A4A52");
        T(p,titulo,28,22,23,Ink,600,w-98);
        var sair=Acao(p,Tr("Fechar"),w-62,20,36,36,cancelar,Bot,Ink,16,9,null,Icone("M6,6 L18,18 M6,18 L18,6",Ink));
        if(!previa)sair.Focus();
        return p;
    }
    void Acoes(Canvas p,string executar,Action aplicar,string voltar=""){
        if(voltar=="")voltar=Tr("Cancelar");
        double x=p.Width-28,y=p.Height-73;
        if(voltar!=null)Acao(p,voltar,x-365,y,139,45,cancelar,Bot,Ink,14,9,Linha);
        aceitar=Acao(p,executar,x-214,y,214,45,aplicar,Verde,Escuro,15,9);
    }
    void Perguntar(string titulo,string texto,string executar,Action aplicar){
        var p=Modal(titulo,564,245);Texto(p,texto,28,78,503);Acoes(p,executar,aplicar);
    }
    void Lista(bool origem,int pagina){
        int qtd=origem?origens.Count:vagas.Count;
        int inicio=pagina*7,n=Math.Min(7,qtd-inicio),paginas=(qtd+6)/7;
        var p=Modal(origem?Tr("Escolha a partida de origem"):Tr("Escolha um slot livre"),582,138+n*60+(paginas>1?60:0)+(origem?56:0));
        T(p,origem?Tr("As partidas mais recentes aparecem primeiro."):Tr("A lista mostra apenas vagas disponíveis."),28,64,14,Cinza);
        for(int i=0;i<n;i++){
            int a=i+inicio;
            Fonte f=origem?origens[a]:null;int num=origem?f.Numero:vagas[a];
            bool sel=origem?fonte==f:num==alvo;
            var linha=new Canvas{Width=526,Height=52};
            string nome=origem?f.Nome:Tr("Slot ")+num;
            string detalhe=Tr("Livre");bool ok=true;
            if(origem){
                try{
                    var s=new Campanha(f.Ler());
                    nome+="     ·     "+s.Progresso;
                    detalhe=f.Data;
                }catch(Exception){detalhe=Tr("Incompatível");ok=false;}
            }
            T(linha,nome,16,15,15,sel?Verde:Ink,600);
            var info=T(linha,detalhe,290,16,14,sel?Verde:Cinza,500,186);info.TextAlignment=TextAlignment.Right;
            if(sel)Desenho(linha,Check,489,14,Verde);
            var b=Acao(p,nome,28,104+60*i,526,52,()=>{
                if(origem)Escolher(f);else{alvo=num;Fechar();Construir();}
            },sel?Leve:Bot,Ink,15,10,sel?"#3D7369":Linha,linha);
            b.IsEnabled=ok;
        }
        if(paginas>1){
            int y=110+n*60;
            Acao(p,Tr("Anterior"),28,y,126,40,()=>Lista(origem,pagina-1)).IsEnabled=pagina>0;
            Acao(p,Tr("Próxima"),428,y,126,40,()=>Lista(origem,pagina+1)).IsEnabled=pagina+1<paginas;
            var t=T(p,Tr("Página ")+(pagina+1)+Tr(" de ")+paginas,175,y+10,14,Cinza,500,232);t.TextAlignment=TextAlignment.Center;
        }
        if(origem)Acao(p,Tr("Usar save externo (.dat)"),28,p.Height-71,526,43,Importar,Leve,Verde,14,9,"#326658");
    }
    void Melhorias(int k){
        var e=partida.Armas[k].Copia();
        var p=Modal(e.Cat.Nome+Tr("   /   Melhorias"),746,602);
        var sub=T(p,"",28,64,15,Verde,600);
        Texto(p,e.Composto?Tr("O arco do Jonah fica selecionado mesmo com 10/10. O jogo pode limitar o efeito de melhorias exclusivas do modelo de competição."):Tr("A versão e os pré-requisitos acompanham a seleção. Desmarcar um pré-requisito também desmarca as melhorias que dependem dele."),28,105,686,14);
        var grade=Por(p,new Canvas(),28,174,690,339);
        void Mostrar(){
            sub.Text=e.Versao+"     ·     "+e.Total+Tr(" de ")+e.Itens.Length+Tr(" melhorias");
            grade.Children.Clear();
            int linhas=(e.Itens.Length+1)/2;
            for(int i=0;i<e.Itens.Length;i++){
                int n=i;string nome=e.Cat.Nomes[n];bool sim=e.Itens[n];
                var item=new Canvas{Width=339,Height=47};
                Caixa(item,14,13,21,21,sim?Verde:"#101A20",6,sim?null:"#63777F");
                if(sim)Desenho(item,"M4,10 L8,14 16,6",14,13,Escuro,2);
                T(item,nome,47,13,14.5,sim?Ink:"#CBD6DA",500,283);
                opcionais[n]=Acao(grade,nome,(n/linhas)*351,(n%linhas)*56,339,47,()=>{
                    e.Marcar(n,!e.Itens[n]);Mostrar();
                    if(!previa)opcionais[n].Focus();
                },sim?"#193832":Bot,Ink,14,9,sim?"#306257":Linha,item);
                AutomationProperties.SetHelpText(opcionais[n],sim?Tr("Selecionada"):Tr("Desmarcada"));
            }
        }
        Mostrar();
        Acao(p,Tr("Limpar"),28,529,98,45,()=>{e.Preset(0);Mostrar();},Bot,Ink,14,9,Linha);
        Acao(p,Tr("Todas"),136,529,98,45,()=>{e.Preset(2);Mostrar();},Bot,Ink,14,9,Linha);
        Acoes(p,Tr("Aplicar seleção"),()=>{
            partida.Armas[k]=e;preset[k]=-1;Fechar();Construir();
        });
    }
    void Revisar(){
        if(!previa&&Arquivos.JogoAberto()){EstadoJogo();return;}
        int n=partida.Armas.Count(e=>e.Mudou)+(partida.MudouTracionador?1:0);
        if(n==0||alvo==0)return;
        var p=Modal(Tr("Conferir alterações"),664,382+62*n);
        T(p,fonte.Nome+"   ·   "+partida.Progresso+Tr("     →     Slot ")+alvo+Tr("   ·   Livre"),28,69,17,Verde,600);
        var caminho=T(p,disco.Raiz,29,102,13.5,Cinza,400,605);
        caminho.ToolTip=disco.Raiz;
        if(fonte.Numero==0)T(p,Tr("Origem externa   ·   ")+System.IO.Path.GetFileName(fonte.Caminho),29,125,13.5,Cinza,400,605).ToolTip=fonte.Caminho;
        int y=160;
        foreach(var e in partida.Armas.Where(a=>a.Mudou)){
            Caixa(p,28,y,608,52,Bot,9);
            T(p,e.Cat.Nome,43,y+14,16,Ink,600);
            var t=T(p,e.Ativa?e.Estado():Tr("Remover da cópia"),163,y+14,15,e.Ativa?Ink:Dourado,600,455);
            t.TextAlignment=TextAlignment.Right;y+=62;
        }
        if(partida.MudouTracionador){
            Caixa(p,28,y,608,52,Bot,9);
            T(p,Tr("Tracionador de corda"),43,y+14,16,Ink,600);
            var t=T(p,partida.Tracionador?Tr("Incluir na cópia"):Tr("Remover da cópia"),289,y+14,15,partida.Tracionador?Verde:Dourado,600,329);
            t.TextAlignment=TextAlignment.Right;y+=62;
        }
        string detalhe=Tr("O instalador fará um backup antes de gravar. A partida de origem ficará intacta.");
        if(partida.Armas.Any(e=>e.Mudou&&!e.Ativa))detalhe+=Tr(" Cada arma retirada sai com sua munição e suas melhorias.");
        Texto(p,detalhe,28,y+9,600,14.5);
        string aviso=partida.Tracionador&&!partida.CordaAtiva?Tr("Para puxar objetos, ative o arco e marque Flechas com corda em Ajustar. A cópia incluirá apenas as mudanças acima."):
            partida.MudouTracionador?Tr("Os eventos da missão permanecem iguais. Se uma coleta travar, use a origem preservada ou crie uma cópia sem o tracionador antes da cena."):
            Tr("Algumas cenas dependem do histórico da missão. Mudar o inventário pode não reativar uma cena que já passou.");
        var arco=partida.Armas[0];
        if(arco.Ativa&&arco.Composto&&arco.Mudou&&(arco.Itens[3]||arco.Itens[9])&&
           !(partida.Tracionador&&!partida.CordaAtiva))
            aviso=Tr("O arco do Jonah mantém as opções marcadas. O jogo pode limitar o peso estabilizador e as flechas explosivas ao modelo de competição.");
        Texto(p,aviso,28,y+72,600,14,Dourado);
        Acoes(p,Tr("Confirmar e criar"),Gravar,Tr("Voltar"));
    }
    void Gravar(){
#if ENSAIO
        Campanha.Ver(previa&&disco.Raiz.StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase),"Ensaio fora da pasta isolada");
#else
        if(previa)throw new InvalidOperationException(Tr("Modo de prévia sem gravação de campanha."));
#endif
        aceitar.IsEnabled=false;
        try{
            int destino=alvo;
            disco.Criar(fonte,partida,destino);Fechar();Recarregar(destino);
            var p=Modal(Tr("Cópia criada no slot ")+destino,620,336);
            Texto(p,Tr("Abra o Tomb Raider e escolha o slot ")+destino+Tr(" na lista de partidas salvas. O botão Continuar pode abrir outro slot."),28,80,560,16,Ink);
            Texto(p,Tr("O original foi preservado. As cópias de segurança estão em"),28,153,560,14);
            Texto(p,disco.Backup,28,179,560,14,Verde);
            Acoes(p,Tr("Concluir"),Fechar,null);
            Acao(p,Tr("Abrir backups"),28,263,175,45,VerBackups);
        }catch(Exception ex){
            var p=Modal(Tr("Gravação não confirmada"),629,323);
            Texto(p,Erro(ex),28,77,570,15,Ink);
            Texto(p,Tr("Confira os slots e atualize a lista antes de tentar outra vez."),28,195,567,14,Dourado);
            Acoes(p,Tr("Entendi"),Fechar,null);
        }
    }
    void VerBackups(){
        try{
            if(disco!=null&&Directory.Exists(disco.Backup))Process.Start(new ProcessStartInfo(disco.Backup){UseShellExecute=true});
        }catch(Exception e){MessageBox.Show(Erro(e),Tr("Backups"));}
    }
    void Ajuda(){
        var p=Modal(Tr("Como editar sua campanha"),706,680);
        void Passo(int n,int y,string titulo,string s){
            Caixa(p,28,y,32,32,Leve,9);T(p,n.ToString(),40,y+5,15,Verde,700);
            T(p,titulo,77,y+2,17,Ink,600);
            Texto(p,s,77,y+32,592,14.5);
        }
        Passo(1,84,Tr("Confirme as pastas e escolha a partida"),Tr("Em Pastas, indique a instalação e o perfil de saves. Feche o jogo e confira o slot de origem. O instalador faz backup e grava em uma vaga livre."));
        Passo(2,190,Tr("Escolha os modelos e as melhorias"),Tr("Use Aplicar arco do Jonah + Magnum para marcar os dois com 10/10. Para mudar só o arco, escolha Composto e Todas. A opção Todas da pistola seleciona a Magnum."));
        Passo(3,298,Tr("Inclua ou retire o tracionador de corda"),Tr("O interruptor do tracionador é independente do arco. Se precisar das flechas com corda, selecione Ajustar no cartão do arco e marque a opção correspondente."));
        Passo(4,406,Tr("Crie a cópia e carregue o novo slot"),Tr("Confira o resumo e confirme. Feche o Arsenal, abra o jogo e carregue a cópia na lista de partidas. Ao editar de novo, escolha o save em que avançou."));
        Caixa(p,28,514,650,72,"#1D302F",10);
        Texto(p,Tr("Antecipar um item pode afetar uma cena de coleta. Se isso acontecer, escolha uma partida anterior e crie uma cópia sem aquele item."),45,528,620,14,Verde);
        Acoes(p,Tr("Entendi"),Fechar,null);
        Acao(p,Tr("Abrir backups"),28,607,157,45,VerBackups).IsEnabled=disco!=null&&Directory.Exists(disco.Backup);
    }

#if ENSAIO
    // Apenas na compilação de testes, com todos os destinos isolados.
    void VerInterface(){
        string pasta=System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory,"..","teste"));
        if(!previa||!File.Exists(System.IO.Path.Combine(pasta,"Testes.csproj")))throw new InvalidOperationException("Pasta de testes ausente.");
        pasta=System.IO.Path.Combine(pasta,Codigo);
        Directory.CreateDirectory(pasta);
        void Capturar(string nome){
            raiz.Measure(new Size(L,H));raiz.Arrange(new Rect(0,0,L,H));raiz.UpdateLayout();
            var bitmap=new RenderTargetBitmap(L,H,96,96,PixelFormats.Pbgra32);bitmap.Render(raiz);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
            using var file=File.Create(System.IO.Path.Combine(pasta,nome+".png"));png.Save(file);
        }
        void Clicar(Button b){
            if(b==null)throw new Exception("Botão não encontrado em "+Codigo);
            raiz.Measure(new Size(L,H));raiz.Arrange(new Rect(0,0,L,H));raiz.UpdateLayout();
            string rotulo=AutomationProperties.GetName(b);
            Campanha.Ver(b.IsEnabled,"Botão indisponível: "+rotulo);
            var ponto=b.TranslatePoint(new Point(b.ActualWidth/2,b.ActualHeight/2),raiz);
            // Renderização fora da tela. Exclua os visuais recolhidos do teste de ponteiro.
            DependencyObject controle=null;
            VisualTreeHelper.HitTest(raiz,
                obj=>obj is UIElement v&&(v.Visibility!=Visibility.Visible||!v.IsHitTestVisible)
                    ?HitTestFilterBehavior.ContinueSkipSelfAndChildren:HitTestFilterBehavior.Continue,
                hit=>{controle=hit.VisualHit;return HitTestResultBehavior.Stop;},new PointHitTestParameters(ponto));
            var lido=controle?.GetType().Name??"sem alvo";
            while(controle!=null&&controle!=b)controle=VisualTreeHelper.GetParent(controle);
            Campanha.Ver(controle==b,"Botão encoberto: "+rotulo+" por "+lido+" em "+ponto);
            b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        Button Achar(DependencyObject este,string nome){
            if(este is Button b&&AutomationProperties.GetName(b).StartsWith(nome,StringComparison.Ordinal))return b;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(este);i++){
                var r=Achar(VisualTreeHelper.GetChild(este,i),nome);
                if(r!=null)return r;
            }
            return null;
        }
        string aviso=null;
        Campanha.Ver(!PodeIniciar(true,m=>aviso=m)&&aviso!=null&&aviso.Contains("Tomb Raider"),"O jogo aberto deveria bloquear o editor");
        Campanha.Ver(PodeIniciar(false,m=>throw new Exception(m)),"Não iniciou com o jogo fechado");
        var inicial=Numero;
        Campanha.Ver(LerIdioma(arquivoIdioma,"fr")=="en"&&LerIdioma(arquivoIdioma,"es")=="es","Falha na preferência padrão");
        Capturar("Pastas");
        campoJogo.Text=caso.Jogo;
        Clicar(escolherIdioma);Clicar(opcoesIdioma[(inicial+1)%3]);
        Campanha.Ver(campoJogo.Text==caso.Jogo&&LerIdioma(arquivoIdioma)==Codigo&&Numero!=inicial&&!File.Exists(config),"Troca durante configuração");
        Clicar(escolherIdioma);Clicar(opcoesIdioma[inicial]);
        campoJogo.Text="";
        Campanha.Ver(Numero==inicial&&LerIdioma(arquivoIdioma)==Codigo,"Idioma inicial não restaurado");
        Clicar(salvarPastas);
        Campanha.Ver(disco==null&&!File.Exists(config)&&msgLocal.Text.Length>0,"Campos vazios aceitos");
        campoJogo.Text=caso.Jogo;campoPerfil.Text=caso.Saves;
        Clicar(salvarPastas);
        Campanha.Ver(disco!=null&&Locais.Ler(config)?.Saves==caso.Saves,"Configuração inicial não salva");
        Capturar("Painel");
        Clicar(escolherIdioma);Capturar("Idioma");
        EstadoJogo(true);Campanha.Ver(!bloqueio.IsEnabled,"Modal disponível durante jogo");
        EstadoJogo(false);Campanha.Ver(!tela.IsEnabled&&bloqueio.IsEnabled,"Modal não restaurado");
        cancelar();
        EstadoJogo(true);Campanha.Ver(aberto&&!btnCriar.IsEnabled&&!tela.IsEnabled&&!bloqueio.IsEnabled&&pausa.Visibility==Visibility.Visible,"Bloqueio durante partida");
        Capturar("Pausa");EstadoJogo(false);
        Campanha.Ver(tela.IsEnabled&&!aberto,"Edição não reativada");
        Clicar(Achar(tela,Tr("Pastas")));
        campoJogo.Text=caso.Saves;
        Clicar(salvarPastas);
        Campanha.Ver(Locais.Ler(config).Jogo==caso.Jogo&&msgLocal.Text.Length>0,"Jogo inválido aceito");
        Clicar(Achar(bloqueio,Tr("Cancelar")));
        Clicar(Achar(tela,Tr("Pastas")));
        Campanha.Ver(campoJogo.Text==caso.Jogo&&campoPerfil.Text==caso.Saves,"Cancelamento falhou");
        Clicar(salvarPastas);
        if(partida==null)throw new Exception(erro);
        Clicar(botaoConjunto);
        Campanha.Ver(partida.CombinacaoAplicada,"O atalho não aplicou os dois modelos");
        Capturar("Composto-e-Magnum");
        var partidaAntes=partida;
        var alteracao=partida.Gerar();
        EstadoJogo(true); Campanha.Ver(!btnCriar.IsEnabled,"Botão disponível durante jogo");
        EstadoJogo(false);Campanha.Ver(partida.Gerar().SequenceEqual(alteracao),"Perdeu seleção durante pausa");
        foreach(var escolha in new[]{(inicial+1)%3,(inicial+2)%3,inicial}){
            Clicar(escolherIdioma);Clicar(opcoesIdioma[escolha]);
            Campanha.Ver(Numero==escolha&&partidaAntes==partida&&partida.Gerar().SequenceEqual(alteracao),"Mudança de idioma interferiu na cópia");
            Campanha.Ver(partida.Progresso.Contains(Codigo=="en"?".":","),"Formato de progresso");
            Campanha.Ver(partida.Armas[0].Cat.Nome==new[]{"Arco","Bow","Arco"}[escolha],"Idioma da categoria");
        }
        if(partida.Editada){Revisar();Capturar("Resumo");Fechar();}
        Clicar(Achar(tela,Categoria.Todas[1].Nome+", "+Categoria.Todas[1].Niveis[1]));
        Clicar(Achar(tela,Categoria.Todas[1].Nome+", "+Tr("Todas")));
        Campanha.Ver(partida.CombinacaoAplicada,"Todas não restaurou a Magnum");
        Clicar(Achar(tela,Categoria.Todas[0].Nome+", "+Categoria.Todas[0].Niveis[3]));
        Clicar(Achar(tela,Categoria.Todas[0].Nome+", "+Categoria.Todas[0].Niveis[2]));
        Campanha.Ver(partida.CombinacaoAplicada,"A troca de modelo perdeu melhorias");
        Clicar(Achar(tela,Categoria.Todas[0].Nome+", "+Tr("Nenhuma")));
        Clicar(Achar(tela,Categoria.Todas[0].Nome+", "+Tr("Todas")));
        Clicar(personalizar[0]);Clicar(opcionais[9]);Clicar(opcionais[9]);Capturar("Opcoes-do-arco");Clicar(aceitar);
        Campanha.Ver(partida.CombinacaoAplicada,"Ajustar perdeu o modelo do Jonah");
        Clicar(botaoTracionador);Campanha.Ver(partida.MudouTracionador,"O interruptor do tracionador não respondeu");
        Clicar(botaoConjunto);Campanha.Ver(partida.MudouTracionador,"O atalho mexeu no tracionador");
        Clicar(Achar(tela,Tr("Desfazer alterações")));
        Campanha.Ver(!partida.Editada,"Desfazer deixou alterações pendentes");
        for(int k=0;k<4;k++){
            var antes=partida.Armas[k].Ativa;
            Clicar(ligar[k]);Campanha.Ver(antes!=partida.Armas[k].Ativa,"Interruptor sem resposta");
            Clicar(ligar[k]);Campanha.Ver(!partida.Editada,"Interruptor não restaurou a versão anterior");
        }
        Clicar(ligar[3]);Capturar("Sem-escopeta");if(!aberto)Clicar(btnCriar);else Revisar();Capturar("Conferencia");Fechar();
        Clicar(ligar[3]);if(!partida.Armas[3].Ativa)Clicar(ligar[3]);
        Clicar(personalizar[3]);Clicar(opcionais[6]);Capturar("Melhorias");Clicar(aceitar);
        Campanha.Ver(partida.Editada,"Personalização descartada");
        Clicar(Achar(tela,Tr("Desfazer alterações")));
        for(int k=0;k<4;k++){
            var a=partida.Armas[k];var cat=a.Cat;
            if(!a.Ativa)Clicar(ligar[k]);
            void Opt(string nome)=>Clicar(Achar(tela,cat.Nome+", "+nome));
            Opt(Tr("Nenhuma"));
            foreach(var nv in cat.Niveis){
                Opt(nv);Campanha.Ver(a.Total==0&&a.Modelo==Array.IndexOf(cat.Niveis,nv)+1,"Versão errada");
            }
            Opt(Tr("Todas"));Campanha.Ver(a.Total==a.Itens.Length&&a.Modelo==cat.Ultimo,"Todas");
            Opt(Tr("Do save"));Campanha.Ver(a.Itens.SequenceEqual(a.Antes),"Do save");
            Opt(Tr("Ajustar"));Clicar(opcionais[0]);cancelar();Campanha.Ver(a.Itens.SequenceEqual(a.Antes),"Cancelar");
            Opt("Base");Opt(Tr("Nenhuma"));
        }
        Revisar();Capturar("Quatro");Fechar();
        Clicar(Achar(tela,Tr("Desfazer alterações")));
        Clicar(Achar(tela,Tr("Como usar")));Capturar("Ajuda");Fechar();
        Clicar(Achar(tela,Tr("Origem, ")));Capturar("Origem");Fechar();
        Clicar(Achar(tela,Tr("Destino, ")));Capturar("Destino");
        Clicar(Achar(bloqueio,Tr("Próxima")));Clicar(Achar(bloqueio,Tr("Anterior")));Fechar();
#if ENSAIO
        var posicao=fonte.Numero;
        Campanha.Ver(posicao==2,"Origem de teste incorreta");
        if(aberto)Campanha.Ver(!btnCriar.IsEnabled,"Gravação indevida com jogo aberto");
        var tracaoAntes=partida.Tracionador;
        Clicar(botaoConjunto);
        int destinoTeste=alvo;
        if(aberto){
            Campanha.Ver(!btnCriar.IsEnabled,"O jogo aberto não bloqueou a gravação");
            Revisar();
        }else Clicar(btnCriar);
        Clicar(aceitar);
        Campanha.Ver(fonte.Numero==destinoTeste&&partida.Tracionador==tracaoAntes&&partida.CombinacaoAplicada,
            "A cópia não manteve os dois modelos e o tracionador");
        Clicar(Achar(bloqueio,Tr("Concluir")));
        Recarregar(posicao);
        if(!aberto){
            var origem=fonte.Ler();int primeiro=alvo;
            Clicar(ligar[3]);Clicar(btnCriar);Clicar(aceitar);
            Capturar("Sucesso");
            Campanha.Ver(fonte.Numero==primeiro&&!partida.Armas[3].Ativa,"Cópia sem escopeta não foi carregada");
            Clicar(Achar(bloqueio,Tr("Concluir")));
            int segundo=alvo;
            Clicar(ligar[3]);Clicar(Achar(tela,Categoria.Todas[3].Nome+", "+Tr("Todas")));Clicar(btnCriar);Clicar(aceitar);
            Campanha.Ver(fonte.Numero==segundo&&partida.Armas[3].Ativa&&partida.Armas[3].Total==9,"Reativação não foi aplicada");
            Campanha.Ver(File.ReadAllBytes(disco.Slot(posicao)).SequenceEqual(origem),"Origem alterada");
            Clicar(Achar(bloqueio,Tr("Concluir")));
        }
#endif
        var art=new Canvas{Background=Cor(Fundo),Width=64,Height=64};Marca(art,8,7);
        art.Measure(new Size(64,64));art.Arrange(new Rect(0,0,64,64));art.UpdateLayout();
        var img=new RenderTargetBitmap(256,256,384,384,PixelFormats.Pbgra32);img.Render(art);
        var cod=new PngBitmapEncoder();cod.Frames.Add(BitmapFrame.Create(img));
        using var data=new MemoryStream();cod.Save(data);
        using var ico=new BinaryWriter(File.Create(System.IO.Path.Combine(pasta,"arsenal.ico")));
        ico.Write((short)0);ico.Write((short)1);ico.Write((short)1);ico.Write(0);
        ico.Write((short)1);ico.Write((short)32);ico.Write((int)data.Length);ico.Write(22);ico.Write(data.ToArray());
    }
#endif
}
}
