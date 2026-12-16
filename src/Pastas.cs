using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Input;
using Microsoft.Win32;

namespace Arsenal {
public sealed partial class Painel {
    const string IconePasta="M2,6 Q2,4 4,4 L9,4 12,7 20,7 Q22,7 22,9 L22,18 Q22,20 20,20 L4,20 Q2,20 2,18 Z M2,10 L22,10";
    Descoberta achados;
    TextBox campoJogo,campoPerfil;
    Button salvarPastas;
    TextBlock msgLocal,dicaJogo,dicaPerfil;
    Locais proposta;
    string alertaInicial="";
#if ENSAIO
    Locais caso;
#endif
    void InicializarPastas(){
        proposta=Locais.Ler(config);
        if(proposta!=null){
            try{disco=new Arquivos(Locais.Validar(proposta.Jogo,proposta.Saves),baseBackup);return;}
            catch(Exception){alertaInicial=Tr("Uma das pastas salvas está indisponível. Confira os dois caminhos.");}
        }
        achados=Descoberta.Procurar(proposta?.Jogo);
        if(proposta==null)proposta=new Locais{
            Jogo=achados.Jogos.Count==1?achados.Jogos[0]:"",
            Saves=achados.Perfis.Count==1?achados.Perfis[0]:""
        };
    }
    void TelaInicial(){
        var pagina=Por(tela,new Canvas(),30,110,1000,650);
        Caixa(pagina,0,0,1000,650,Pain,18,Linha);
        Caixa(pagina,33,33,52,52,Leve,13);
        Desenho(pagina,IconePasta,47,47,Verde,1.9);
        T(pagina,Tr("Configurar pastas"),103,25,26,Ink,650);
        T(pagina,Tr("Confirme a instalação e o perfil de campanha para começar."),104,64,15,Cinza);
        Formulario(pagina,118);
        Desenho(tela,Escudo,35,782,Cinza,1.5);
        T(tela,Tr("Os caminhos ficam salvos neste usuário do Windows. Você pode alterá-los no botão Pastas."),71,784,14,Cinza);
    }
    void AbrirPastas(){
        proposta=new Locais{Jogo=disco.Jogo,Saves=disco.Raiz};
        alertaInicial="";
        achados=Descoberta.Procurar(disco.Jogo);
        MostrarPastas();
    }
    void MostrarPastas(){
        Fechar();
        if(disco==null){Construir();return;}
        var p=Modal(Tr("Pastas do jogo e da campanha"),942,614);
        Formulario(p,84);
    }
    void Rascunho(){
        proposta=new Locais{Jogo=campoJogo.Text,Saves=campoPerfil.Text};
    }
    void Formulario(Canvas p,int y){
        int w=(int)p.Width;
        TextBox Campo(int topo,bool jogo){
            T(p,jogo?Tr("1     Pasta do jogo"):Tr("2     Pasta dos saves"),34,topo,17,Ink,600);
            var fundo=Caixa(p,34,topo+37,w-222,52,Fundo,9,"#3B515D");
            var txt=Por(p,new TextBox{Background=Cor(Fundo),Foreground=Cor(Ink),FontFamily=FonteUI,FontSize=15,
                BorderThickness=new Thickness(0),Padding=new Thickness(0),CaretBrush=Cor(Verde),
                VerticalContentAlignment=VerticalAlignment.Center,SelectionBrush=Cor("#357365"),FocusVisualStyle=null,
                Text=jogo?proposta.Jogo:proposta.Saves,MaxLength=32760},48,topo+42,w-250,42);
            AutomationProperties.SetName(txt,jogo?Tr("Pasta do jogo"):Tr("Pasta dos saves"));
            txt.GotKeyboardFocus+=(o,e)=>fundo.BorderBrush=Cor(Verde);
            txt.LostKeyboardFocus+=(o,e)=>fundo.BorderBrush=Cor("#3B515D");
            txt.TextChanged+=(o,e)=>{msgLocal.Text="";Informar();};
            var ic=new Canvas{Width=111,Height=32};
            Desenho(ic,IconePasta,1,4,Verde,1.65);T(ic,Tr("Procurar…"),34,5,14,Ink,600);
            Acao(p,jogo?Tr("Procurar pasta do jogo"):Tr("Procurar pasta dos saves"),w-176,topo+37,142,52,
                ()=>ProcurarPasta(jogo),Bot,Ink,14,9,"#3B515D",ic);
            var d=T(p,"",35,topo+98,14,Cinza,400,w-67);
            if(jogo)dicaJogo=d;else dicaPerfil=d;
            return txt;
        }
        campoJogo=Campo(y,true);
        Caixa(p,34,y+142,w-68,1,Linha,0);
        campoPerfil=Campo(y+165,false);
        Caixa(p,34,y+314,w-68,83,"#0F1C22",10,Linha);
        Desenho(p,Atualizar,50,y+343,Verde,1.7);
        T(p,Tr("Detecção automática"),89,y+328,15,Ink,600);
        T(p,Tr("Selecione uma das pastas encontradas neste PC."),89,y+354,13.5,Cinza,400,w-506);
        var jogos=Acao(p,Tr("Jogos"),w-398,y+333,164,44,()=>ListaPastas(true),Bot,Ink,14,9,Linha);
        var perfis=Acao(p,Tr("Perfis"),w-222,y+333,170,44,()=>ListaPastas(false),Bot,Ink,14,9,Linha);
        void Totais(){
            jogos.Content=Rotulo(Tr("Jogos  ·  ")+achados.Jogos.Count,14,Ink,600);
            perfis.Content=Rotulo(Tr("Perfis  ·  ")+achados.Perfis.Count,14,Ink,600);
        }
        Totais();
        campoJogo.LostKeyboardFocus+=(o,e)=>{achados.Relacionados(campoJogo.Text);Totais();};
        msgLocal=Texto(p,alertaInicial,35,y+412,w-70,14,Dourado);
        if(disco!=null)Acao(p,Tr("Cancelar"),w-407,y+457,136,48,Fechar,Bot,Ink,14,10,Linha);
        T(p,Tr("A pasta do jogo fica intacta."),34,y+471,14,Cinza);
        salvarPastas=Acao(p,disco==null?Tr("Salvar e continuar"):Tr("Salvar pastas"),w-257,y+457,223,48,AplicarPastas,Verde,Escuro,15,10);
        Informar();
    }
    void Informar(){
        void Ajuda(TextBox campo,TextBlock dica,bool jogo){
            string info=jogo?Tr("Selecione a pasta que contém TombRaider.exe e bigfile.000.tiger."):
                Tr(@"Na Steam, procure em userdata\<conta>\203160\remote. A pasta deve conter profile.dat e uma partida salva.");
            bool vazio=string.IsNullOrWhiteSpace(campo.Text);
            bool ok=false;
            if(!vazio){
                try{
                    string dir=Locais.Caminho(campo.Text);
                    if(jogo){
                        ok=Locais.JogoValido(dir);
                        info=ok?Tr("Tomb Raider 2013 localizado."):Tr("Verifique o caminho. A pasta deve conter TombRaider.exe e bigfile.000.tiger.");
                    }else{
                        var itens=Locais.ArquivosDoPerfil(dir);
                        ok=itens.Length>0;
                        info=ok?(itens.Length==1?Tr("1 arquivo de campanha"):itens.Length+Tr(" arquivos de campanha"))+
                            Tr("   ·   Mais recente em ")+File.GetLastWriteTime(itens[0]).ToString(Tr("dd/MM/yyyy 'às' HH:mm")):
                            Tr("Essa pasta precisa ter profile.dat e pelo menos uma partida salva.");
                    }
                }catch(Exception){info=Tr("Não foi possível acessar o caminho informado.");}
            }else if(!jogo&&achados.Perfis.Count>1)info=Tr("Há vários perfis. Clique em Perfis e escolha a conta correta.");
            dica.Text=info;dica.Foreground=Cor(vazio?Cinza:ok?Verde:Dourado);
            campo.ToolTip=campo.Text;
        }
        Ajuda(campoJogo,dicaJogo,true);Ajuda(campoPerfil,dicaPerfil,false);
    }
    void ProcurarPasta(bool jogo){
        try{
            var alvo=jogo?campoJogo:campoPerfil;
            var janela=new OpenFolderDialog{Title=jogo?Tr("Selecione a pasta que contém TombRaider.exe"):Tr("Selecione a pasta do perfil com os saves .dat"),Multiselect=false};
            if(Directory.Exists(alvo.Text))janela.InitialDirectory=alvo.Text;
            if(janela.ShowDialog(this)!=true)return;
            alvo.Text=janela.FolderName;
            if(jogo){
                Rascunho();achados=Descoberta.Procurar(proposta.Jogo);
                if(string.IsNullOrWhiteSpace(proposta.Saves)&&achados.Perfis.Count==1)proposta.Saves=achados.Perfis[0];
                alertaInicial="";MostrarPastas();
            }
        }catch(Exception){msgLocal.Text=Tr("Não foi possível abrir o seletor. Cole o caminho diretamente no campo.");}
    }
    void ListaPastas(bool jogo,int pagina=0){
        Rascunho();
        if(pagina==0)achados=Descoberta.Procurar(proposta.Jogo);
        var lista=jogo?achados.Jogos:achados.Perfis;
        if(lista.Count==0){
            alertaInicial=jogo?Tr("Nenhum jogo detectado. Use Procurar para selecionar a pasta da instalação."):Tr("Nenhum perfil detectado. Use Procurar e selecione a pasta das partidas.");
            MostrarPastas();return;
        }
        alertaInicial="";
        int inicio=pagina*5,n=Math.Min(lista.Count-inicio,5);
        var p=Modal(jogo?Tr("Instalações encontradas"):Tr("Perfis encontrados"),920,174+n*88,MostrarPastas);
        T(p,jogo?Tr("Clique na instalação que você usa."):Tr("Confira o caminho e a data para escolher a conta correta."),29,66,14,Cinza);
        for(int i=0;i<n;i++){
            string caminho=lista[inicio+i],detalhe="Tomb Raider 2013";
            if(!jogo){
                try{
                    var arqs=Locais.ArquivosDoPerfil(caminho);
                    detalhe=(arqs.Length==1?Tr("1 arquivo"):arqs.Length+Tr(" arquivos"))+"   ·   "+File.GetLastWriteTime(arqs[0]).ToString(Tr("dd/MM/yyyy  HH:mm"));
                }catch(Exception){detalhe=Tr("Atualize a lista");}
            }
            var item=new Canvas{Width=858,Height=76};
            T(item,detalhe,16,11,14,Verde,600,825);
            T(item,caminho,16,37,14,Ink,400,825);
            Acao(p,caminho,30,105+i*88,860,76,()=>{
                if(jogo){proposta.Jogo=caminho;achados.Relacionados(caminho);}
                else proposta.Saves=caminho;
                MostrarPastas();
            },Bot,Ink,14,9,Linha,item,caminho);
        }
        if(pagina>0)Acao(p,Tr("Anterior"),30,p.Height-60,140,38,()=>ListaPastas(jogo,pagina-1));
        if(inicio+n<lista.Count)Acao(p,Tr("Próxima"),750,p.Height-60,140,38,()=>ListaPastas(jogo,pagina+1));
    }
    void AplicarPastas(){
        Rascunho();
        try{
            var l=Locais.Validar(proposta.Jogo,proposta.Saves);
            bool mesmo=disco!=null&&Locais.Igual.Equals(l.Saves,disco.Raiz);
            void GravarPastas(){
                try{
                    var novo=new Arquivos(l,baseBackup);
                    l.Guardar(config);
                    disco=novo;proposta=l;alertaInicial="";Fechar();
                    if(mesmo&&partida!=null)Construir();
                    else Recarregar();
                }catch(Exception e){alertaInicial=Tr("Não foi possível salvar as pastas. ")+Erro(e);MostrarPastas();}
            }
            if(!mesmo&&partida?.Editada==true){
                var p=Modal(Tr("Trocar a pasta de saves?"),610,255,MostrarPastas);
                Texto(p,Tr("A seleção atual será descartada ao carregar o outro perfil. As partidas no disco permanecem intactas."),28,78,550);
                Acoes(p,Tr("Trocar perfil"),GravarPastas,Tr("Voltar"));
            }else GravarPastas();
        }catch(Exception e){msgLocal.Text=Erro(e);}
    }
    void Importar(){
        try{
            var dlg=new OpenFileDialog{Title=Tr("Escolher uma partida de origem"),Filter=Tr("Partida de Tomb Raider (*.dat)|*.dat"),CheckFileExists=true};
            if(dlg.ShowDialog(this)!=true)return;
            var f=new Fonte{Caminho=dlg.FileName,Quando=File.GetLastWriteTime(dlg.FileName)};
            _=new Campanha(f.Ler());Escolher(f);
        }catch(Exception e){
            var p=Modal(Tr("Partida incompatível"),610,245);
            Texto(p,Erro(e),28,78,554);Acoes(p,Tr("Entendi"),Fechar,null);
        }
    }
}
}
