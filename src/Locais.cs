using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Arsenal {
internal sealed class Locais {
    public string Jogo {get;set;}="";
    public string Saves {get;set;}="";
    public static string Base => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TR2013 Arsenal");
    public static string Arquivo => Path.Combine(Base,"pastas.json");
    internal static readonly StringComparer Igual=StringComparer.OrdinalIgnoreCase;
    internal static string Caminho(string valor){
        string t=Environment.ExpandEnvironmentVariables((valor??"").Trim().Trim('"')).Trim();
        if(!Path.IsPathFullyQualified(t))return "";
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(t));
    }
    internal static bool JogoValido(string pasta)=>!string.IsNullOrEmpty(pasta)&&
        File.Exists(Path.Combine(pasta,"TombRaider.exe"))&&File.Exists(Path.Combine(pasta,"bigfile.000.tiger"));
    internal static bool Perfil(string pasta)=>!string.IsNullOrEmpty(pasta)&&File.Exists(Path.Combine(pasta,"profile.dat"));
    internal static string[] ArquivosDoPerfil(string pasta){
        if(!Perfil(pasta))return Array.Empty<string>();
        return Directory.GetFiles(pasta,"*.dat",SearchOption.TopDirectoryOnly)
            .Where(f=>Regex.IsMatch(Path.GetFileName(f),@"^(lastcamp|save[1-9][0-9]?)\.dat$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant))
            .OrderByDescending(File.GetLastWriteTimeUtc).ToArray();
    }
    internal static Locais Validar(string jogo,string saves,bool lerPartida=true){
        var l=new Locais{Jogo=Caminho(jogo),Saves=Caminho(saves)};
        Campanha.Ver(JogoValido(l.Jogo),Tr("Escolha a pasta do Tomb Raider 2013 que contém TombRaider.exe e bigfile.000.tiger."));
        Campanha.Ver(Perfil(l.Saves),Tr("Selecione a pasta que contém profile.dat e as partidas deste jogador."));
        if(lerPartida){
            var arquivos=ArquivosDoPerfil(l.Saves);
            Campanha.Ver(arquivos.Length!=0,Tr("Ainda não há partidas nessa pasta. Salve uma campanha no jogo e tente de novo."));
            bool compativel=false;
            foreach(string arq in arquivos){
                try{_ = new Campanha(Arquivos.Ler(arq));compativel=true;break;}
                catch(Exception e) when(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException){}
            }
            Campanha.Ver(compativel,Tr("Nenhuma campanha compatível foi encontrada. Confira o perfil ou salve em outro checkpoint."));
        }
        return l;
    }
    internal static Locais Ler(string arquivo){
        try{
            if(!File.Exists(arquivo)||new FileInfo(arquivo).Length>65536)return null;
            var l=JsonSerializer.Deserialize<Locais>(File.ReadAllBytes(arquivo));
            if(l==null)return null;
            return new Locais{Jogo=Caminho(l.Jogo),Saves=Caminho(l.Saves)};
        }catch(Exception){return null;}
    }
    internal void Guardar(string arquivo){
#if ENSAIO
        Campanha.Ver(Path.GetFullPath(arquivo).StartsWith(AppContext.BaseDirectory,StringComparison.OrdinalIgnoreCase),"Configuração de teste fora da pasta isolada.");
#endif
        Directory.CreateDirectory(Path.GetDirectoryName(arquivo));
        string temp=arquivo+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllBytes(temp,JsonSerializer.SerializeToUtf8Bytes(this));
            File.Move(temp,arquivo,true);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
internal sealed class Descoberta {
    public readonly List<string> Jogos=new(),Perfis=new();
    static void Inserir(List<string> lista,string p){
        if(!lista.Contains(p,Locais.Igual))lista.Add(p);
    }
    void Jogo(string dir){
        if(Locais.JogoValido(dir))Inserir(Jogos,Locais.Caminho(dir));
    }
    void Perfil(string dir){
        try{if(Locais.ArquivosDoPerfil(dir).Length>0)Inserir(Perfis,Locais.Caminho(dir));}
        catch(Exception){}
    }
    static string[] Subpastas(string dir){
        try{return Directory.Exists(dir)?Directory.GetDirectories(dir):Array.Empty<string>();}
        catch(Exception){return Array.Empty<string>();}
    }
    static List<string> Valores(string arquivo,string chave){
        var lista=new List<string>();
        try{
            if(!File.Exists(arquivo)||new FileInfo(arquivo).Length>2*1024*1024)return lista;
            var re=new Regex("^\\s*\""+chave+"\"\\s*\"([^\"]+)\"",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
            foreach(var texto in File.ReadLines(arquivo)){
                var m=re.Match(texto);if(m.Success)lista.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
            }
        }catch(Exception){}
        return lista;
    }
    void Biblioteca(string dir){
        string apps=Path.Combine(dir,"steamapps"),comum=Path.Combine(apps,"common");
        Jogo(Path.Combine(comum,"Tomb Raider"));
        foreach(string pasta in Valores(Path.Combine(apps,"appmanifest_203160.acf"),"installdir"))
            if(pasta.Length>0&&pasta!="."&&pasta!=".."&&Path.GetFileName(pasta)==pasta&&!pasta.Contains(':'))
                Jogo(Path.Combine(comum,pasta));
    }
    internal void Steam(string raiz){
        try{
            if(string.IsNullOrEmpty(raiz)||!Directory.Exists(raiz))return;
            Biblioteca(raiz);
            foreach(string dir in Valores(Path.Combine(raiz,"steamapps","libraryfolders.vdf"),"path")){
                if(Path.IsPathFullyQualified(dir)&&!dir.StartsWith(@"\\")&&Directory.Exists(dir))Biblioteca(dir);
            }
            foreach(var usuario in Subpastas(Path.Combine(raiz,"userdata")))
                if(Path.GetFileName(usuario).All(char.IsAsciiDigit))
                    Perfil(Path.Combine(usuario,"203160","remote"));
        }catch(Exception){}
    }
    internal void Relacionados(string jogo){
        try{
            if(string.IsNullOrWhiteSpace(jogo))return;
            string dir=Locais.Caminho(jogo);
            if(!Locais.JogoValido(dir))return;
            Jogo(dir);
            foreach(string n in new[]{"","save","saves","savegame","storage"})Perfil(Path.Combine(dir,n));
            var pai=new DirectoryInfo(dir).Parent;
            if(pai!=null&&Locais.Igual.Equals(pai.Name,"common")&&Locais.Igual.Equals(pai.Parent?.Name,"steamapps"))
                Steam(pai.Parent?.Parent?.FullName);
        }catch(Exception){}
    }
    internal static Descoberta Procurar(string jogo=""){
        var lista=new Descoberta();
#if !ENSAIO
        lista.Relacionados(AppContext.BaseDirectory);
        lista.Relacionados(jogo);
        if(OperatingSystem.IsWindows()){
            foreach(var local in new[]{(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath"),
                (@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam","InstallPath")}){
                try{lista.Steam(Registry.GetValue(local.Item1,local.Item2,null) as string);}catch(Exception){}
            }
        }
        lista.Steam(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
        string dados=Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        foreach(string pasta in Subpastas(Path.Combine(dados,"Steam")))
            lista.Perfil(Path.Combine(pasta,"203160","storage"));
        string docs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"Tomb Raider");
        lista.Perfil(docs);
        foreach(string pasta in Subpastas(docs))lista.Perfil(pasta);
#endif
        return lista;
    }
}
}
