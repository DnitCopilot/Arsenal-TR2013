using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Security.Cryptography;
namespace Arsenal {
internal class Fonte {
    public int Numero;public string Caminho;
    public string Nome=>Numero==0?Tr("Save externo"):Numero==100?Tr("Último acampamento"):Tr("Slot ")+Numero;
    public string Data=>Quando.ToString(Tr("dd/MM  ·  HH:mm"));
    public DateTime Quando;
    public override string ToString(){return Nome;}
    public byte[] Ler()=>Arquivos.Ler(Caminho);
}
internal sealed class Arquivos {
    public readonly string Jogo,Raiz,Backup;
    public Arquivos(Locais locais,string baseBackup){
        var cfg=Locais.Validar(locais.Jogo,locais.Saves,false);
        Jogo=cfg.Jogo;Raiz=cfg.Saves;
        Backup=Path.Combine(baseBackup,Hash(Encoding.UTF8.GetBytes(Raiz.ToUpperInvariant())));
#if ENSAIO
        Campanha.Ver(Raiz.StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase)&&
            Path.GetFullPath(Backup).StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase),"Pasta de teste fora da área isolada.");
#endif
    }
#if ENSAIO
    public static Locais Preparar(string root,string amostras){
        root=Path.GetFullPath(root);
        Campanha.Ver(root.StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase),"Pasta de teste inválida.");
        var cfg=new Locais{Jogo=Path.Combine(root,"Biblioteca de jogos","Tomb Raider"),Saves=Path.Combine(root,"storage")};
        Directory.CreateDirectory(cfg.Jogo);Directory.CreateDirectory(cfg.Saves);
        foreach(string n in new[]{"TombRaider.exe","bigfile.000.tiger"})
            File.WriteAllBytes(Path.Combine(cfg.Jogo,n),Array.Empty<byte>());
        foreach(string p in Directory.GetFiles(amostras,"*.dat"))
            File.Copy(p,Path.Combine(cfg.Saves,Path.GetFileName(p)));
        return cfg;
    }
#endif
    public static bool JogoAberto(){
        var ps=Process.GetProcessesByName("TombRaider");foreach(var p in ps)p.Dispose();return ps.Length>0;
    }
    public static byte[] Ler(string arq){
        var f=new FileInfo(arq);
        Campanha.Ver(f.Exists&&(f.Attributes&FileAttributes.ReparsePoint)==0&&f.Length>0&&f.Length<8*1024*1024,Tr("Arquivo indisponível. Atualize a lista de partidas."));
        using(var entrada=new FileStream(arq,FileMode.Open,FileAccess.Read,FileShare.Read))
        using(var ms=new MemoryStream()){entrada.CopyTo(ms);return ms.ToArray();}
    }
    public string Slot(int n){Campanha.Ver(n>0&&n<=99,Tr("Escolha um slot livre."));return Path.Combine(Raiz,"save"+n+".dat");}
    public List<int> Livres(){return Enumerable.Range(1,99).Where(n=>!File.Exists(Slot(n))&&!Directory.Exists(Slot(n))).ToList();}
    public List<Fonte> Fontes(){
        var lista=new List<Fonte>();
        for(int i=1;i<=100;i++){
            string p=i==100?Path.Combine(Raiz,"lastcamp.dat"):Slot(i);
            if(!File.Exists(p))continue;
            var data=File.GetLastWriteTime(p);
            lista.Add(new Fonte{Numero=i,Caminho=p,Quando=data});
        }
        lista=lista.OrderBy(f=>f.Numero==100).ThenByDescending(f=>f.Quando).ThenByDescending(f=>f.Numero).ToList();
        return lista;
    }
    static string Hash(byte[] dados){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(dados)).Replace("-","").Substring(0,20);
    }
    static void Novo(string path,byte[] bytes){
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                f.Write(bytes,0,bytes.Length);f.Flush(true);
            }
            Campanha.Ver(Ler(temp).SequenceEqual(bytes),Tr("Falha ao conferir a gravação."));
            File.Move(temp,path);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    void Fechado(){
#if ENSAIO
        Campanha.Ver(Raiz.StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase),"Teste em modo somente leitura.");
#else
        Campanha.Ver(!JogoAberto(),Tr("Feche o Tomb Raider antes de criar a cópia."));
#endif
        Locais.Validar(Jogo,Raiz,false);
    }
    public string Criar(Fonte f,Campanha c,int n){
        Fechado();
        if(f.Numero!=0)Campanha.Ver(Locais.Igual.Equals(Path.GetDirectoryName(f.Caminho),Raiz),Tr("A origem pertence a outro perfil. Recarregue as partidas."));
        Campanha.Ver(Directory.Exists(Raiz)&&File.Exists(Path.Combine(Raiz,"profile.dat")),Tr("Não encontrei a pasta da campanha."));
        string saida=Slot(n);
        Campanha.Ver(!File.Exists(saida)&&f.Numero!=n,Tr("Esse slot já está ocupado. Atualize a lista."));
        Campanha.Ver(c.Editada,Tr("Altere pelo menos uma opção."));
        Campanha.Ver(c.Original.SequenceEqual(f.Ler()),Tr("O jogo atualizou a partida. Recarregue a origem."));
        var dados=c.Gerar();
        var pronta=new Campanha(dados);
        Campanha.Ver(pronta.Progresso==c.Progresso&&pronta.Mapa==c.Mapa,Tr("O progresso não foi preservado."));
        Directory.CreateDirectory(Backup);
        var arquivos=Fontes().Where(a=>a.Numero!=0).Select(a=>a.Caminho).Concat(new[]{Path.Combine(Raiz,"profile.dat")});
        foreach(string arq in arquivos){
            byte[] bytes=Ler(arq);
            string destino=Path.Combine(Backup,Path.GetFileNameWithoutExtension(arq)+"-"+Hash(bytes)+".dat");
            if(!File.Exists(destino))Novo(destino,bytes);
            Campanha.Ver(Ler(destino).SequenceEqual(bytes),Tr("Backup inválido. Não foi criada uma partida."));
        }
        Fechado();
        Campanha.Ver(c.Original.SequenceEqual(f.Ler()),Tr("A origem mudou. Atualize a lista antes de gravar."));
        Novo(saida,dados);
        Campanha.Ver(Ler(saida).SequenceEqual(dados),Tr("Falha ao conferir o arquivo criado."));
        return saida;
    }
}
}
