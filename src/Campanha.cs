using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Globalization;
using System.Text;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;

namespace Arsenal {
internal sealed class Categoria {
    readonly string nomePt;
    readonly string[][] modelosPorIdioma,niveisPorIdioma,nomesPorIdioma;
    public string Nome=>Tr(nomePt);
    public string[] Modelos=>modelosPorIdioma[Numero];
    public string[] Niveis=>niveisPorIdioma[Numero];
    public string[] Nomes=>nomesPorIdioma[Numero];
    public uint[] Ids; public uint Reserva,Inicial; public int Inicio; public int[] Minimo;
    public int Fim {get{return Inicio+Nomes.Length;}}
    public int Ultimo {get{return Ids.Length;}}
    public Categoria(string nome,string modelos,string niveis,uint[] ids,uint r,uint ini,int inicio,string nomes,string min){
        nomePt=nome; modelosPorIdioma=Variantes(modelos); niveisPorIdioma=Variantes(niveis); Ids=ids;Reserva=r;Inicial=ini;Inicio=inicio;
        nomesPorIdioma=Variantes(nomes); Minimo=min.Select(x=>x-'0').ToArray();
        if(Niveis.Length!=Ultimo||Modelos.Length!=Ultimo||Nomes.Length!=Minimo.Length)throw new InvalidDataException(nome);
    }
    public static readonly Categoria[] Todas={
        new Categoria("Arco","Longo improvisado|Recurvo|Composto do Jonah|Competição","Base|Recurvo|Composto|Competição",
            new uint[]{15,66,275,276},0x8863ba99,30,0,
            "Flechas com napalm|Flechas penetrantes|Anel de gatilho|Peso estabilizador|Corda enrolada|Corda trançada|Corpo reforçado|Flechas com corda|Flechas flamejantes|Flechas explosivas","3424131114"),
        new Categoria("Pistola","Semiautomática|Tática|Magnum","Base|Tática|Magnum",
            new uint[]{247,67,277},0xb62b6e6c,75,10,
            "Freio do bocal|Câmara ventilada|Tiro rápido|Carregador melhorado|Empunhadura ergonômica|Pente estendido|Pente de alta capacidade|Cano polido|Rajada de tiros|Silenciador","1112213312"),
        new Categoria("Fuzil","Rifle da II Guerra|Rifle de assalto|Rifle militar","Base|Assalto|Completo",
            new uint[]{248,272,70},0x5c522579,115,20,
            "Lançador de granadas|Freio do bocal|Abertura de ejeção polida|Pente duplo|Coronha acolchoada|Pente de alta capacidade|Cano reforçado|Cano de alta precisão|Mira telescópica|Silenciador|Granadas fragmentáveis","11111123332"),
        new Categoria("Escopeta","Trincheira|Recarga ativa|Combate","Base|Recarga ativa|Completa",
            new uint[]{68,273,274},0xa230e397,20,31,
            "Ferrolho polido|Cartuchos em pente|Empunhadura acolchoada|Culatra modificada|Cano reforçado|Carregador de tambor|Coronha protegida|Disparo concentrado|Cartuchos incendiários","121313212")
    };
    public static readonly Dictionary<int,int> Requisitos=new Dictionary<int,int>{
        {0,8},{3,5},{5,6},{16,15},{17,10},{27,26},{30,20},{34,35},{36,32},{37,33}
    };
}
internal sealed class Escolha {
    public Categoria Cat;
    public int Original,Modelo; public bool Ativa;
    public bool Arco=>Cat==Categoria.Todas[0];
    public bool Composto=>Arco&&Modelo==3;
    public bool[] Antes,Itens;
    public int Nivel {get{return Ativa?Modelo:0;}}
    public int Total {get{return Itens.Count(x=>x);}}
    public bool Mudou {get{return Nivel!=Original || (Ativa&&!Antes.SequenceEqual(Itens));}}
    public string Versao {get{return Cat.Modelos[Modelo-1];}}
    public Escolha(Categoria cat,int nivel,bool[] bits){
        Cat=cat;Original=nivel;Antes=bits;Restaurar();
    }
    public void Restaurar(){
        Ativa=Original>0;Modelo=Math.Max(1,Original);Itens=(bool[])Antes.Clone();
    }
    public Escolha Copia(){var e=(Escolha)MemberwiseClone();e.Itens=(bool[])Itens.Clone();return e;}
    public void NivelManual(int nivel){
        Modelo=nivel;
        // O arco composto admite a seleção completa neste editor, inclusive ao
        // vir do modelo de competição. O jogo decide quais efeitos aplicar.
        if(Composto)return;
        for(int n=0;n<Itens.Length;n++)if(Cat.Minimo[n]>nivel)Marcar(n,false);
    }
    public void Preset(int tipo){
        if(tipo==1){Itens=(bool[])Antes.Clone();if(!Composto&&Original>0&&Modelo<Original&&Total>0)Modelo=Original;return;}
        if(tipo==2)Modelo=Arco&&Modelo<Cat.Ultimo?3:Cat.Ultimo;
        for(int k=0;k<Itens.Length;++k)Itens[k]=tipo==2;
    }
    public void Marcar(int local,bool sim){
        Itens[local]=sim;int global=Cat.Inicio+local;
        if(sim){
            if(!Composto)Modelo=Math.Max(Modelo,Cat.Minimo[local]);int req;
            if(Categoria.Requisitos.TryGetValue(global,out req))Marcar(req-Cat.Inicio,true);
        }else{
            foreach(var kv in Categoria.Requisitos)if(kv.Value==global)Marcar(kv.Key-Cat.Inicio,false);
        }
    }
    public string Estado(){return !Ativa?Tr("Fora da cópia"):Versao+"   ·   "+Total+"/"+Itens.Length+Tr(" melhorias");}
}
internal sealed class Campanha {
    internal const int Tamanho=0x140028;
    const uint Especial=0xaa96c1d1;
    const uint IdTracionador=704;
    public readonly byte[] Dados,Original;
    public readonly int Bloco; public int Inicio{get{return Bloco-0xd5;}}
    public readonly string Mapa;
    readonly float percentual;
    public string Progresso=>percentual.ToString("F2",CultureInfo.CurrentCulture)+"%";
    public readonly Escolha[] Armas;
    public readonly bool TracionadorOriginal;
    public bool Tracionador;
    public bool MudouTracionador=>TracionadorOriginal!=Tracionador;
    public bool Editada=>MudouTracionador||Armas.Any(e=>e.Mudou);
    public bool CordaAtiva=>Armas[0].Ativa&&Armas[0].Itens[7];
    public bool CombinacaoAplicada=>Armas[0].Nivel==3&&Armas[1].Nivel==3&&
        Armas[0].Total==10&&Armas[1].Total==10;
    public void CompostoEMagnum(){
        foreach(var e in new[]{Armas[0],Armas[1]}){
            e.Ativa=true;
            e.NivelManual(3);
            e.Preset(2);
        }
        Ver(CombinacaoAplicada,Tr("A combinação de modelos não foi aplicada."));
    }
    public void Restaurar(){
        foreach(var e in Armas)e.Restaurar();
        Tracionador=TracionadorOriginal;
    }
    public static void Ver(bool ok,string texto){if(!ok)throw new InvalidDataException(texto);}
    internal static uint U(byte[] b,int p){return BitConverter.ToUInt32(b,p);}
    internal static int W(byte[] b,int p){return BitConverter.ToUInt16(b,p);}
    static void Gravar(byte[] b,int p,uint v){Buffer.BlockCopy(BitConverter.GetBytes(v),0,b,p,4);}
    static void Curto(byte[] b,int p,int v){Buffer.BlockCopy(BitConverter.GetBytes(checked((ushort)v)),0,b,p,2);}
    static uint Adler(byte[] b){
        uint a=1,d=0;
        for(int k=0;k<b.Length;){
            int fim=Math.Min(k+5552,b.Length);
            while(k<fim){a+=b[k++];d+=a;}
            a%=65521;d%=65521;
        }return (d<<16)|a;
    }
    static byte[] Abrir(byte[] raw){
        Ver(raw.Length>=64&&raw.Length<=2*Tamanho&&raw[0]==120&&(raw[0]*256+raw[1])%31==0&&(raw[1]&32)==0,Tr("Formato do save incompatível."));
        byte[] b=new byte[Tamanho];int n=raw.Length;
        using(var ms=new MemoryStream(raw,2,n-6,false))
        using(var z=new DeflateStream(ms,CompressionMode.Decompress)){
            int p=0;
            while(p<b.Length){int l=z.Read(b,p,b.Length-p);Ver(l>0,Tr("Save incompleto."));p+=l;}
            Ver(z.ReadByte()==-1,Tr("Tamanho de campanha inesperado."));
        }
        uint soma=(uint)raw[n-4]<<24|(uint)raw[n-3]<<16|(uint)raw[n-2]<<8|raw[n-1];
        Ver(Adler(b)==soma&&U(b,0x214c)==0x1f3607&&U(b,0x24c0)==1&&U(b,0x24c4)==18,Tr("Save corrompido ou incompatível."));
        return b;
    }
    static byte[] Fechar(byte[] b){
        using(var ms=new MemoryStream()){
            ms.WriteByte(120);ms.WriteByte(156);
            using(var z=new DeflateStream(ms,CompressionLevel.Optimal,true))z.Write(b,0,b.Length);
            uint a=Adler(b);for(int sh=24;sh>=0;sh-=8)ms.WriteByte((byte)(a>>sh));
            var raw=ms.ToArray();Ver(Abrir(raw).SequenceEqual(b),Tr("Falha na conferência da cópia."));return raw;
        }
    }
    static int Localizar(byte[] b){
        uint limite=U(b,0x2148);Ver(limite<=Tamanho-0x2148,Tr("Área de campanha inválida."));
        int achado=0;
        for(int p=0x9e24;p+0x230<=limite+0x2148;p+=4){
            if(b[p]!=15||U(b,p)!=0x8b0f||U(b,p+0x22c)!=0x14712||U(b,p-12)!=0x447a0000||
               U(b,p-8)!=0x447a0000||U(b,p+8)!=1||U(b,p+12)!=0)continue;
            Ver(achado==0,Tr("O save tem mais de um bloco de melhorias."));achado=p+0x120;
        }
        Ver(achado!=0,Tr("Melhorias não reconhecidas neste checkpoint."));
        for(int i=0;i<40;i++)Ver(b[achado-0xd5+i]<=1,Tr("Formato de melhoria desconhecido."));
        Ver(W(b,achado+0xfa)==W(b,achado+0xfc)+W(b,achado+0x102)+W(b,achado+0x104)&&
            W(b,achado+0xfa)<=64&&W(b,achado+0x104)<=38,Tr("Contadores de melhorias incompatíveis."));
        return achado;
    }
    sealed class Item {
        internal uint Id,Q;
        internal Item(uint id,uint q){Id=id;Q=q;}
    }
    static List<Item> Ler(byte[] b,bool inv){
        uint n=U(b,inv?0x24d8:0x2670);
        Ver(n<=(inv?50:64),Tr("Inventário incompatível."));
        var itens=new List<Item>();
        for(int i=0;i<n;i++){
            uint id=U(b,inv?0x24e0+i*4:0x2674+i*8);
            Ver(!itens.Any(a=>a.Id==id),Tr("Registro duplicado no save."));
            itens.Add(new Item(id,U(b,inv?0x25a8+4*i:0x2678+i*8)));
        }
        return itens;
    }
    static void Escrever(byte[] b,List<Item> itens,bool inv){
        int off=inv?0x24d8:0x2670;int antes=(int)U(b,off);
        Ver(itens.Count<=(inv?50:64),Tr("Não há espaço no inventário."));
        Gravar(b,off,(uint)itens.Count);
        var ord=itens.OrderBy(x=>x.Id%17).ToList();
        for(int i=0;i<Math.Max(antes,itens.Count);i++){
            Item x=i<ord.Count?ord[i]:new Item(0,0);
            Gravar(b,inv?0x24e0+i*4:0x2674+i*8,x.Id);
            Gravar(b,inv?0x25a8+i*4:0x2678+i*8,x.Q);
        }
    }
    static uint Capacidade(int i,byte[] b,int ini){
        if(i==0)return 1;
        if(i==1)return b[ini+16]!=0?12u:b[ini+15]!=0?10u:8u;
        if(i==2)return b[ini+25]!=0?45u:30u;
        return b[ini+36]!=0?12u:6u;
    }
    public Campanha(byte[] raw){
        Original=raw;Dados=Abrir(raw);Bloco=Localizar(Dados);
        float pct=BitConverter.ToSingle(Dados,0x140024);
        Ver(pct>=0&&pct<101,Tr("Progresso inválido."));
        percentual=pct;
        Mapa=Encoding.ASCII.GetString(Dados,0x215c,32).Split('\0')[0];
        var inv=Ler(Dados,true);Ler(Dados,false);
        Tracionador=TracionadorOriginal=inv.Any(t=>t.Id==IdTracionador);
        Ver(!inv.Any(x=>x.Id==1643),Tr("Inventário temporário. Escolha outro checkpoint."));
        Armas=Categoria.Todas.Select(c=>{
            var de=inv.Where(x=>c.Ids.Contains(x.Id)).ToList();
            Ver(de.Count<=1,Tr("Há duas versões da mesma arma no save."));
            return new Escolha(c,de.Count==0?0:Array.IndexOf(c.Ids,de[0].Id)+1,
                Enumerable.Range(c.Inicio,c.Nomes.Length).Select(k=>Dados[Inicio+k]!=0).ToArray());
        }).ToArray();
    }
    int Pagas(byte[] b){
        int n=0;
        for(int k=0;k<40;k++)if(k!=7&&k!=8&&k!=20&&b[Inicio+k]!=0)++n;
        return n;
    }
    public byte[] Gerar(){
        if(!Editada)return (byte[])Original.Clone();
        var b=(byte[])Dados.Clone();var inv=Ler(b,true);var recursos=Ler(b,false);
        uint ativo=U(b,0x24dc);bool mudouInv=false,mudouRes=false;
        for(int i=0;i<4;i++){
            var e=Armas[i];if(!e.Mudou)continue;
            var c=e.Cat;
            var item=inv.Find(x=>c.Ids.Contains(x.Id));
            var res=recursos.Find(x=>x.Id==c.Reserva);
            for(int k=0;k<e.Itens.Length;k++)b[Inicio+c.Inicio+k]=(byte)(e.Ativa&&e.Itens[k]?1:0);
            if(!e.Ativa){
                Ver(item!=null,Tr("A categoria já estava ausente."));
                if(ativo==item.Id)ativo=0;
                inv.Remove(item);mudouInv=true;
                if(res!=null){recursos.Remove(res);mudouRes=true;}
            }else{
                uint id=c.Ids[e.Modelo-1],cap=Capacidade(i,b,Inicio);
                if(item==null){
                    if(i==0&&!inv.Any(x=>x.Id==17))inv.Add(new Item(17,0));
                    inv.Add(new Item(id,cap));mudouInv=true;
                    if(res==null){recursos.Add(new Item(c.Reserva,c.Inicial));mudouRes=true;}
                }else{
                    if(ativo==item.Id)ativo=id;
                    if(item.Id!=id||item.Q>cap){item.Id=id;item.Q=Math.Min(item.Q,cap);mudouInv=true;}
                }
            }
            if(i==2){
                var esp=recursos.Find(x=>x.Id==Especial);
                if(!e.Ativa||b[Inicio+20]==0){
                    if(esp!=null&&(!e.Ativa||Dados[Inicio+20]!=0)){recursos.Remove(esp);mudouRes=true;}
                }else if(Dados[Inicio+20]==0||esp==null){
                    if(esp==null)recursos.Add(new Item(Especial,7));else esp.Q=Math.Max(esp.Q,7u);
                    mudouRes=true;
                }
            }
        }
        if(ativo==0&&mudouInv){
            var a=Armas.FirstOrDefault(e=>e.Ativa);
            if(a!=null)ativo=a.Cat.Ids[a.Modelo-1];
        }
        if(MudouTracionador){
            if(Tracionador)inv.Add(new Item(IdTracionador,0));
            else inv.RemoveAll(x=>x.Id==IdTracionador);
            mudouInv=true;
        }
        Gravar(b,0x24dc,ativo);
        if(mudouInv)Escrever(b,inv,true);
        if(mudouRes)Escrever(b,recursos,false);
        int inicial=Pagas(Dados),final=Pagas(b),pagas=W(Dados,Bloco+0x104);
        // Algumas instalações receberam duas melhorias gratuitas por DLC.
        int gratis=Math.Max(0,inicial+Dados[Inicio+41]-pagas);
        int desconto=0;
        if(Dados[Inicio+45]!=0){
            int concedidas=Math.Min(gratis,Dados[Inicio+18]+Dados[Inicio+19]);
            desconto=b[Inicio+18]+b[Inicio+19]-concedidas;
        }
        int novo=Math.Max(0,pagas+final-inicial-desconto);
        int total=W(b,Bloco+0xfa)+novo-pagas;
        Ver(novo<=38&&total<=64&&total>=0,Tr("O jogo não aceita essa quantidade de melhorias neste save."));
        Curto(b,Bloco+0xfa,total);Curto(b,Bloco+0x104,novo);
        Ver(Localizar(b)==Bloco,Tr("Bloco de melhorias alterado."));
        var lidos=Ler(b,true);var reservas=Ler(b,false);
        Ver(lidos.Any(x=>x.Id==IdTracionador)==Tracionador,Tr("O tracionador não foi confirmado."));
        if(MudouTracionador&&!Armas.Any(e=>e.Mudou)){
            Ver(lidos.Where(x=>x.Id!=IdTracionador).OrderBy(x=>x.Id).Select(x=>(x.Id,x.Q))
                .SequenceEqual(Ler(Dados,true).Where(x=>x.Id!=IdTracionador).OrderBy(x=>x.Id).Select(x=>(x.Id,x.Q))),
                Tr("O tracionador alterou outro item."));
            Ver(U(b,0x24dc)==U(Dados,0x24dc)&&Dados.AsSpan(0x2670).SequenceEqual(b.AsSpan(0x2670)),
                Tr("Mudança fora do inventário ao editar o tracionador."));
        }
        foreach(var e in Armas){
            var item=lidos.SingleOrDefault(x=>e.Cat.Ids.Contains(x.Id));
            Ver(e.Ativa?item!=null&&item.Id==e.Cat.Ids[e.Modelo-1]:item==null,Tr("A versão não foi confirmada."));
            if(e.Mudou&&!e.Ativa)Ver(!reservas.Any(x=>x.Id==e.Cat.Reserva),Tr("Reserva residual."));
            for(int i=0;i<e.Itens.Length;i++){
                int k=Inicio+e.Cat.Inicio+i;
                Ver(b[k]==(e.Mudou?(e.Ativa&&e.Itens[i]?1:0):Dados[k]),Tr("Melhoria divergente."));
            }
        }
        for(int i=0;i<Tamanho;i++)if(Dados[i]!=b[i])
            Ver((i>=0x24d8&&i<0x2874)||(i>=Inicio&&i<Inicio+40)||
                (i>=Bloco+0xfa&&i<Bloco+0xfc)||(i>=Bloco+0x104&&i<Bloco+0x106),Tr("Mudança fora do arsenal."));
        return Fechar(b);
    }
}
}
